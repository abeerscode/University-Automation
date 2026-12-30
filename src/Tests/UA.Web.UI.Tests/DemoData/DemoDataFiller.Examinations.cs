using System.Globalization;
using UA.Facade.DTO.Examinations;
using UA.Facade.DTO.Faculty;
using UA.Facade.Interface.Administration;
using UA.Facade.DTO.Administration;
using UA.Facade.Interface.Examinations;
using UA.Facade.Interface.Faculty;
using UA.Framework.Common;
using UA.Framework.Constants;
using UA.Framework.Security;

namespace UA.Web.UI.Tests.DemoData;

/// <summary>The examinations, their committees and duties, and the examiners of other universities (FR-EXM-01 to FR-EXM-04, FR-EXM-06, FR-FAC-06).</summary>
internal sealed partial class DemoDataFiller
{
    private const string ExamOffice = "nasrin.sultana";

    /// <summary>Invented people. The universities are real ones, as in the lists of degrees.</summary>
    private static readonly (string UserName, string Name, string Designation, string University, string Department)[] ExternalExaminers =
    [
        ("farhana.yasmin", "Dr. Farhana Yasmin", "Professor", "Jahangirnagar University", "Computer Science and Engineering"),
        ("tariqul.islam", "Dr. Tariqul Islam", "AssociateProfessor", "Khulna University of Engineering & Technology", "Computer Science and Engineering"),
        ("mosharraf.hossain", "Dr. Mosharraf Hossain", "Professor", "University of Rajshahi", "Finance")
    ];

    /// <summary>The seats of the first batch of two departments: chairman, three internal members, external member. CSE and BBA have few senior teachers, so lecturers help out.</summary>
    private static readonly (string Department, string Chairman, string[] Internal, string External, string[] Tabulators, string SecondExaminer)[] Committees =
    [
        ("CSE", "ashraful.kabir", ["mahbubur.rahman", "sadia.afrin", "rakibul.hasan"], "farhana.yasmin", ["arif.mahmud", "tasnim.ferdous"], "tariqul.islam"),
        ("BBA", "kamrul.hasan", ["imran.chowdhury", "sharmin.nahar", "ziaul.haque"], "mosharraf.hossain", ["lamia.tabassum", "saiful.azam"], "mosharraf.hossain")
    ];

    /// <summary>Forgot the entry form; submitted it in the late window, with the fine.</summary>
    private static readonly string[] WithoutEntryForm = ["Arnob Saha"];
    private static readonly string[] LateEntryForm = ["Anika Tabassum", "Pritom Barua"];

    private async Task AddExaminationsAsync()
    {
        await AddExternalExaminersAsync();
        var controller = await AsAsync(DemoPeople.Controller);
        var present = (_today.Year, SemesterNo: _today.Month < 7 ? 1 : 2);
        foreach (var term in (await GetAsync<IExamEventService, IReadOnlyList<ExamTermChoiceDto>>(controller, s => s.GetChoicesAsync(_cancellation)))
            .Where(t => t.Types.Contains("SemesterFinal")).OrderBy(t => t.CalendarYear).ThenBy(t => t.SemesterNo))
            await GetAsync<IExamEventService, int>(controller, s => s.CreateAsync(term.TermId, "SemesterFinal", _cancellation));

        var year = await FirstBatchYearAsync();
        foreach (var committee in Committees)
        {
            var chairman = await AsAsync(DemoPeople.ChairmanOf(committee.Department));
            foreach (var term in (await GetAsync<IExamCommitteeService, CommitteeListDto>(chairman, s => s.SearchAsync(null, null, 1, _cancellation))).Terms)
            {
                var open = (await GetAsync<IExamCommitteeService, CommitteeListDto>(chairman, s => s.SearchAsync(term.Id, _departments[committee.Department], 1, _cancellation))).Items.Items
                    .SingleOrDefault(c => c.AdmissionYear == year && c.CommitteeId is null);
                if (open is null)
                    continue;
                var form = await GetAsync<IExamCommitteeService, CommitteeFormDto>(chairman, s => s.GetFormAsync(open.BatchId, term.Id, _cancellation));
                var referenceNo = await RecordDecisionAsync(chairman, ApprovingBodyCodes.AcademicCommittee, ApprovalTypeCodes.ExaminationCommittee,
                    string.Create(CultureInfo.InvariantCulture, $"Examination committee of {committee.Department} {year} for {term.CalendarYear}, Semester {term.SemesterNo}; lecturers are needed because the department has few senior teachers"),
                    ownDepartment: committee.Department);
                var id = await GetAsync<IExamCommitteeService, int>(chairman, s => s.FormAsync(new FormCommitteeRequest(open.BatchId, term.Id, referenceNo,
                    KeyOf(form.People, committee.Chairman), [.. committee.Internal.Select(m => KeyOf(form.People, m))], KeyOf(form.People, committee.External)), _cancellation));

                // Only the committee of the present semester has started its work.
                if ((term.CalendarYear, term.SemesterNo) == present)
                    await AssignDutiesAsync(id, form.People, committee.Chairman, committee.Tabulators, committee.SecondExaminer);
            }
        }
    }

