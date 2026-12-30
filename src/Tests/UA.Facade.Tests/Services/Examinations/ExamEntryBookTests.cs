using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;
using UA.Entities.Finance.Enums;
using UA.Entities.Students.Enums;
using UA.Facade.Implementation.Examinations;
using UA.Facade.Tests.Fakes;
using UA.Framework.Exceptions;
using static UA.Facade.Tests.Fakes.Campus;

namespace UA.Facade.Tests.Services.Examinations;

/// <summary>FR-EXM-04, FR-FIN-03, FR-FIN-14, FR-STU-04, BR-22, BR-23, BR-42: the exam entry form with its courses and its dues.</summary>
public class ExamEntryBookTests
{
    private readonly Campus _campus = new();
    private readonly FakeUser _user = new(NusratUser);
    private readonly List<ExamSitting> _sittings = [];
    private readonly MyExamEntryService _mine;

    public ExamEntryBookTests()
    {
        var routine = new ExamRoutineBook(_campus.ExamCourses.AsRepository(), Empty<ExamSlot>(), _sittings.AsRepository(), _campus.Offerings.AsRepository(), Empty<RegistrationCourse>(), Empty<Room>(),
            _campus.CalendarEvents.AsRepository(), Empty<WeeklyHoliday>(), _campus.Students.AsRepository(), _campus.Notifications, _campus.Clock);
        _mine = new MyExamEntryService(_campus.Students.AsRepository(), _campus.Exams.AsRepository(), _campus.Accounts.AsRepository(), _campus.Entry, routine, _campus.Ledger, _user,
            _campus.Clock, _campus.UnitOfWork);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static DataAccess.Interface.Common.IRepository<T> Empty<T>() where T : Entities.Common.EntityBase => TeachingCampus.Empty<T>();

    private ExamEntryForm Form => _campus.Forms.Single(f => f.CancelledAt is null);

    /// <summary>A confirmed registration, and the first day of the entry form.</summary>
    private async Task<Registration> ConfirmAsync(string id = Nusrat)
    {
        _campus.Clock.Now = At(2027, 1, 3);
        var registration = await _campus.OpenRegistrationAsync(id);
        await _campus.Registration.SubmitAsync(registration, _campus.Account(id), (await _campus.Registration.FindTermAsync(Token))!, Token);
        await _campus.PayAsync(id, SemesterFee, registration.SemesterFeeDue!);
        Assert.Equal(RegistrationStatus.Confirmed, registration.Status);
        _campus.Clock.Now = At(2027, 4, 20);
        return registration;
    }

    private Task SubmitAsync(ExamEvent exam, decimal? fine = null, params int[] chosen) => _mine.SubmitAsync(exam.Id, chosen, fine, Token);

    private static IEnumerable<int> CoursesOf(ExamEntryForm form) => form.Courses.Where(c => c.RemovedAt is null).Select(c => c.ExamCourse.CurriculumCourseId);

    [Fact]
    public async Task FREXM04_The_form_has_the_registered_courses_and_the_examination_fee_by_type_of_course()
    {
        await ConfirmAsync();
        var exam = _campus.AddExam(_campus.Algorithms, _campus.AlgorithmsLab, _campus.Mathematics);
        var page = Assert.Single(await _mine.GetAsync(Token));
        Assert.Equal((TheoryFee + SessionalFee, null, null), (page.ExaminationFee, page.LateFine, page.Problem));

        await SubmitAsync(exam);

        Assert.Equal([_campus.Algorithms.Id, _campus.AlgorithmsLab.Id], CoursesOf(Form));
        Assert.Equal((TheoryFee + SessionalFee, new DateOnly(2027, 5, 6)), (Form.ExamFeeDue!.Amount, Form.ExamFeeDue.DueDate));
        await Assert.ThrowsAsync<BusinessRuleException>(() => SubmitAsync(exam)); // nothing changed
    }

    [Fact]
    public async Task FREXM04_Without_a_confirmed_registration_or_while_a_course_is_not_set_up_there_is_no_form()
    {
        var exam = _campus.AddExam(_campus.Algorithms);
        _campus.Clock.Now = At(2027, 4, 20);
        await Assert.ThrowsAsync<BusinessRuleException>(() => SubmitAsync(exam));

        await ConfirmAsync();
        await Assert.ThrowsAsync<BusinessRuleException>(() => SubmitAsync(exam)); // the sessional has no committee yet
        _campus.Examine(exam, _campus.AlgorithmsLab);
        await SubmitAsync(exam);
        Assert.Equal(2, Form.Courses.Count);
    }

    [Fact]
    public async Task FREXM06_The_student_sees_the_day_of_each_paper_once_the_routine_is_published()
    {
        await ConfirmAsync();
        var exam = _campus.AddExam(_campus.Algorithms, _campus.AlgorithmsLab);
        await SubmitAsync(exam);
        var paper = exam.Courses.Single(c => c.CurriculumCourseId == _campus.Algorithms.Id);
        var slot = new ExamSlot { ExamEventId = exam.Id, ExamEvent = exam, ExamDate = new(2027, 5, 24), StartTime = new(10, 0), EndTime = new(13, 0) };
        _sittings.Add(new ExamSitting { ExamEventId = exam.Id, ExamCourseId = paper.Id, ExamCourse = paper, ExamSlot = slot });
        Assert.False(Assert.Single(await _mine.GetAsync(Token)).HasDates); // a draft

        exam.RoutinePublishedAt = _campus.Clock.Now;
        var courses = Assert.Single(await _mine.GetAsync(Token)).Courses.ToDictionary(c => c.Code);
        Assert.Equal((new DateOnly(2027, 5, 24), new TimeOnly(10, 0)), (courses["CSE-2101"].ExamDate!.Value, courses["CSE-2101"].ExamTime!.Start));
        Assert.Null(courses["CSE-2102"].ExamDate); // the lab has no written paper
    }

    [Fact]
    public async Task FRFIN14_The_late_window_costs_the_fine_once()
    {
        await ConfirmAsync();
        var math = _campus.AddResult(Nusrat, _campus.Mathematics, "F", 0);
        var exam = _campus.AddExam(_campus.Algorithms, _campus.AlgorithmsLab, _campus.Mathematics);
        var retake = exam.Courses.Single(c => c.CurriculumCourseId == math.CurriculumCourseId);
        _campus.Clock.Now = At(2027, 5, 2);

        await Assert.ThrowsAsync<BusinessRuleException>(() => SubmitAsync(exam));
        Assert.Empty(_campus.Forms);
        await SubmitAsync(exam, LateFine);
        await SubmitAsync(exam, null, retake.Id); // a second late change

        Assert.Equal(TheoryFee + SessionalFee + LateFine + RetakeFee, _campus.Balance(Nusrat));
        _campus.Clock.Now = At(2027, 5, 7);
        await Assert.ThrowsAsync<BusinessRuleException>(() => SubmitAsync(exam));
    }

    [Fact]
    public async Task BR22_A_failed_course_is_offered_as_a_retake_until_the_attempts_are_used()
    {
        await ConfirmAsync();
        _campus.AddResult(Nusrat, _campus.Mathematics, "F", 0);
        var exam = _campus.AddExam(_campus.Algorithms, _campus.AlgorithmsLab, _campus.Mathematics);

        var offer = Assert.Single(Assert.Single(await _mine.GetAsync(Token)).Offers);
        Assert.Equal(("Retake", "F", 2, RetakeFee), (offer.EntryType, offer.EarlierGrade, offer.AttemptsLeft, offer.Fee));
        await SubmitAsync(exam, null, offer.ExamCourseId);
        Assert.Equal(_campus.Results[0].Id, Form.Courses.Single(c => c.EntryType == ExamEntryType.Retake).EarlierResultId);

        _user.UserId = RafidUser;
        await ConfirmAsync(Rafid);
        _campus.AddResult(Rafid, _campus.Mathematics, "F", 0);
        _campus.AddResult(Rafid, _campus.Mathematics, "F", 0, ExamEntryType.Retake, 2);
        _campus.AddResult(Rafid, _campus.Mathematics, "F", 0, ExamEntryType.Retake, 3);
        Assert.Empty(Assert.Single(await _mine.GetAsync(Token)).Offers);
        await Assert.ThrowsAsync<BusinessRuleException>(() => SubmitAsync(exam, null, offer.ExamCourseId));
    }

    [Fact]
    public async Task FRFIN04_A_course_taken_off_the_form_cancels_its_fee_and_a_paid_fee_becomes_a_credit()
    {
        await ConfirmAsync();
        _campus.AddResult(Nusrat, _campus.Mathematics, "F", 0);
        var exam = _campus.AddExam(_campus.Algorithms, _campus.AlgorithmsLab, _campus.Mathematics);
        var paper = exam.Courses.Single(c => c.CurriculumCourseId == _campus.Mathematics.Id).Id;
        await SubmitAsync(exam, null, paper);
        var fee = Form.Courses.Single(c => c.EntryType == ExamEntryType.Retake).CourseFeeDue!;
        await _campus.PayAsync(Nusrat, RetakeFee, fee);

        await SubmitAsync(exam);

        Assert.Equal(DueStatus.Cancelled, fee.Status);
        Assert.Equal(TheoryFee + SessionalFee - RetakeFee, _campus.Balance(Nusrat));
        Assert.Equal(2, CoursesOf(Form).Count());
        await SubmitAsync(exam, null, paper); // and on it again
        Assert.Equal(3, CoursesOf(Form).Count());
        Assert.Equal(DueStatus.Open, Form.Courses.Single(c => c.EntryType == ExamEntryType.Retake && c.RemovedAt is null).CourseFeeDue!.Status);
    }

    [Fact]
    public async Task FRSTU04_A_suspension_before_the_examination_takes_the_form_and_the_return_gives_it_back()
    {
        await ConfirmAsync();
        var exam = _campus.AddExam(_campus.Algorithms, _campus.AlgorithmsLab);
        await SubmitAsync(exam);
        var form = Form;

        await ChangeStatusAsync(StudentStatus.Suspended);
        Assert.Equal((DueStatus.Cancelled, 0m), (form.ExamFeeDue!.Status, _campus.Balance(Nusrat)));
        Assert.NotNull(form.CancelledAt);

        await ChangeStatusAsync(StudentStatus.Active);
        Assert.Null(form.CancelledAt);
        Assert.Equal((DueStatus.Open, TheoryFee + SessionalFee), (form.ExamFeeDue!.Status, _campus.Balance(Nusrat)));
    }

    [Fact]
    public async Task BR42_A_form_of_an_examination_that_has_begun_stays()
    {
        await ConfirmAsync();
        await SubmitAsync(_campus.AddExam(_campus.Algorithms, _campus.AlgorithmsLab));
        _campus.Clock.Now = At(2027, 5, 20);

        await ChangeStatusAsync(StudentStatus.Suspended);

        Assert.Null(Form.CancelledAt);
    }

    [Fact]
    public async Task BR42_An_offering_that_students_are_examined_in_cannot_be_cancelled()
    {
        await ConfirmAsync();
        await SubmitAsync(_campus.AddExam(_campus.Algorithms, _campus.AlgorithmsLab));
        var offering = _campus.Offerings.Single(o => o.CurriculumCourseId == _campus.Algorithms.Id);
        _campus.Clock.Now = At(2027, 5, 20);
        await Assert.ThrowsAsync<BusinessRuleException>(() => _campus.Registration.EndOfferingAsync(offering, "Too late", Token));
        Assert.Equal(2, CoursesOf(Form).Count());

        _campus.Clock.Now = At(2027, 5, 19);
        await _campus.Registration.EndOfferingAsync(offering, "The teacher left", Token);
        Assert.Equal([_campus.AlgorithmsLab.Id], CoursesOf(Form));
    }

    [Fact]
    public async Task FREXM04_A_new_examined_course_joins_the_forms_of_the_batch_before_the_examination_only()
    {
        await ConfirmAsync();
        _campus.AddResult(Nusrat, _campus.Mathematics, "F", 0);
        var exam = _campus.AddExam(_campus.Algorithms, _campus.AlgorithmsLab);
        await SubmitAsync(exam);
        var added = _campus.AddOffering(_campus.AddCourse("CSE-2103", CourseType.Theory, 3));
        await _campus.Registration.AddOfferingsAsync(_campus.Term.Id, [added], Token);
        Assert.Equal(2, CoursesOf(Form).Count()); // no committee examines it yet
        _campus.Examine(exam, added.CurriculumCourse);

        _campus.Clock.Now = At(2027, 5, 20);
        await _campus.Entry.FollowExaminedAsync(exam, _campus.Batch.Id, Token);
        Assert.Equal(2, CoursesOf(Form).Count());
        _campus.Clock.Now = At(2027, 5, 19);
        await _campus.Entry.FollowExaminedAsync(exam, _campus.Batch.Id, Token);

        var line = Form.Courses.Single(c => c.ExamCourse.CurriculumCourseId == added.CurriculumCourseId);
        Assert.Equal((ExamEntryType.Regular, added.Id, _campus.SectionA.Id), (line.EntryType, line.OfferingId, line.MarkingSectionId));
    }

    [Fact]
    public async Task FREXM04_Only_a_confirmed_registration_changes_a_form()
    {
        var registration = await ConfirmAsync();
        await SubmitAsync(_campus.AddExam(_campus.Algorithms, _campus.AlgorithmsLab));
        registration.Status = RegistrationStatus.Submitted;
        registration.Courses.First().RemovedAt = _campus.Clock.Now;

        await _campus.Entry.FollowCoursesAsync([registration], Token);

        Assert.Equal(2, CoursesOf(Form).Count());
    }

    [Fact]
    public async Task SR04_Only_a_student_has_a_form_and_only_the_own_one()
    {
        await ConfirmAsync();
        var exam = _campus.AddExam(_campus.Algorithms, _campus.AlgorithmsLab);
        await SubmitAsync(exam);
        _user.UserId = RafidUser;
        Assert.Null(Assert.Single(await _mine.GetAsync(Token)).SubmittedAt);
        _user.UserId = 9;
        Assert.Empty(await _mine.GetAsync(Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => SubmitAsync(exam));
    }

    private async Task ChangeStatusAsync(StudentStatus status)
    {
        _campus.Student(Nusrat).Status = status;
        await _campus.Registration.FollowStatusAsync(_campus.Student(Nusrat), "By the committee", Token);
        _campus.Save();
    }
}
