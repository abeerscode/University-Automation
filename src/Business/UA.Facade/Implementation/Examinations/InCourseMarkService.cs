using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Examinations;
using UA.Facade.Implementation.Academics;
using UA.Facade.Implementation.Administration;
using UA.Facade.Implementation.Common;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Examinations;
using UA.Facade.Interface.Integration;
using UA.Facade.Rules.Academics;
using UA.Facade.Rules.Administration;
using UA.Facade.Rules.Common;
using UA.Facade.Rules.Examinations;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;
using FacultyMember = UA.Entities.Faculty.Faculty;
using OfferingTeacher = UA.Entities.Faculty.OfferingTeacher;

namespace UA.Facade.Implementation.Examinations;

/// <summary>
/// FR-EXM-12, FR-FAC-08, BR-13, BR-14, BR-16. Only a teacher with a current assignment reaches a course; in a shared course the teacher of the part enters its marks.
/// Every change writes the row of the assessment, whose RowVersion finds a second person (SR-12).
/// </summary>
internal sealed class InCourseMarkService(
    IRepository<Offering> offerings, IRepository<FacultyMember> teachers, IRepository<RegistrationCourse> lines, IRepository<InCourseAssessment> assessments, IRepository<InCourseMark> marks,
    IRepository<MakeUpTest> makeUps, IRepository<ImportBatch> imports, InCourseMarkBook book, AttendanceBook attendance, IDocumentService documents, IImportFileReader reader, IExportFileWriter writer,
    IAccessService access, ICurrentUser currentUser, IClock clock, IUnitOfWork unitOfWork) : IInCourseMarkService
{
    /// <summary>More than a section has, and little enough to read at once.</summary>
    private const int MaxRows = 500;
    private const string StudentColumn = "Student ID", MarksColumn = "Marks", Changed = "The class list or the tests have changed. Open the page again.";

    private static readonly ImportColumn[] Columns =
    [
        new(StudentColumn, "8 digits.", "26010001"),
        new("Name", "Only for you to read.", "Nusrat Jahan", IsRequired: false),
        new(MarksColumn, "The marks, or A for absent.", "17.5")
    ];

    public async Task<MyMarkingDto> GetMineAsync(int? termId, CancellationToken cancellationToken = default)
    {
        await access.RequireAsync(Permissions.InCourseMarkEnter, cancellationToken);
        var (choices, term) = await attendance.FindTermsAsync(termId, cancellationToken);
        if (term is null || await FindTeacherIdAsync(cancellationToken) is not { } teacherId || await attendance.FindTermAsync(term.Id, cancellationToken) is not { } dates)
            return new MyMarkingDto(choices, term, []);
        var mine = await FindMineAsync(term.Id, teacherId, cancellationToken);
        return new MyMarkingDto(choices, term, [.. (await CountAsync(mine, teacherId, dates, cancellationToken)).OrderBy(o => o.Code, StringComparer.Ordinal).ThenBy(o => o.Class, StringComparer.Ordinal)]);
    }

    public async Task<MarkingCourseDto> GetCourseAsync(int offeringId, CancellationToken cancellationToken = default)
    {
        var at = await LoadAsync(offeringId, cancellationToken);
        var all = await ReadAsync([offeringId], cancellationToken);
        var students = await ListAsync(at, cancellationToken);
        var made = await CountMakeUpsAsync(offeringId, cancellationToken);
        var parts = at.Parts.Select(p => (Part: p, Own: all.Where(a => a.ComponentType == p.Component).OrderBy(a => a.AssessmentNo).ToList())).ToList();
        var ids = students.ConvertAll(s => s.StudentId);
        return new MarkingCourseDto(at.Offering.Id, at.Term.Term.Id, at.Term.Term.CalendarYear, at.Term.Term.SemesterNo, at.Offering.CurriculumCourse.Course.Code, at.Offering.CurriculumCourse.Title, at.Class,
            [
                .. parts.Select(p => new MarkingPartDto(p.Part.Component.ToString(), InCourseMarkRule.NameOf(p.Part.Component), p.Part.MaxMarks, p.Part.HasTests, p.Part.Held, p.Part.Counted,
                    p.Part.HasTests && p.Own.Count < p.Part.Held && FindPartProblem(at, p.Part.Component) is null, FindPartProblem(at, p.Part.Component),
                    p.Own.Count == 0 && !p.Part.HasTests ? [ToDto(at, NewWhole(at, p.Part), ids, false)] : [.. p.Own.Select(a => ToDto(at, a, ids, made.Contains(a.Id)))]))
            ],
            [
                .. students.Select(s => new MarkingRowDto(s.StudentId, s.Name,
                    [.. parts.SelectMany(p => p.Own.Count == 0 && !p.Part.HasTests ? [null] : p.Own.Select(a => ToCell(a.Marks.SingleOrDefault(m => m.StudentId == s.StudentId))))],
                    [.. parts.Select(p => InCourseMarkBook.MarkOf(p.Part, p.Own, s.StudentId))]))
            ], at.Locked);
    }

    public async Task<MarkSheetDto> GetSheetAsync(AssessmentKey key, CancellationToken cancellationToken = default)
    {
        var at = await LoadAsync(key.OfferingId, cancellationToken);
        var assessment = await FindAsync(at, key, cancellationToken);
        var students = await ListAsync(at, cancellationToken);
        var requests = await FindRequestsAsync(assessment.Id, cancellationToken);
        return new MarkSheetDto(at.Offering.Id, at.Offering.CurriculumCourse.Course.Code, at.Offering.CurriculumCourse.Title, at.Class,
            ToDto(at, assessment, students.ConvertAll(s => s.StudentId), requests.Count > 0),
            [
                .. students.Select(s =>
                {
                    var mark = assessment.Marks.SingleOrDefault(m => m.StudentId == s.StudentId);
                    return new MarkSheetRowDto(s.StudentId, s.Name, mark?.Marks, mark?.IsAbsent ?? false, requests.GetValueOrDefault(s.StudentId)?.Status.ToString(), mark?.MakeUpTestId is not null);
                })
            ]);
    }

    public async Task SaveMarksAsync(SaveMarksRequest request, CancellationToken cancellationToken = default)
    {
        var (at, assessment) = await FindOpenAsync(request.Key, request.RowVersion, cancellationToken);
        var students = await ListAsync(at, cancellationToken);
        var requests = await FindRequestsAsync(assessment.Id, cancellationToken);
        var entries = request.Marks.GroupBy(m => m.StudentId).ToDictionary(g => g.Key, g => g.First());
        if (entries.Keys.Except(students.Select(s => s.StudentId)).Any())
            throw Refuse(Changed);
        foreach (var student in students)
            if (!entries.TryGetValue(student.StudentId, out var entry) || entry is { Marks: null, IsAbsent: false })
                throw Refuse($"{student.StudentId} {student.Name} has no mark yet. Enter the marks, or choose absent.");
            else if (FindProblem(entry, assessment, requests.GetValueOrDefault(entry.StudentId)) is { } problem)
                throw new BusinessRuleException(problem.RuleId, $"{student.StudentId} {student.Name}: {problem.Text}");
        await PutAsync(await TrackAsync(assessment, request.RowVersion, cancellationToken), entries.Values, requests, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task SaveTestAsync(SaveTestRequest request, CancellationToken cancellationToken = default)
    {
        var at = await LoadAsync(request.OfferingId, cancellationToken);
        const MarkComponentType tests = MarkComponentType.ContinuousAssessment;
        var part = at.Parts.SingleOrDefault(p => p.Component == tests) ?? throw Refuse("This course has no class tests.");
        RequirePart(at, tests);
        if (!Enum.TryParse<AssessmentKind>(request.Kind, out var kind) || !Enum.IsDefined(kind))
            throw Refuse("Choose a class test, the mid-semester test or an assignment.");
        var semester = AcademicCalendarRule.Semester(at.Term.Term.CalendarYear, at.Term.Term.SemesterNo);
        if (!semester.Contains(request.HeldOn))
            throw Refuse($"The day of the test lies between {DateText.Show(semester.Start)} and {DateText.Show(semester.End)}. Correct it.");

        var offeringId = request.OfferingId;
        var all = await assessments.Query().Where(a => a.OfferingId == offeringId && a.ComponentType == tests && a.CancelledAt == null).ToListAsync(cancellationToken);
        var test = request.AssessmentId is { } id ? all.Find(a => a.Id == id) ?? throw NotFound() : null;
        if (test is not null && Convert.ToBase64String(test.RowVersion) != request.RowVersion)
            throw new ConcurrencyException();
        if (InCourseMarkRule.FindTestProblem(kind, request.MaxMarks, [.. all.Where(a => a != test).Select(a => a.Kind)], part.Held) is { } problem)
            throw new BusinessRuleException(InCourseMarkRule.BestOfRuleId, problem);
        if (test is null)
        {
            var no = Enumerable.Range(1, part.Held).First(n => all.TrueForAll(a => a.AssessmentNo != n));
            await assessments.AddAsync(new InCourseAssessment { OfferingId = offeringId, ComponentType = tests, AssessmentNo = (byte)no, Kind = kind, HeldOn = request.HeldOn, MaxMarks = request.MaxMarks }, cancellationToken);
        }
        else
        {
            var testId = test.Id;
            if (await marks.Query().Where(m => m.InCourseAssessmentId == testId).MaxAsync(m => m.Marks, cancellationToken) is { } highest && highest > request.MaxMarks)
                throw Refuse(string.Create(CultureInfo.InvariantCulture, $"A student has {highest:0.##} marks in this test. Correct the marks first, or enter higher marks for the test."));
            if (request.HeldOn > clock.Today && await marks.Query().AnyAsync(m => m.InCourseAssessmentId == testId, cancellationToken))
                throw Refuse("The test has marks, so it was held already. Enter the day on which it was held.");
            if (kind == AssessmentKind.Assignment && (await FindRequestsAsync(testId, cancellationToken)).Count > 0)
                throw new BusinessRuleException(InCourseMarkRule.MakeUpRuleId, "A make-up test was asked for this test, so it cannot become an assignment.");
            (test.Kind, test.HeldOn, test.MaxMarks) = (kind, request.HeldOn, request.MaxMarks);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task CancelTestAsync(int offeringId, int assessmentId, string rowVersion, CancellationToken cancellationToken = default)
    {
        var at = await LoadAsync(offeringId, cancellationToken);
        RequirePart(at, MarkComponentType.ContinuousAssessment);
        var test = await assessments.Query().SingleOrDefaultAsync(a => a.Id == assessmentId && a.OfferingId == offeringId && a.ComponentType == MarkComponentType.ContinuousAssessment && a.CancelledAt == null,
            cancellationToken) ?? throw NotFound();
        if (Convert.ToBase64String(test.RowVersion) != rowVersion)
            throw new ConcurrencyException();
        if (await marks.Query().AnyAsync(m => m.InCourseAssessmentId == assessmentId, cancellationToken))
            throw Refuse("This test has marks, so it stays. Correct the test or its marks instead.");
        if (await makeUps.Query().AnyAsync(m => m.InCourseAssessmentId == assessmentId, cancellationToken))
            throw Refuse("A make-up test was asked for this test, so it stays.");
        test.CancelledAt = clock.Now;
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<FileDownload> GetTemplateAsync(AssessmentKey key, CancellationToken cancellationToken = default)
    {
        var sheet = await GetSheetAsync(key, cancellationToken);
        // The teacher's own class list with the marks as they are, to be filled in: no export of FR-SEC-12.
        return writer.Write(new ExportTable($"{sheet.Code}, {sheet.Class}: {sheet.Assessment.Name}", $"marks-{sheet.Code.ToLowerInvariant()}",
            [string.Create(CultureInfo.InvariantCulture, $"Marks out of {sheet.Assessment.MaxMarks:0.##}, or A for absent. Every student needs one of the two.")], [.. Columns.Select(c => new ExportColumn(c.Heading))],
            [.. sheet.Students.Select(s => (IReadOnlyList<object?>)[s.StudentId, s.Name, s.IsAbsent ? "A" : s.Marks?.ToString("0.##", CultureInfo.InvariantCulture)])]), ExportFormat.Excel);
    }

    public async Task<MarkImportDto> ImportAsync(AssessmentKey key, string rowVersion, FileUpload file, CancellationToken cancellationToken = default)
    {
        var (at, assessment) = await FindOpenAsync(key, rowVersion, cancellationToken);
        var students = await ListAsync(at, cancellationToken);
        var requests = await FindRequestsAsync(assessment.Id, cancellationToken);
        MarkImportDto? result = null;
        await documents.SaveWithAsync(file, DocumentCategoryCodes.ImportFile, async document =>
        {
            var rows = ImportTable.Read(reader.Read(file.Content, document.ContentType, MaxRows + ImportTable.HeadingRows + 1), Columns, MaxRows);
            var entries = rows.Select(row => ReadRow(row, assessment, students, requests)).OfType<MarkEntry>().ToList();
            foreach (var twice in rows.GroupBy(r => r.Text(StudentColumn)).Where(g => g.Key is not null).SelectMany(g => g.Skip(1)))
                twice.Refuse(StudentColumn, "This student is in the file twice. Remove one of the rows.");
            var named = rows.Select(r => r.Text(StudentColumn)).ToHashSet();
            List<MarkImportProblemDto> problems =
            [
                .. rows.SelectMany(r => r.Problems).Distinct().OrderBy(p => p.RowNo).Select(p => new MarkImportProblemDto(p.RowNo, p.Column ?? "", p.Value, p.Message)),
                .. students.Where(s => !named.Contains(s.StudentId)).Select(s => new MarkImportProblemDto(rows[^1].RowNo + 1, StudentColumn, s.StudentId, $"{s.Name} is missing in the file. Add a row with the marks, or with A."))
            ];

            var import = new ImportBatch
            {
                ImportType = ImportType.InCourseMark, SourceDocument = document, TotalRows = rows.Count, Status = problems.Count == 0 ? ImportStatus.Imported : ImportStatus.Rejected,
                ImportedAt = problems.Count == 0 ? clock.Now : null
            };
            foreach (var problem in problems) // the marks themselves stay out of the log (Q-05)
                import.Errors.Add(new ImportError { ImportBatch = import, RowNo = problem.RowNo, ColumnName = problem.Column, RejectedValue = problem.Column == MarksColumn ? null : ImportService.Shorten(problem.Value), Message = problem.Message });
            await imports.AddAsync(import, cancellationToken);
            if (problems.Count == 0) // a refused file leaves the assessment as it is, so that the corrected one can follow
                await PutAsync(await TrackAsync(assessment, rowVersion, cancellationToken), entries, requests, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            result = new MarkImportDto(problems.Count == 0 ? entries.Count : 0, problems);
        }, cancellationToken);
        return result!;
    }

    public async Task<int?> CountMissingAsync(CancellationToken cancellationToken = default)
    {
        if ((await access.FindScopeAsync(Permissions.InCourseMarkEnter, cancellationToken)).Roles.Count == 0 || await FindTeacherIdAsync(cancellationToken) is not { } teacherId)
            return null;
        var (_, present) = await attendance.FindTermsAsync(null, cancellationToken);
        if (present is not { IsPresent: true } || await attendance.FindTermAsync(present.Id, cancellationToken) is not { } dates)
            return null;
        var mine = await FindMineAsync(present.Id, teacherId, cancellationToken);
        return mine.Count == 0 ? null : (await CountAsync(mine, teacherId, dates, cancellationToken)).Sum(o => o.Missing);
    }

    private static MarkEntry? ReadRow(ImportRow row, InCourseAssessment assessment, List<ListedStudent> students, Dictionary<string, MakeUpTest> requests)
    {
        var (studentId, text) = (row.Text(StudentColumn), row.Text(MarksColumn));
        if (studentId is not null && !students.Exists(s => s.StudentId == studentId))
            row.Refuse(StudentColumn, "This student is not on the class list. Correct the ID, or remove the row.");
        if (studentId is null || text is null)
            return null;
        var isAbsent = text.Equals("A", StringComparison.OrdinalIgnoreCase) || text.Equals("Absent", StringComparison.OrdinalIgnoreCase);
        if (!isAbsent && !decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out _))
        {
            row.Refuse(MarksColumn, "This must be a number in the digits 0 to 9, with a point before the decimals, or A for absent. Correct it.");
            return null;
        }

        var entry = new MarkEntry(studentId, isAbsent ? null : decimal.Parse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture), isAbsent);
        return row.Check(MarksColumn, FindProblem(entry, assessment, requests.GetValueOrDefault(studentId))?.Text) ? entry : null;
    }

    /// <summary>The range (FR-EXM-12), and a mark in place of an absence that belongs to a make-up test (BR-16).</summary>
    private static (string RuleId, string Text)? FindProblem(MarkEntry entry, InCourseAssessment assessment, MakeUpTest? request) =>
        entry is { IsAbsent: true, Marks: not null } ? (InCourseMarkRule.RuleId, "A student who was absent has no marks. Remove the marks, or the mark for absent.")
        : entry.Marks is not { } value ? null
        : InCourseMarkRule.FindMarkProblem(value, assessment.MaxMarks) is { } range ? (InCourseMarkRule.RuleId, range)
        : InCourseMarkRule.FindMakeUpMarkProblem(request?.Status) is { } makeUp ? (InCourseMarkRule.MakeUpRuleId, makeUp) : null;

    private async Task PutAsync(InCourseAssessment assessment, IEnumerable<MarkEntry> entries, Dictionary<string, MakeUpTest> requests, CancellationToken cancellationToken)
    {
        // TODO FR-EXM-15: a change while the committee tabulates starts a new round, and both tabulators confirm again.
        foreach (var entry in entries)
        {
            var mark = assessment.Marks.SingleOrDefault(m => m.StudentId == entry.StudentId);
            if (mark is null)
            {
                mark = new InCourseMark { InCourseAssessment = assessment, StudentId = entry.StudentId };
                await marks.AddAsync(mark, cancellationToken);
            }

            (mark.IsAbsent, mark.Marks) = (entry.IsAbsent, entry.IsAbsent ? null : entry.Marks);
            mark.MakeUpTestId = !entry.IsAbsent && requests.GetValueOrDefault(entry.StudentId) is { Status: MakeUpTestStatus.Approved } approved ? approved.Id : null;
        }
    }

    /// <summary>The assessment as it is, after every check of who may enter its marks now.</summary>
    private async Task<(Place At, InCourseAssessment Assessment)> FindOpenAsync(AssessmentKey key, string rowVersion, CancellationToken cancellationToken)
    {
        var at = await LoadAsync(key.OfferingId, cancellationToken);
        var found = await FindAsync(at, key, cancellationToken);
        RequirePart(at, found.ComponentType);
        if (FindDayProblem(found) is { } early)
            throw Refuse(early);
        return (found.Id == 0 ? "" : Convert.ToBase64String(found.RowVersion)) == rowVersion ? (at, found) : throw new ConcurrencyException();
    }

    /// <summary>The same assessment for a change. A part marked as a whole gets its row here.</summary>
    private async Task<InCourseAssessment> TrackAsync(InCourseAssessment found, string rowVersion, CancellationToken cancellationToken)
    {
        if (found.Id == 0)
        {
            await assessments.AddAsync(found, cancellationToken);
            return found;
        }

        var id = found.Id;
        var tracked = await assessments.Query().SingleAsync(a => a.Id == id, cancellationToken);
        if (Convert.ToBase64String(tracked.RowVersion) != rowVersion)
            throw new ConcurrencyException(); // somebody saved since the checks
        assessments.Update(tracked); // before its marks are read, so that only this row counts as changed
        await marks.Query().Where(m => m.InCourseAssessmentId == id).LoadAsync(cancellationToken);
        return tracked;
    }

    private async Task<InCourseAssessment> FindAsync(Place at, AssessmentKey key, CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<MarkComponentType>(key.Part, out var component) || at.Parts.SingleOrDefault(p => p.Component == component) is not { } part)
            throw NotFound();
        var own = (await ReadAsync([key.OfferingId], cancellationToken)).Where(a => a.ComponentType == component).ToList();
        return key.AssessmentId is { } id ? own.Find(a => a.Id == id) ?? throw NotFound() : part.HasTests ? throw NotFound() : own.Count > 0 ? own[0] : NewWhole(at, part);
    }

    private static InCourseAssessment NewWhole(Place at, CoursePart part) => new()
    {
        OfferingId = at.Offering.Id, ComponentType = part.Component, AssessmentNo = 1, Kind = AssessmentKind.WholeComponent, MaxMarks = part.MaxMarks
    };

    private Task<List<InCourseAssessment>> ReadAsync(List<int> offeringIds, CancellationToken cancellationToken) =>
        assessments.Query().AsNoTracking().Include(a => a.Marks).Where(a => offeringIds.Contains(a.OfferingId) && a.CancelledAt == null).ToListAsync(cancellationToken);

    private async Task<List<Offering>> FindMineAsync(int termId, int teacherId, CancellationToken cancellationToken) => await Whole().Where(o => o.AcademicTermId == termId && o.Status == OfferingStatus.Active
        && (o.CurriculumCourse.CourseType == CourseType.Theory || o.CurriculumCourse.CourseType == CourseType.Sessional) && o.Teachers.Any(t => t.FacultyId == teacherId && t.EndedAt == null)).ToListAsync(cancellationToken);

    /// <summary>The marks that this teacher can enter now and that are missing: of tests whose day has come. A part marked as a whole counts from its first mark on.</summary>
    private async Task<IReadOnlyList<MarkingOfferingDto>> CountAsync(List<Offering> mine, int teacherId, AttendanceTerm term, CancellationToken cancellationToken)
    {
        var ids = mine.ConvertAll(o => o.Id);
        var students = (await lines.Query().Where(l => ids.Contains(l.OfferingId)).Where(attendance.OnClassList(term)).Select(l => new { l.OfferingId, l.Registration.StudentId })
            .ToListAsync(cancellationToken)).ToLookup(l => l.OfferingId, l => l.StudentId);
        var all = (await ReadAsync(ids, cancellationToken)).ToLookup(a => a.OfferingId);
        var open = new HashSet<int>();
        foreach (var offering in mine)
            if (!await book.IsSubmittedAsync(offering, cancellationToken))
                open.Add(offering.Id);
        return
        [
            .. mine.Select(o => new MarkingOfferingDto(o.Id, o.CurriculumCourse.Course.Code, o.CurriculumCourse.Title, o.CurriculumCourse.CourseType.ToString(), RoutineBook.NameOf(o.Section), students[o.Id].Count(),
                all[o.Id].Count(), all[o.Id].Where(a => open.Contains(o.Id) && DutiesOf(o, teacherId)?.Contains(a.ComponentType) != false && FindDayProblem(a) is null).Sum(a => students[o.Id].Except(a.Marks.Select(m => m.StudentId)).Count())))
        ];
    }

    private IQueryable<Offering> Whole() => offerings.Query().AsNoTracking().AsSplitQuery().Include(o => o.AcademicTerm).Include(o => o.CurriculumCourse).ThenInclude(c => c.Course)
        .Include(o => o.Section).ThenInclude(s => s.Batch).ThenInclude(b => b.Program).Include(o => o.MarkSchemeVersion).ThenInclude(v => v.Components)
        .Include(o => o.Teachers.Where(t => t.EndedAt == null)).ThenInclude(t => t.Duties.Where(d => d.EndedAt == null));

    /// <summary>FR-FAC-08: a teacher sees nothing of an offering without a current assignment.</summary>
    private async Task<Place> LoadAsync(int offeringId, CancellationToken cancellationToken)
    {
        await access.RequireAsync(Permissions.InCourseMarkEnter, cancellationToken);
        var teacherId = await FindTeacherIdAsync(cancellationToken);
        var offering = await Whole().SingleOrDefaultAsync(o => o.Id == offeringId, cancellationToken) ?? throw NotFound();
        if (teacherId is not { } own || !offering.Teachers.Any(t => t.FacultyId == own && t.EndedAt is null))
            throw new AccessDeniedException("You do not teach this course now, so you do not see its marks.");
        if (offering.CurriculumCourse.CourseType is not (CourseType.Theory or CourseType.Sessional))
            throw Refuse("The supervisors, examiners and boards mark this course. It has no in-course marks of a teacher.");
        var locked = offering.Status != OfferingStatus.Active ? "The course is cancelled in this semester, so its marks cannot change any more."
            : await book.IsSubmittedAsync(offering, cancellationToken) ? "The committee has submitted the result, so the marks cannot change any more." : null;
        return new Place(offering, await attendance.FindTermAsync(offering.AcademicTermId, cancellationToken) ?? throw NotFound(), await book.PartsOfAsync(offering, cancellationToken), DutiesOf(offering, own), locked);
    }

    /// <summary>The parts of a teacher in a shared course; null for the only teacher, who marks all of them.</summary>
    private static HashSet<MarkComponentType>? DutiesOf(Offering offering, int teacherId)
    {
        List<OfferingTeacher> current = [.. offering.Teachers.Where(t => t.EndedAt is null)];
        return current.Count == 1 ? null : [.. current.Single(t => t.FacultyId == teacherId).Duties.Where(d => d.EndedAt is null).Select(d => d.ComponentType)];
    }

    private async Task<int?> FindTeacherIdAsync(CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        return await teachers.Query().Where(t => t.Employee.UserAccountId == userId).Select(t => (int?)t.Id).SingleOrDefaultAsync(cancellationToken);
    }

    private Task<List<ListedStudent>> ListAsync(Place at, CancellationToken cancellationToken)
    {
        var offeringId = at.Offering.Id;
        return lines.Query().Where(l => l.OfferingId == offeringId).Where(attendance.OnClassList(at.Term)).OrderBy(l => l.Registration.StudentId)
            .Select(l => new ListedStudent(l.Registration.StudentId, l.Registration.Student.NameEnglish)).ToListAsync(cancellationToken);
    }

    /// <summary>The latest request of each student for this test.</summary>
    private async Task<Dictionary<string, MakeUpTest>> FindRequestsAsync(int assessmentId, CancellationToken cancellationToken) =>
        assessmentId == 0 ? [] : (await makeUps.Query().AsNoTracking().Where(m => m.InCourseAssessmentId == assessmentId).ToListAsync(cancellationToken))
            .GroupBy(m => m.StudentId).ToDictionary(g => g.Key, g => g.MaxBy(m => m.Id)!);

    private async Task<HashSet<int>> CountMakeUpsAsync(int offeringId, CancellationToken cancellationToken) =>
        [.. await makeUps.Query().Where(m => m.OfferingId == offeringId).Select(m => m.InCourseAssessmentId).ToListAsync(cancellationToken)];

    private AssessmentDto ToDto(Place at, InCourseAssessment a, List<string> students, bool hasMakeUp)
    {
        var problem = FindPartProblem(at, a.ComponentType);
        return new AssessmentDto(a.Id == 0 ? null : a.Id, a.ComponentType.ToString(), InCourseMarkBook.NameOf(a), a.Kind.ToString(), a.AssessmentNo, a.HeldOn, a.HeldOn?.AddDays(InCourseMarkRule.ShowDays), a.MaxMarks,
            a.Marks.Count(m => students.Contains(m.StudentId)), problem is null && a.Kind != AssessmentKind.WholeComponent, problem is null && a.Kind != AssessmentKind.WholeComponent && a.Marks.Count == 0 && !hasMakeUp,
            problem ?? FindDayProblem(a) ?? (students.Count == 0 ? "Nobody is on the class list. The students come onto it with their registration." : null), a.Id == 0 ? "" : Convert.ToBase64String(a.RowVersion));
    }

    private static MarkCellDto? ToCell(InCourseMark? mark) => mark is null ? null : new MarkCellDto(mark.Marks, mark.IsAbsent, mark.MakeUpTestId is not null);

    /// <summary>Why the user cannot enter the marks of a part now, or null.</summary>
    private static string? FindPartProblem(Place at, MarkComponentType part) =>
        at.Locked ?? (at.Duties?.Contains(part) == false ? "Another teacher of the course enters these marks." : null);

    private static void RequirePart(Place at, MarkComponentType part)
    {
        if (at.Locked is null && FindPartProblem(at, part) is { } problem)
            throw new AccessDeniedException(problem);
        if (at.Locked is { } locked)
            throw Refuse(locked);
    }

    private string? FindDayProblem(InCourseAssessment a) => a.HeldOn > clock.Today ? $"The test is on {DateText.Show(a.HeldOn.Value)}. Enter the marks from that day on." : null;

    private static BusinessRuleException Refuse(string message) => new(InCourseMarkRule.RuleId, message);

    private static NotFoundException NotFound() => new("This test does not exist any more. Choose one from the course.");

    /// <param name="Duties">The parts of the user in a shared course; null for the only teacher.</param>
    /// <param name="Locked">Why nothing can change, or null.</param>
    private sealed record Place(Offering Offering, AttendanceTerm Term, IReadOnlyList<CoursePart> Parts, HashSet<MarkComponentType>? Duties, string? Locked)
    {
        public string Class => RoutineBook.NameOf(Offering.Section);
    }

    private sealed record ListedStudent(string StudentId, string Name);
}