    /// <summary>
    /// The entry forms for the examinations of this semester, each on its own day of the window (FR-EXM-04). Nothing is added while the window is still to come
    /// or running: then the students do it themselves.
    /// </summary>
    private async Task AddEntryFormsAsync()
    {
        var controller = await AsAsync(DemoPeople.Controller);
        var exams = (await GetAsync<IExamEventService, PagedResult<ExamEventListItemDto>>(controller, s => s.ListAsync(1, _cancellation))).Items;
        foreach (var item in exams.Where(e => e.Type == "SemesterFinal" && e.State != "Cancelled"))
        {
            var exam = await GetAsync<IExamEventService, ExamEventDto>(controller, s => s.GetAsync(item.Id, _cancellation));
            if (exam.Forms > 0 || exam.Dates.SingleOrDefault(d => d.Type == "ExamEntryForm") is not { } open
                || exam.Dates.SingleOrDefault(d => d.Type == "LateExamEntryForm") is not { } late || late.End >= _today)
                continue;
            await SubmitEntryFormsAsync(exam.Id, open.Start, late.Start);
        }
    }

    private async Task SubmitEntryFormsAsync(int examId, DateOnly openFrom, DateOnly lateFrom)
    {
        var accountant = await AsAsync(AccountantName);
        var year = await FirstBatchYearAsync();
        var students = new Dictionary<DemoStudent, Actor>();
        foreach (var student in DemoStudents.All.Where(s => !WithoutEntryForm.Contains(s.Name)))
            students.Add(student, new Actor { UserId = (await RequireAccountAsync(student.IdIn(year))).Id, HeldRoles = [new HeldRole(Roles.Student)] });

        try
        {
            var no = 0;
            foreach (var (student, actor) in students)
            {
                no++;
                _clock.Set(LateEntryForm.Contains(student.Name) ? lateFrom.AddDays(1) : openFrom.AddDays(no % 4), 10 + no % 8);
                var entry = (await GetAsync<IMyExamEntryService, IReadOnlyList<MyExamEntryDto>>(actor, s => s.GetAsync(_cancellation))).SingleOrDefault(e => e.ExamEventId == examId);
                if (entry is not { Problem: null, SubmittedAt: null })
                    continue; // not registered, or the department has no committee yet
                await RunAsync<IMyExamEntryService>(actor, s => s.SubmitAsync(examId, [], entry.LateFine, _cancellation));
                if (no % 3 == 0)
                    await PayOnlineAsync(actor);
                else
                    await PayAtBankAsync(accountant, student.IdIn(year), 100 + no);
            }
        }
        finally
        {
            _clock.Reset();
        }
    }

