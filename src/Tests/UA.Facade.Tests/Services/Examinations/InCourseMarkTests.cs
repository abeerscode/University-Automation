using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Common;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;
using UA.Entities.Faculty;
using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Examinations;
using UA.Facade.Implementation.Academics;
using UA.Facade.Implementation.Examinations;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Integration;
using UA.Facade.Tests.Fakes;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using static UA.Facade.Tests.Fakes.Campus;

namespace UA.Facade.Tests.Services.Examinations;

/// <summary>FR-EXM-12, FR-FAC-08, BR-13, BR-14, BR-16: Dr. Sultana marks Algorithms and its lab; Nusrat and Rafid take both. It is 1 March 2027.</summary>
public class InCourseMarkTests
{
    private const string Approval = "CSE-MKUP-2027-0001";
    private const int SultanaUser = 21, KarimUser = 22, Coordinator = 61, Chairman = 62;

    private readonly TeachingCampus _teaching = new();
    private readonly Campus _campus;
    private readonly FakeUser _user = new(SultanaUser);
    private readonly List<RegistrationCourse> _lines = [];
    private readonly List<InCourseAssessment> _tests = [];
    private readonly List<InCourseMark> _marks = [];
    private readonly List<MakeUpTest> _makeUps = [];
    private readonly List<ImportBatch> _imports = [];
    private readonly List<ResultSheet> _sheets = [];
    private readonly List<ImportFileRow> _file = [];
    private readonly InCourseMarkService _service;
    private readonly MakeUpTestService _requests;
    private readonly MyMarksService _mine;
    private readonly IRepository<InCourseAssessment> _testRows;
    private ExportTable? _written;
    private Action? _whileUploading;