    /// <summary>The office plans each routine three weeks before the examinations, and the Controller publishes it. The routine of a later semester is still a draft (FR-EXM-06).</summary>
    private async Task AddExamRoutinesAsync()
    {
        var (controller, office) = (await AsAsync(DemoPeople.Controller), await AsAsync(ExamOffice));
        var exams = (await GetAsync<IExamEventService, PagedResult<ExamEventListItemDto>>(controller, s => s.ListAsync(1, _cancellation))).Items;
        try
        {
            foreach (var item in exams.Where(e => e.State != "Cancelled" && e.From is not null))
            {
                var isDue = item.From!.Value.AddDays(-20) <= _today;
                if (isDue)
                    _clock.Set(item.From.Value.AddDays(-22), 11);
                else
                    _clock.Reset();
                var routine = await ReadAsync(item.Id);
                if (!routine.MayPrepare || routine.Papers.Any(p => p.Date is not null))
                    continue;
                await GetAsync<IExamRoutineService, PlanResultDto>(office, s => s.PlanAsync(new PlanRoutineRequest(item.Id, routine.RowVersion,
                    [new(new(10, 0), new(13, 0)), new(new(14, 0), new(17, 0))], true), _cancellation));
                if (!isDue)
                    continue;
                _clock.Set(item.From.Value.AddDays(-20), 15);
                await RunAsync<IExamRoutineService>(controller, async s => await s.PublishAsync(item.Id, (await s.GetAsync(item.Id, _cancellation)).RowVersion, _cancellation));
            }
        }
        finally
        {
            _clock.Reset();
        }

        Task<ExamRoutineDto> ReadAsync(int id) => GetAsync<IExamRoutineService, ExamRoutineDto>(controller, s => s.GetAsync(id, _cancellation));
    }

    private async Task AddExternalExaminersAsync()
    {
        var administrator = await AsAsync(DemoPeople.Administrator);
        foreach (var person in ExternalExaminers)
            if (await FindAccountAsync(person.UserName) is null)
                await GetAsync<IUserAccountService, int>(administrator, s => s.CreateAsync(
                    new CreateUserRequest(person.UserName, person.Name, $"{person.UserName}@example.com", null, null, null), _cancellation));
        await SetPasswordsAsync(ExternalExaminers.Select(p => (p.UserName, $"{p.UserName}@example.com")));

        var office = await AsAsync(ExamOffice);
        var existing = await AllAsync<IExternalExaminerService, ExternalExaminerDto>(office, (s, page) => s.SearchAsync(null, page, _cancellation));
        foreach (var person in ExternalExaminers.Where(p => !existing.Exists(e => e.UserName == p.UserName)))
        {
            var account = await RequireAccountAsync(person.UserName);
            await GetAsync<IExternalExaminerService, int>(office, s => s.AddAsync(account.Id,
                new SaveExternalExaminerRequest(person.Name, person.Designation, person.University, person.Department, true), _cancellation));
        }
    }

    /// <summary>The chairman of the committee names the course teachers, one second examiner for every theory course, and the tabulators.</summary>
    private async Task AssignDutiesAsync(int committeeId, IReadOnlyList<ExamPersonDto> people, string chairmanName, string[] tabulators, string secondExaminer)
    {
        var chairman = await AsAsync(chairmanName);
        chairman.HeldRoles = [.. chairman.HeldRoles, new HeldRole(Roles.ExaminationCommitteeChairman)]; // held through the seat, from the next sign-in
        if ((await ReadAsync()).Courses.Any(c => c.DutyTypes.Contains("FirstExaminer")))
            await GetAsync<IExamDutyService, int>(chairman, async s => await s.AssignCourseTeachersAsync(committeeId, (await ReadAsync()).RowVersion, _cancellation));
        foreach (var course in (await ReadAsync()).Courses.Where(c => c.DutyTypes.Contains("SecondExaminer")))
            foreach (var part in course.HasTwoParts ? new[] { "A", "B" } : new string?[] { null })
                await AssignAsync(course.ExamCourseId, "SecondExaminer", part, secondExaminer);
        foreach (var tabulator in tabulators)
            await AssignAsync(null, "Tabulator", null, tabulator);

        Task<CommitteeDto> ReadAsync() => GetAsync<IExamCommitteeService, CommitteeDto>(chairman, s => s.GetAsync(committeeId, _cancellation));

        async Task AssignAsync(int? courseId, string type, string? part, string userName)
        {
            var rowVersion = (await ReadAsync()).RowVersion;
            await RunAsync<IExamDutyService>(chairman, s => s.AssignAsync(new AssignDutyRequest(committeeId, rowVersion, courseId, type, part, null, KeyOf(people, userName)), _cancellation));
        }
    }

    private static string KeyOf(IReadOnlyList<ExamPersonDto> people, string userName)
    {
        var name = DemoPeople.All.SingleOrDefault(p => p.UserName == userName)?.Name ?? ExternalExaminers.Single(p => p.UserName == userName).Name;
        return people.Single(p => p.Name == name).Key;
    }
}