    public InCourseMarkTests()
    {
        _campus = _teaching.Campus;
        _campus.Clock.Now = At(2027, 3, 1);
        SetScheme(_teaching.Theory, (MarkComponentType.Attendance, 10), (MarkComponentType.ContinuousAssessment, 30), (MarkComponentType.SemesterFinal, 60));
        SetScheme(_teaching.Lab, (MarkComponentType.Attendance, 10), (MarkComponentType.LabPerformance, 40), (MarkComponentType.FinalLabTest, 30), (MarkComponentType.VivaVoce, 20));
        foreach (var (code, value) in new[] { (ParameterCodes.ClassTestsHeld, 4), (ParameterCodes.ClassTestsCounted, 3), (ParameterCodes.ClassTestsHeldSmallCourse, 3), (ParameterCodes.ClassTestsCountedSmallCourse, 2) })
            _campus.Parameters.GetIntAsync(code, Arg.Any<int?>(), Arg.Any<DateOnly?>(), Arg.Any<CancellationToken>()).Returns(value);
        foreach (var id in new[] { Nusrat, Rafid })
        {
            var registration = new Registration
            {
                Id = _campus.Next(), StudentId = id, Student = _campus.Student(id), AcademicTermId = _campus.Term.Id, AcademicTerm = _campus.Term, SectionId = _campus.SectionA.Id, Section = _campus.SectionA,
                Status = RegistrationStatus.Confirmed
            };
            _campus.Registrations.Add(registration);
            foreach (var offering in new[] { _teaching.Theory, _teaching.Lab })
            {
                var line = new RegistrationCourse { Id = _campus.Next(), RegistrationId = registration.Id, Registration = registration, OfferingId = offering.Id, Offering = offering };
                registration.Courses.Add(line);
                _lines.Add(line);
            }
        }

        var sync = _campus.Saving;
        _campus.Saving = () =>
        {
            sync?.Invoke();
            Sync();
        };

        var attendance = new AttendanceBook(_campus.Terms.AsRepository(), _campus.CalendarEvents.AsRepository(), _campus.Registrations.AsRepository(), _lines.AsRepository(), Empty<AttendanceRecord>(),
            Empty<ExcusedAbsence>(), Empty<AttendanceStanding>(), Empty<AttendanceScale>(), Empty<MentorAssignment>(), Empty<Notification>(), _campus.Parameters, _campus.Notifications, _campus.Clock);
        var book = new InCourseMarkBook(_sheets.AsRepository(), _campus.CalendarEvents.AsRepository(), _campus.Parameters);
        var documents = Substitute.For<IDocumentService>();
        documents.SaveWithAsync(Arg.Any<FileUpload>(), Arg.Any<string>(), Arg.Any<Func<UploadedDocument, Task>>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                _whileUploading?.Invoke();
                return call.Arg<Func<UploadedDocument, Task>>()(new UploadedDocument { Id = 77 });
            });
        var reader = Substitute.For<IImportFileReader>();
        reader.Read(Arg.Any<byte[]>(), Arg.Any<string>(), Arg.Any<int>()).Returns(_ => _file);
        var writer = Substitute.For<IExportFileWriter>();
        writer.Write(Arg.Do<ExportTable>(t => _written = t), Arg.Any<ExportFormat>()).Returns(new FileDownload("x.xlsx", "x", []));
        _testRows = _tests.AsRepository();
        _service = new InCourseMarkService(_campus.Offerings.AsRepository(), _teaching.Teachers.AsRepository(), _lines.AsRepository(), _testRows, _marks.AsRepository(), _makeUps.AsRepository(),
            _imports.AsRepository(), book, attendance, documents, reader, writer, _campus.Access, _user, _campus.Clock, _campus.UnitOfWork);
        _campus.Approvals.RequireAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<int?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>()).ThrowsAsync(new BusinessRuleException("BR-41", "No."));
        _campus.Approvals.RequireAsync(Approval, ApprovalTypeCodes.MakeUpTest, Cse, ApprovingBodyCodes.DepartmentChairman, Arg.Any<CancellationToken>()).Returns(31);
        _requests = new MakeUpTestService(_makeUps.AsRepository(), _tests.AsRepository(), _marks.AsRepository(), _lines.AsRepository(), _campus.Students.AsRepository(), Empty<UserAccount>(), book, attendance,
            documents, _campus.Approvals, _campus.Access, _user, _campus.Clock, _campus.UnitOfWork);
        _mine = new MyMarksService(_campus.Students.AsRepository(), _campus.Registrations.AsRepository(), _lines.AsRepository(), _tests.AsRepository(), book, attendance, _user);
        AsTeacher(SultanaUser);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Offering Theory => _teaching.Theory;

    private Offering Lab => _teaching.Lab;

    private static IRepository<T> Empty<T>() where T : EntityBase => TeachingCampus.Empty<T>();

    [Fact]
    public async Task FREXM12_The_teacher_enters_a_test_and_the_best_3_of_4_count()
    {
        foreach (var (nusrat, rafid) in new[] { (18m, 10m), (14m, 12m), (16m, 8m) })
            await EnterAsync(await AddTestAsync(), (Nusrat, nusrat), (Rafid, rafid));
        Assert.All((await _service.GetCourseAsync(Theory.Id, Token)).Rows, r => Assert.Null(r.PartMarks[0])); // one test is missing

        await EnterAsync(await AddTestAsync(), (Nusrat, 5m), (Rafid, null));

        var course = await _service.GetCourseAsync(Theory.Id, Token);
        Assert.Equal(["Class test 1", "Class test 2", "Class test 3", "Class test 4"], course.Parts.Single().Assessments.Select(a => a.Name));
        Assert.Equal([24m, 15m], course.Rows.Select(r => r.PartMarks[0]!.Value));
        Assert.True(course.Rows[1].Cells[3]!.IsAbsent);
        Assert.False(course.Parts.Single().MayAddTest);
        await RefusedAsync("BR-13", () => AddTestAsync());
    }

    [Theory]
    [InlineData("3.00", 4, 3)]
    [InlineData("2.75", 3, 2)]
    public async Task BR13_A_course_of_3_credits_has_4_tests_of_which_3_count_and_a_smaller_one_3_and_2(string credits, int held, int counted)
    {
        Theory.CurriculumCourse.Credits = decimal.Parse(credits, System.Globalization.CultureInfo.InvariantCulture);
        for (var no = 1; no <= held; no++)
            await EnterAsync(await AddTestAsync(), (Nusrat, no == 1 ? 0m : 20m), (Rafid, no == 1 ? 20m : 0m));

        var course = await _service.GetCourseAsync(Theory.Id, Token);
        Assert.Equal((held, counted, false), (course.Parts[0].Held, course.Parts[0].Counted, course.Parts[0].MayAddTest));
        Assert.Equal([30m, 30m / counted], course.Rows.Select(r => r.PartMarks[0]!.Value));
    }

    [Fact]
    public async Task FREXM12_A_missing_mark_or_one_out_of_range_saves_nothing()
    {
        var test = await AddTestAsync();
        _campus.UnitOfWork.ClearReceivedCalls();

        await RefusedAsync("FR-EXM-12", () => EnterAsync(test, (Nusrat, 18m)));
        await RefusedAsync("FR-EXM-12", () => EnterAsync(test, (Nusrat, 18m), (Rafid, 20.5m)));
        await RefusedAsync("FR-EXM-12", () => EnterAsync(test, (Nusrat, 18m), (Rafid, -1m)));
        await RefusedAsync("FR-EXM-12", () => _service.SaveMarksAsync(new SaveMarksRequest(KeyOf(test), VersionOf(test), [new(Nusrat, 18, false), new(Rafid, null, false)]), Token));
        await RefusedAsync("FR-EXM-12", () => _service.SaveMarksAsync(new SaveMarksRequest(KeyOf(test), VersionOf(test), [new(Nusrat, 18, false), new(Rafid, 4, true)]), Token));
        await RefusedAsync("FR-EXM-12", () => EnterAsync(test, (Nusrat, 18m), (Rafid, 4m), ("26109999", 4m)));

        Assert.Empty(_marks);
        await _campus.UnitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FREXM12_Marks_are_saved_once_and_a_second_person_is_found()
    {
        var test = await AddTestAsync();
        _campus.UnitOfWork.ClearReceivedCalls();
        await EnterAsync(test, (Nusrat, 18m), (Rafid, 12m));
        await _campus.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());

        await Assert.ThrowsAsync<ConcurrencyException>(() => _service.SaveMarksAsync(new SaveMarksRequest(KeyOf(test), "b2xk", [new(Nusrat, 1, false), new(Rafid, 1, false)]), Token));
        Assert.Equal(18, MarkOf(test, Nusrat).Marks);
    }

    [Fact]
    public async Task FREXM12_No_marks_before_the_day_of_the_test()
    {
        var test = await AddTestAsync(new(2027, 3, 8));
        Assert.Contains("8 Mar 2027", (await _service.GetSheetAsync(KeyOf(test), Token)).Assessment.CannotEnter);
        await RefusedAsync("FR-EXM-12", () => EnterAsync(test, (Nusrat, 18m), (Rafid, 12m)));
    }

    [Fact]
    public async Task FRFAC08_Only_a_teacher_with_a_current_assignment_sees_and_enters_the_marks()
    {
        var test = await AddTestAsync();
        AsTeacher(KarimUser);

        Assert.Empty((await _service.GetMineAsync(null, Token)).Offerings);
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetCourseAsync(Theory.Id, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetSheetAsync(KeyOf(test), Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => EnterAsync(test, (Nusrat, 18m), (Rafid, 12m)));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetTemplateAsync(KeyOf(test), Token));

        Enter(SultanaUser); // the right person without the permission
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetCourseAsync(Theory.Id, Token));

        AsTeacher(SultanaUser);
        _teaching.Current(Theory).EndedAt = At(2027, 2, 28);
        await Assert.ThrowsAsync<AccessDeniedException>(() => EnterAsync(test, (Nusrat, 18m), (Rafid, 12m)));
    }

    [Fact]
    public async Task FRFAC08_In_a_shared_course_the_teacher_of_the_part_enters_it()
    {
        Give(_teaching.Current(Lab), MarkComponentType.LabPerformance);
        Give(_teaching.Teach(Lab, TeachingCampus.Karim), MarkComponentType.VivaVoce);

        var parts = (await _service.GetCourseAsync(Lab.Id, Token)).Parts.ToDictionary(p => p.Part, p => p.CannotEnter);
        Assert.Null(parts["LabPerformance"]);
        Assert.NotNull(parts["VivaVoce"]);
        await EnterWholeAsync(MarkComponentType.LabPerformance, 35, 30);
        await Assert.ThrowsAsync<AccessDeniedException>(() => EnterWholeAsync(MarkComponentType.VivaVoce, 15, 12));

        AsTeacher(KarimUser);
        await EnterWholeAsync(MarkComponentType.VivaVoce, 15, 12);
        Assert.Equal([MarkComponentType.LabPerformance, MarkComponentType.VivaVoce], _tests.Select(t => t.ComponentType));
    }

    [Fact]
    public async Task BR14_A_part_of_the_lab_is_marked_as_a_whole()
    {
        await EnterWholeAsync(MarkComponentType.LabPerformance, 35.5m, 30);
        await EnterWholeAsync(MarkComponentType.LabPerformance, 36, 30);

        var part = Assert.Single(_tests);
        Assert.Equal((AssessmentKind.WholeComponent, 40m, (DateOnly?)null), (part.Kind, part.MaxMarks, part.HeldOn));
        var course = await _service.GetCourseAsync(Lab.Id, Token);
        Assert.Equal([36m, null, null], course.Rows[0].PartMarks);
        Assert.Equal(3, course.Rows[0].Cells.Count);
        await RefusedAsync("FR-EXM-12", () => _service.SaveTestAsync(new SaveTestRequest(Lab.Id, null, "", "ClassTest", _campus.Clock.Today, 20), Token));
    }

    [Theory]
    [InlineData(ResultSheetStatus.Open, true)]
    [InlineData(ResultSheetStatus.Tabulation, true)]
    [InlineData(ResultSheetStatus.Submitted, false)]
    [InlineData(ResultSheetStatus.Published, false)]
    public async Task FREXM12_Marks_change_until_the_committee_submits_the_result(ResultSheetStatus status, bool mayChange)
    {
        var test = await AddTestAsync();
        _sheets.Add(new ResultSheet
        {
            Status = status, ExamEvent = new ExamEvent { EventType = ExamEventType.SemesterFinal }, ExamCommittee = new ExamCommittee { BatchId = Theory.Section.BatchId, AcademicTermId = _campus.Term.Id }
        });

        if (mayChange)
        {
            await EnterAsync(test, (Nusrat, 18m), (Rafid, 12m));
            return;
        }

        Assert.NotNull((await _service.GetCourseAsync(Theory.Id, Token)).Locked);
        await RefusedAsync("FR-EXM-12", () => EnterAsync(test, (Nusrat, 18m), (Rafid, 12m)));
        await RefusedAsync("FR-EXM-12", () => AddTestAsync());
        await RefusedAsync("FR-EXM-12", () => _service.CancelTestAsync(Theory.Id, test.Id, VersionOf(test), Token));
    }

    [Fact]
    public async Task FREXM12_A_test_is_changed_or_taken_out_within_its_marks()
    {
        var test = await AddTestAsync();
        await _service.SaveTestAsync(new SaveTestRequest(Theory.Id, test.Id, VersionOf(test), "MidSemesterTest", new(2027, 2, 20), 25), Token);
        Assert.Equal((AssessmentKind.MidSemesterTest, new DateOnly(2027, 2, 20), 25m), (test.Kind, test.HeldOn!.Value, test.MaxMarks));
        await RefusedAsync("FR-EXM-12", () => AddTestAsync(new(2027, 7, 1))); // the next semester

        await EnterAsync(test, (Nusrat, 24m), (Rafid, 12m));
        await RefusedAsync("FR-EXM-12", () => _service.SaveTestAsync(new SaveTestRequest(Theory.Id, test.Id, VersionOf(test), "MidSemesterTest", new(2027, 2, 20), 20), Token));
        await RefusedAsync("FR-EXM-12", () => _service.SaveTestAsync(new SaveTestRequest(Theory.Id, test.Id, VersionOf(test), "MidSemesterTest", new(2027, 3, 20), 25), Token));
        await RefusedAsync("FR-EXM-12", () => _service.CancelTestAsync(Theory.Id, test.Id, VersionOf(test), Token));

        var mistake = await AddTestAsync();
        await _service.CancelTestAsync(Theory.Id, mistake.Id, VersionOf(mistake), Token);
        Assert.NotNull(mistake.CancelledAt);
        Assert.Equal(2, (await AddTestAsync()).AssessmentNo); // the number is free again
    }

    [Fact]
    public async Task FREXM12_The_file_brings_the_marks_of_the_whole_class()
    {
        var test = await AddTestAsync();
        await _service.GetTemplateAsync(KeyOf(test), Token);
        Assert.Equal([Nusrat, Rafid], _written!.Rows.Select(r => r[0]));

        SetFile(["Student ID", "Name", "Marks"], [Nusrat, "Nusrat Jahan", "17.5"], [Rafid, "", "a"]);
        var result = await ImportAsync(test);

        Assert.Equal((2, 0), (result.Saved, result.Problems.Count));
        Assert.Equal(17.5m, MarkOf(test, Nusrat).Marks);
        Assert.True(MarkOf(test, Rafid).IsAbsent);
        Assert.Equal((ImportType.InCourseMark, ImportStatus.Imported), (_imports.Single().ImportType, _imports.Single().Status));
    }

    [Fact]
    public async Task FREXM12_A_file_with_one_wrong_row_saves_no_mark_and_keeps_the_marks_out_of_the_log()
    {
        var test = await AddTestAsync();
        SetFile(["Student ID", "Marks"], [Nusrat, "21"], [Nusrat, "10"], ["26109999", "12"], [Rafid, "good"]);

        var result = await ImportAsync(test);

        Assert.Equal(0, result.Saved);
        Assert.Equal([(2, "Marks"), (3, "Student ID"), (4, "Student ID"), (5, "Marks")], result.Problems.Select(p => (p.RowNo, p.Column)));
        Assert.Empty(_marks);
        var import = _imports.Single();
        Assert.Equal(ImportStatus.Rejected, import.Status);
        Assert.All(import.Errors.Where(e => e.ColumnName == "Marks"), e => Assert.Null(e.RejectedValue)); // Q-05
    }

    [Fact]
    public async Task SR18_The_corrected_file_follows_a_refused_one_on_the_same_page()
    {
        var test = await AddTestAsync();
        SetFile(["Student ID", "Marks"], [Nusrat, "18"], [new string('9', 900), "12"], [Rafid, "12"]);
        Assert.Single((await ImportAsync(test)).Problems);
        Assert.Equal(500, _imports.Single().Errors.Single().RejectedValue!.Length);
        _testRows.DidNotReceive().Update(Arg.Any<InCourseAssessment>()); // its RowVersion stays, and the page keeps working

        // A part marked as a whole has no row before its first marks.
        var whole = new AssessmentKey(Lab.Id, nameof(MarkComponentType.VivaVoce), null);
        SetFile(["Student ID", "Marks"], [Nusrat, "18"]);
        Assert.Single((await _service.ImportAsync(whole, "", new FileUpload("viva.xlsx", [1]), Token)).Problems);
        Assert.Equal([test], _tests);
        SetFile(["Student ID", "Marks"], [Nusrat, "18"], [Rafid, "12"]);
        Assert.Equal(2, (await _service.ImportAsync(whole, "", new FileUpload("viva.xlsx", [1]), Token)).Saved);
        Assert.Equal(2, _tests.Count);
    }

    [Fact]
    public async Task SR12_Marks_saved_by_somebody_else_during_the_upload_are_not_overwritten()
    {
        var test = await AddTestAsync();
        await EnterAsync(test, (Nusrat, 18m), (Rafid, 12m));
        SetFile(["Student ID", "Marks"], [Nusrat, "1"], [Rafid, "1"]);
        _whileUploading = () => test.RowVersion = [9];

        await Assert.ThrowsAsync<ConcurrencyException>(() => ImportAsync(test));
        Assert.Equal(18, MarkOf(test, Nusrat).Marks);
    }

    [Fact]
    public async Task FREXM12_A_file_without_one_student_or_without_a_mark_saves_nothing()
    {
        var test = await AddTestAsync();
        SetFile(["Student ID", "Marks"], [Nusrat, "18"]);
        var problem = Assert.Single((await ImportAsync(test)).Problems);
        Assert.Contains("Rafid Hasan", problem.Message);

        SetFile(["Student ID", "Marks"], [Nusrat, "18"], [Rafid, ""]);
        Assert.Equal(3, Assert.Single((await ImportAsync(test)).Problems).RowNo);
        Assert.Empty(_marks);
    }

    [Fact]
    public async Task BR16_A_make_up_mark_waits_for_the_approval_of_the_Chairman()
    {
        var test = await AddTestAsync();
        await EnterAsync(test, (Nusrat, 18m), (Rafid, null));
        var request = await RequestAsync(Rafid, test);

        AsTeacher(SultanaUser);
        await RefusedAsync("BR-16", () => EnterAsync(test, (Nusrat, 18m), (Rafid, 15m)));
        SetFile(["Student ID", "Marks"], [Nusrat, "18"], [Rafid, "15"]);
        Assert.Contains("Chairman", Assert.Single((await ImportAsync(test)).Problems).Message);
        await EnterAsync(test, (Nusrat, 17m), (Rafid, null)); // everything else can change

        AsChairman();
        await _requests.ApproveAsync(request.Id, VersionOf(request), Approval, Token);
        Assert.Equal((MakeUpTestStatus.Approved, 31, Chairman), (request.Status, request.ApprovalRecordId!.Value, request.DecidedBy!.Value));

        AsTeacher(SultanaUser);
        await EnterAsync(test, (Nusrat, 17m), (Rafid, 15m));
        Assert.Equal((15m, request.Id), (MarkOf(test, Rafid).Marks!.Value, MarkOf(test, Rafid).MakeUpTestId!.Value));
        Assert.Null(MarkOf(test, Nusrat).MakeUpTestId);
        Assert.True((await _service.GetCourseAsync(Theory.Id, Token)).Rows[1].Cells[0]!.IsMakeUp);

        await EnterAsync(test, (Nusrat, 17m), (Rafid, null)); // absent in the make-up test as well
        Assert.Null(MarkOf(test, Rafid).MakeUpTestId);
    }

    [Fact]
    public async Task BR16_A_refused_student_stays_absent()
    {
        var test = await AddTestAsync();
        await EnterAsync(test, (Nusrat, 18m), (Rafid, null));
        var request = await RequestAsync(Rafid, test);
        AsChairman();
        await RefusedAsync("BR-16", () => _requests.RefuseAsync(request.Id, VersionOf(request), " ", Token));
        await _requests.RefuseAsync(request.Id, VersionOf(request), "No certificate", Token);
        await RefusedAsync("BR-16", () => _requests.ApproveAsync(request.Id, VersionOf(request), Approval, Token));

        AsTeacher(SultanaUser);
        await RefusedAsync("BR-16", () => EnterAsync(test, (Nusrat, 18m), (Rafid, 15m)));
    }

    [Fact]
    public async Task BR16_One_make_up_test_per_course_for_a_missed_class_test()
    {
        var (first, second, assignment) = (await AddTestAsync(), await AddTestAsync(), await AddTestAsync(kind: "Assignment"));
        await AddTestAsync(new(2027, 3, 8)); // not held yet
        await EnterAsync(first, (Nusrat, 18m), (Rafid, null));
        await EnterAsync(assignment, (Nusrat, 18m), (Rafid, null));
        AsCoordinator();
        Assert.Equal([first.Id, second.Id], (await _requests.FindMissedAsync(Rafid, Token)).Tests.Select(t => t.AssessmentId)); // no assignment
        Assert.Equal([second.Id], (await _requests.FindMissedAsync(Nusrat, Token)).Tests.Select(t => t.AssessmentId)); // has a mark in the first

        await RefusedAsync("BR-16", () => _requests.RequestAsync(new RequestMakeUpRequest(Rafid, first.Id, "Holiday", null), Token));
        await RequestAsync(Rafid, first);
        Assert.Empty((await _requests.FindMissedAsync(Rafid, Token)).Tests);
        await RefusedAsync("BR-16", () => RequestAsync(Rafid, second));

        AsChairman();
        await _requests.RefuseAsync(_makeUps[0].Id, VersionOf(_makeUps[0]), "Another test", Token);
        await RequestAsync(Rafid, second); // a refused request does not count
    }

    [Fact]
    public async Task BR16_Nothing_is_made_up_after_the_start_of_the_semester_final()
    {
        var test = await AddTestAsync();
        await EnterAsync(test, (Nusrat, 18m), (Rafid, null));
        var request = await RequestAsync(Rafid, test);

        _campus.Clock.Now = At(2027, 5, 20); // the first day of the examinations
        await RefusedAsync("BR-16", () => _requests.FindMissedAsync(Nusrat, Token));
        AsChairman();
        await RefusedAsync("BR-16", () => _requests.ApproveAsync(request.Id, VersionOf(request), Approval, Token));
        _campus.Clock.Now = At(2027, 5, 19);
        await _requests.ApproveAsync(request.Id, VersionOf(request), Approval, Token);
    }

    [Fact]
    public async Task BR41_BR43_The_Chairman_decides_with_an_approval_and_not_on_the_own_request()
    {
        var test = await AddTestAsync();
        await EnterAsync(test, (Nusrat, 18m), (Rafid, null));
        var request = await RequestAsync(Rafid, test);

        AsCoordinator();
        await Assert.ThrowsAsync<AccessDeniedException>(() => _requests.ApproveAsync(request.Id, VersionOf(request), Approval, Token));
        AsChairman();
        await RefusedAsync("BR-41", () => _requests.ApproveAsync(request.Id, VersionOf(request), "WRONG", Token));
        await Assert.ThrowsAsync<ConcurrencyException>(() => _requests.ApproveAsync(request.Id, "b2xk", Approval, Token));
        request.CreatedBy = Chairman;
        Assert.False((await _requests.GetAsync(request.Id, Token)).MayDecide);
        await RefusedAsync("BR-43", () => _requests.ApproveAsync(request.Id, VersionOf(request), Approval, Token));
        Assert.Equal(MakeUpTestStatus.Requested, request.Status);
    }

    [Fact]
    public async Task SR04_Another_department_neither_sees_nor_asks()
    {
        var test = await AddTestAsync();
        await EnterAsync(test, (Nusrat, 18m), (Rafid, null));
        var request = await RequestAsync(Rafid, test);

        Enter(Coordinator, Bba, Permissions.MakeUpTestRequest, Permissions.MakeUpTestApprove);
        Assert.Empty((await _requests.ListAsync(null, 1, Token)).Items);
        Assert.Equal(0, await _requests.CountWaitingAsync(Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _requests.GetAsync(request.Id, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _requests.FindMissedAsync(Nusrat, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _requests.ApproveAsync(request.Id, VersionOf(request), Approval, Token));

        AsChairman();
        Assert.Equal(1, await _requests.CountWaitingAsync(Token));
        Assert.True(Assert.Single((await _requests.ListAsync("Requested", 1, Token)).Items).MayDecide);
        Enter(Coordinator, Cse);
        Assert.Null(await _requests.CountWaitingAsync(Token));
    }

    [Fact]
    public async Task UR10_A_student_sees_only_the_own_marks_once_they_are_entered()
    {
        var test = await AddTestAsync();
        Enter(NusratUser, Cse);
        Assert.Null((await TheoryOfAsync()).Tests.Single().Mark);

        AsTeacher(SultanaUser);
        await EnterAsync(test, (Nusrat, 18m), (Rafid, null));
        Enter(NusratUser, Cse);
        var mine = await TheoryOfAsync();
        Assert.Equal(18, mine.Tests.Single().Mark!.Marks);
        Assert.Null(mine.Marks); // 3 tests are still to come
        Enter(RafidUser, Cse);
        Assert.True((await TheoryOfAsync()).Tests.Single().Mark!.IsAbsent);
        Enter(SultanaUser, Cse);
        Assert.Null(await _mine.GetAsync(null, Token));
    }

    [Fact]
    public async Task FRFAC07_The_teacher_sees_how_many_marks_are_missing()
    {
        var test = await AddTestAsync();
        await AddTestAsync(new(2027, 3, 8));
        Assert.Equal(2, await _service.CountMissingAsync(Token)); // the second test is not held yet
        var mine = (await _service.GetMineAsync(null, Token)).Offerings.ToDictionary(o => o.OfferingId);
        Assert.Equal((2, 2, 2), (mine[Theory.Id].Students, mine[Theory.Id].Tests, mine[Theory.Id].Missing));
        Assert.Equal((2, 0, 0), (mine[Lab.Id].Students, mine[Lab.Id].Tests, mine[Lab.Id].Missing));

        await EnterAsync(test, (Nusrat, 18m), (Rafid, null));
        Assert.Equal(0, await _service.CountMissingAsync(Token));
        AsTeacher(KarimUser);
        Assert.Null(await _service.CountMissingAsync(Token));
    }

    [Fact]
    public async Task FRFAC08_Marks_that_the_teacher_cannot_enter_are_not_missing()
    {
        Give(_teaching.Current(Lab), MarkComponentType.LabPerformance);
        Give(_teaching.Teach(Lab, TeachingCampus.Karim), MarkComponentType.VivaVoce);
        _tests.Add(new InCourseAssessment { Id = 90, OfferingId = Lab.Id, ComponentType = MarkComponentType.VivaVoce, AssessmentNo = 1, Kind = AssessmentKind.WholeComponent, MaxMarks = 20, RowVersion = [5] });

        Assert.Equal(0, await _service.CountMissingAsync(Token)); // the viva voce is the part of Mr. Karim
        AsTeacher(KarimUser);
        Assert.Equal(2, await _service.CountMissingAsync(Token));

        _sheets.Add(new ResultSheet
        {
            Status = ResultSheetStatus.Submitted, ExamEvent = new ExamEvent { EventType = ExamEventType.SemesterFinal },
            ExamCommittee = new ExamCommittee { BatchId = Lab.Section.BatchId, AcademicTermId = _campus.Term.Id }
        });
        Assert.Equal(0, await _service.CountMissingAsync(Token));
    }

    private async Task<MyPartMarksDto> TheoryOfAsync() => (await _mine.GetAsync(null, Token))!.Courses.Single(c => c.Code == "CSE-2101").Parts.Single();

    private async Task<InCourseAssessment> AddTestAsync(DateOnly? on = null, string kind = "ClassTest")
    {
        await _service.SaveTestAsync(new SaveTestRequest(Theory.Id, null, "", kind, on ?? new(2027, 2, 15), 20), Token);
        return _tests[^1];
    }

    /// <summary>Null marks: absent.</summary>
    private Task EnterAsync(InCourseAssessment test, params (string StudentId, decimal? Marks)[] marks) =>
        _service.SaveMarksAsync(new SaveMarksRequest(KeyOf(test), VersionOf(test), [.. marks.Select(m => new MarkEntry(m.StudentId, m.Marks, m.Marks is null))]), Token);

    private async Task EnterWholeAsync(MarkComponentType part, decimal nusrat, decimal rafid)
    {
        var saved = _tests.Find(t => t.ComponentType == part);
        await _service.SaveMarksAsync(new SaveMarksRequest(new AssessmentKey(Lab.Id, part.ToString(), saved?.Id), saved is null ? "" : VersionOf(saved), [new(Nusrat, nusrat, false), new(Rafid, rafid, false)]), Token);
    }

    private Task<MarkImportDto> ImportAsync(InCourseAssessment test) => _service.ImportAsync(KeyOf(test), VersionOf(test), new FileUpload("marks.xlsx", [1]), Token);

    private async Task<MakeUpTest> RequestAsync(string studentId, InCourseAssessment test)
    {
        AsCoordinator();
        var id = await _requests.RequestAsync(new RequestMakeUpRequest(studentId, test.Id, "Illness", new FileUpload("certificate.pdf", [1])), Token);
        return _makeUps.Single(m => m.Id == id);
    }

    private void SetFile(params string[][] rows)
    {
        _file.Clear();
        _file.AddRange(rows.Select((cells, i) => new ImportFileRow(i + 1, cells)));
    }

    private InCourseMark MarkOf(InCourseAssessment test, string studentId) => _marks.Single(m => m.InCourseAssessmentId == test.Id && m.StudentId == studentId);

    private static AssessmentKey KeyOf(InCourseAssessment test) => new(test.OfferingId, test.ComponentType.ToString(), test.Id);

    private static string VersionOf(AuditableEntity row) => TeachingCampus.VersionOf(row);

    private static async Task RefusedAsync(string ruleId, Func<Task> work) => Assert.Equal(ruleId, (await Assert.ThrowsAsync<BusinessRuleException>(work)).RuleId);

    private void SetScheme(Offering offering, params (MarkComponentType Component, decimal Marks)[] parts)
    {
        offering.MarkSchemeVersion = new MarkSchemeVersion { Id = offering.Id };
        foreach (var (component, marks) in parts)
            offering.MarkSchemeVersion.Components.Add(new MarkSchemeComponent { ComponentType = component, MaxMarks = marks, SortOrder = (byte)offering.MarkSchemeVersion.Components.Count });
    }

    private static void Give(OfferingTeacher teacher, MarkComponentType part) => teacher.Duties.Add(new OfferingTeacherDuty { OfferingTeacher = teacher, OfferingId = teacher.OfferingId, ComponentType = part });

    private void AsTeacher(int userId) => Enter(userId, Cse, Permissions.InCourseMarkEnter);

    private void AsCoordinator() => Enter(Coordinator, Cse, Permissions.MakeUpTestRequest);

    private void AsChairman() => Enter(Chairman, Cse, Permissions.MakeUpTestApprove);

    private void Enter(int userId, int departmentId = Cse, params string[] permissions)
    {
        _user.UserId = userId;
        var (own, nowhere) = (new AccessScopeDto(false, [departmentId], ["Role"]), new AccessScopeDto(false, [], []));
        _campus.Access.FindScopeAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(call => permissions.Contains(call.ArgAt<string>(0)) ? own : nowhere);
        _campus.Access.RequireAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(call => permissions.Contains(call.ArgAt<string>(0)) ? own : throw new AccessDeniedException("No."));
        _campus.Access.RequireForAsync(Arg.Any<string>(), Arg.Any<int?>(), Arg.Any<CancellationToken>())
            .Returns(call => permissions.Contains(call.ArgAt<string>(0)) && call.ArgAt<int?>(1) == departmentId ? Task.CompletedTask : throw new AccessDeniedException("No."));
    }

    /// <summary>What EF Core does when it saves.</summary>
    private void Sync()
    {
        foreach (var test in _tests)
        {
            test.Offering ??= _campus.Offerings.Single(o => o.Id == test.OfferingId);
            if (test.RowVersion.Length == 0)
                test.RowVersion = [5];
        }

        foreach (var mark in _marks)
        {
            mark.InCourseAssessmentId = mark.InCourseAssessment.Id;
            if (!mark.InCourseAssessment.Marks.Contains(mark))
                mark.InCourseAssessment.Marks.Add(mark);
        }

        foreach (var makeUp in _makeUps)
        {
            (makeUp.InCourseAssessment, makeUp.Student, makeUp.CreatedBy) = (_tests.Single(t => t.Id == makeUp.InCourseAssessmentId), _campus.Student(makeUp.StudentId), makeUp.CreatedBy ?? Coordinator);
            makeUp.EvidenceDocumentId ??= makeUp.EvidenceDocument?.Id;
            if (makeUp.RowVersion.Length == 0)
                makeUp.RowVersion = [6];
        }
    }
}
