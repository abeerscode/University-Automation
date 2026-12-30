using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Common;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;
using UA.Entities.Finance;
using UA.Entities.Finance.Enums;
using UA.Entities.Students;
using UA.Entities.Students.Enums;
using UA.Facade.DTO.Administration;
using UA.Facade.Implementation.Academics;
using UA.Facade.Implementation.Examinations;
using UA.Facade.Implementation.Finance;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Integration;
using UA.Framework.Constants;
using UA.Framework.Exceptions;

namespace UA.Facade.Tests.Fakes;

/// <summary>
/// A small university in memory, for the services that work through the books of the ledger, the registrations and the exam entry forms. The books are the
/// real ones. <see cref="Save"/> does what EF Core does when it saves: it gives the new rows their numbers and fills the foreign keys.
/// CSE has the batch of 2026 with section A, now in Year 2, Semester 1; the calendar of January to June 2027 is published.
/// </summary>
internal sealed class Campus
{
    public const int Cse = 1;
    public const int Bba = 2;
    public const string Nusrat = "26101001";
    public const string Rafid = "26101002";
    public const int NusratUser = 501;
    public const int RafidUser = 502;
    public const decimal SemesterFee = 6000;
    public const decimal LateFine = 500;
    public const decimal TheoryFee = 300;
    public const decimal SessionalFee = 400;
    public const decimal RetakeFee = 800;

    private int _nextId = 1000;

    public Campus()
    {
        Program = new Program { Id = 1, DepartmentId = Cse, Department = new Department { Id = Cse, Code = "CSE", Name = "Computer Science" }, Code = "BSc CSE", Name = "BSc in CSE" };
        Batch = new Batch { Id = 1, ProgramId = 1, Program = Program, AdmissionYear = 2026 };
        SectionA = AddSection("A");
        SectionB = AddSection("B");
        Term = AddTerm(1, 2027, 1,
            (CalendarEventType.Registration, new(2027, 1, 1), new(2027, 1, 5)), (CalendarEventType.LateRegistration, new(2027, 1, 6), new(2027, 1, 10)),
            (CalendarEventType.LastRegistrationDay, new(2027, 1, 15), new(2027, 1, 15)), (CalendarEventType.SemesterFeeDue, new(2027, 1, 15), new(2027, 1, 15)),
            (CalendarEventType.ExamEntryForm, new(2027, 4, 20), new(2027, 4, 29)), (CalendarEventType.LateExamEntryForm, new(2027, 5, 2), new(2027, 5, 6)),
            (CalendarEventType.ExaminationFeeDue, new(2027, 5, 6), new(2027, 5, 6)), (CalendarEventType.ExaminationPeriod, new(2027, 5, 20), new(2027, 6, 10)));
        PastTerm = AddTerm(2, 2026, 2);

        AddFee(FeeTypeCodes.Semester, "Semester fee", null, SemesterFee);
        AddFee(FeeTypeCodes.LateFine, "Late fine", 5, LateFine);
        AddFee(FeeTypeCodes.Retake, "Retake fee", null, RetakeFee);
        AddFee(FeeTypeCodes.Improvement, "Improvement fee", null, 1000);
        AddFee(FeeTypeCodes.Examination, "Examination fee", null, TheoryFee, CourseType.Theory);
        FeeRates.Add(new FeeRate { Id = Next(), FeeTypeId = FeeTypes[^1].Id, FeeType = FeeTypes[^1], DepartmentId = Cse, FromAdmissionYear = 2020, EffectiveFrom = new(2020, 1, 1), Amount = SessionalFee, CourseType = CourseType.Sessional });
        AddFee(FeeTypeCodes.OpeningBalance, "Opening balance", null, null);

        Algorithms = AddCourse("CSE-2101", CourseType.Theory, 3);
        AlgorithmsLab = AddCourse("CSE-2102", CourseType.Sessional, 1.5m);
        Mathematics = AddCourse("MATH-1201", CourseType.Theory, 3);
        AddOffering(Algorithms);
        AddOffering(AlgorithmsLab);

        AddStudent(Nusrat, NusratUser, "Nusrat Jahan");
        AddStudent(Rafid, RafidUser, "Rafid Hasan");

        Parameters.GetIntAsync(ParameterCodes.RetakeAttempts, Arg.Any<int?>(), Arg.Any<DateOnly?>(), Arg.Any<CancellationToken>()).Returns(2);
        Parameters.GetTextAsync(ParameterCodes.ImprovementGradeLimit, Arg.Any<int?>(), Arg.Any<DateOnly?>(), Arg.Any<CancellationToken>()).Returns("C+");
        Parameters.GetDecimalAsync(ParameterCodes.ImprovementCreditLimit, Arg.Any<int?>(), Arg.Any<DateOnly?>(), Arg.Any<CancellationToken>()).Returns(20);
        Parameters.GetDecimalAsync(ParameterCodes.SpecialExamCreditLimit, Arg.Any<int?>(), Arg.Any<DateOnly?>(), Arg.Any<CancellationToken>()).Returns(15);
        UnitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(_ =>
        {
            Save();
            return 1;
        });
        UnitOfWork.ExecuteInTransactionAsync(Arg.Any<Func<Task>>(), Arg.Any<CancellationToken>()).Returns(async call =>
        {
            await call.Arg<Func<Task>>()();
            Save();
        });

        Ledger = new LedgerBook(Accounts.AsRepository(), Students.AsRepository(), FeeTypes.AsRepository(), FeeRates.AsRepository(), Entries.AsRepository(), Receipts.AsRepository(), Notifications, Clock);
        Entry = new ExamEntryBook(Exams.AsRepository(), CalendarEvents.AsRepository(), Forms.AsRepository(), EntryLines.AsRepository(), ExamCourses.AsRepository(), Results.AsRepository(),
            Registrations.AsRepository(), new List<CourseEquivalence>().AsRepository(), Offerings.AsRepository(), Parameters, Ledger, Clock);
        Registration = new RegistrationBook(Registrations.AsRepository(), Terms.AsRepository(), Offerings.AsRepository(), Sections.AsRepository(), Waivers.AsRepository(), Ledger, Entry, Notifications, Clock);
        View = new LedgerView(Accounts.AsRepository(), Receipts.AsRepository(), Waivers.AsRepository(), Refunds.AsRepository(), Registrations.AsRepository(), Writer, Clock);
    }

    /// <summary>What a test adds to <see cref="Save"/> for rows that only it has.</summary>
    public Action? Saving { get; set; }

    public FixedClock Clock { get; } = new() { Now = At(2027, 1, 3) };

    public IUnitOfWork UnitOfWork { get; } = Substitute.For<IUnitOfWork>();

    public INotificationQueue Notifications { get; } = Substitute.For<INotificationQueue>();

    public IConfigurationParameterService Parameters { get; } = Substitute.For<IConfigurationParameterService>();

    public IApprovalReferenceService Approvals { get; } = Substitute.For<IApprovalReferenceService>();

    public IAccessService Access { get; } = Substitute.For<IAccessService>();

    public IDocumentWriter Writer { get; } = Substitute.For<IDocumentWriter>();

    public Program Program { get; }

    public Batch Batch { get; }

    public Section SectionA { get; }

    public Section SectionB { get; }

    /// <summary>January to June 2027.</summary>
    public AcademicTerm Term { get; }

    /// <summary>July to December 2026, with the results of the first year.</summary>
    public AcademicTerm PastTerm { get; }

    /// <summary>Offered now, theory.</summary>
    public CurriculumCourse Algorithms { get; }

    /// <summary>Offered now, sessional.</summary>
    public CurriculumCourse AlgorithmsLab { get; }

    /// <summary>A course of the first year; not offered to the batch now.</summary>
    public CurriculumCourse Mathematics { get; }

    public List<LedgerAccount> Accounts { get; } = [];

    public List<Student> Students { get; } = [];

    public List<FeeType> FeeTypes { get; } = [];

    public List<FeeRate> FeeRates { get; } = [];

    public List<LedgerEntry> Entries { get; } = [];

    public List<Receipt> Receipts { get; } = [];

    public List<Waiver> Waivers { get; } = [];

    public List<Refund> Refunds { get; } = [];

    public List<Payment> Payments { get; } = [];

    public List<Section> Sections { get; } = [];

    public List<AcademicTerm> Terms { get; } = [];

    public List<CalendarEvent> CalendarEvents { get; } = [];

    public List<Offering> Offerings { get; } = [];

    public List<Registration> Registrations { get; } = [];

    public List<ExamEvent> Exams { get; } = [];

    public List<ExamCourse> ExamCourses { get; } = [];

    public List<ExamEntryForm> Forms { get; } = [];

    public List<ExamEntryCourse> EntryLines { get; } = [];

    public List<CourseResult> Results { get; } = [];

    public LedgerBook Ledger { get; }

    public ExamEntryBook Entry { get; }

    public RegistrationBook Registration { get; }

    public LedgerView View { get; }

    public static DateTimeOffset At(int year, int month, int day) => new(year, month, day, 9, 0, 0, TimeSpan.FromHours(6));

    public Student Student(string id) => Students.Single(s => s.StudentId == id);

    public LedgerAccount Account(string id) => Accounts.Single(a => a.StudentId == id);

    public string Version(string id) => Convert.ToBase64String(Account(id).RowVersion);

    /// <summary>Positive: the student owes money.</summary>
    public decimal Balance(string id) => Account(id).Entries.Sum(e => e.Amount);

    public Registration RegistrationOf(string id) => Registrations.Single(r => r.StudentId == id && r.Status != RegistrationStatus.Cancelled);

    /// <summary>Only a person with the permission for the whole university gets through; everybody else is refused as in <c>AccessService</c>.</summary>
    public void Allow(params string[] permissions)
    {
        Access.RequireForAsync(Arg.Is<string>(p => permissions.Contains(p)), Arg.Any<int?>(), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        Access.RequireForAsync(Arg.Is<string>(p => !permissions.Contains(p)), Arg.Any<int?>(), Arg.Any<CancellationToken>()).ThrowsAsync(new AccessDeniedException("Your role does not allow this."));
        Access.FindScopeAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(call => new AccessScopeDto(permissions.Contains(call.ArgAt<string>(0)), [], []));
    }

    /// <summary>Opens the registration of a student as the job of the Registrar does.</summary>
    public async Task<Registration> OpenRegistrationAsync(string id)
    {
        var made = await Registration.EnsureAsync(id, (await Registration.FindTermAsync(default))!, default);
        Save();
        return made!;
    }

    /// <summary>Records money at the bank booth for these dues.</summary>
    public async Task<Payment> PayAsync(string id, decimal amount, params Due[] dues)
    {
        var payment = new Payment { Channel = PaymentChannel.BankBooth, BankSlipNumber = $"SLIP-{Next()}", Amount = amount, PaidOn = Clock.Today };
        var account = await Ledger.OpenAsync(id, default);
        await Ledger.ReceiveAsync(account, payment, dues, default);
        Save();
        await Registration.FollowLedgerAsync(account, default);
        Save();
        return payment;
    }

    /// <summary>A due of a fee that is asked for by the student.</summary>
    public async Task<Due> ChargeAsync(string id, string feeType = FeeTypeCodes.Retake, DateOnly? dueDate = null)
    {
        var due = await Ledger.ChargeAsync(await Ledger.OpenAsync(id, default), new Charge(feeType, null, Clock.Today, $"{feeType} for the test", dueDate ?? Clock.Today.AddDays(10)), null, default);
        Save();
        return due!;
    }

    /// <summary>The semester final of the running semester with its courses.</summary>
    public ExamEvent AddExam(params CurriculumCourse[] courses)
    {
        var exam = new ExamEvent { Id = Next(), AcademicTermId = Term.Id, AcademicTerm = Term, EventType = ExamEventType.SemesterFinal, Name = "Semester final" };
        Exams.Add(exam);
        foreach (var course in courses)
            Examine(exam, course);
        return exam;
    }

    public ExamCourse Examine(ExamEvent exam, CurriculumCourse course)
    {
        var examined = new ExamCourse { Id = Next(), ExamEventId = exam.Id, ExamEvent = exam, CurriculumCourseId = course.Id, CurriculumCourse = course };
        exam.Courses.Add(examined);
        ExamCourses.Add(examined);
        return examined;
    }

    public CourseResult AddResult(string id, CurriculumCourse course, string letter, decimal point, ExamEntryType type = ExamEntryType.Regular, byte attemptNo = 1)
    {
        var result = new CourseResult
        {
            Id = Next(), StudentId = id, CurriculumCourseId = course.Id, CurriculumCourse = course, AcademicTermId = PastTerm.Id, AttemptNo = attemptNo, EntryType = type, VersionNo = 1,
            Status = CourseResultStatus.Graded, LetterGrade = letter, GradePoint = point, Credits = course.Credits
        };
        Results.Add(result);
        return result;
    }

    public CurriculumCourse AddCourse(string code, CourseType type, decimal credits)
    {
        var id = Next();
        return new CurriculumCourse { Id = id, CourseId = id, Course = new Course { Id = id, DepartmentId = Cse, Code = code }, Title = code, CourseType = type, Credits = credits };
    }

    public Offering AddOffering(CurriculumCourse course, Section? section = null)
    {
        section ??= SectionA;
        var offering = new Offering { Id = Next(), AcademicTermId = Term.Id, AcademicTerm = Term, SectionId = section.Id, Section = section, CurriculumCourseId = course.Id, CurriculumCourse = course };
        Offerings.Add(offering);
        return offering;
    }

    /// <summary>What EF Core does when it saves.</summary>
    public void Save()
    {
        foreach (var registration in Registrations)
        {
            registration.SemesterFeeDueId = Key(registration.SemesterFeeDue) ?? registration.SemesterFeeDueId;
            registration.LateFineDueId = Key(registration.LateFineDue) ?? registration.LateFineDueId;
            foreach (var line in registration.Courses)
                (line.Id, line.RegistrationId) = (Key(line)!.Value, registration.Id);
        }

        foreach (var form in Forms)
        {
            form.ExamFeeDueId = Key(form.ExamFeeDue) ?? form.ExamFeeDueId;
            form.LateFineDueId = Key(form.LateFineDue) ?? form.LateFineDueId;
            form.ExamEvent ??= Exams.Single(e => e.Id == form.ExamEventId);
            foreach (var line in form.Courses)
            {
                (line.Id, line.ExamEntryFormId, line.CourseFeeDueId) = (Key(line)!.Value, form.Id, Key(line.CourseFeeDue) ?? line.CourseFeeDueId);
                line.EarlierResult ??= Results.Find(r => r.Id == line.EarlierResultId);
                Track(EntryLines, line);
            }
        }

        foreach (var account in Accounts)
        {
            foreach (var due in account.Dues)
            {
                (due.Id, due.LedgerAccountId, due.FeeTypeId) = (Key(due)!.Value, account.Id, due.FeeType.Id);
                due.AcademicTerm ??= Terms.Find(t => t.Id == due.AcademicTermId);
                foreach (var waiver in due.Waivers)
                {
                    (waiver.Id, waiver.DueId, waiver.LedgerAccountId) = (Key(waiver)!.Value, due.Id, account.Id);
                    Track(Waivers, waiver);
                }
            }

            foreach (var payment in account.Payments)
            {
                (payment.Id, payment.LedgerAccountId, payment.GatewayPaymentId) = (Key(payment)!.Value, account.Id, payment.GatewayPayment?.Id);
                Track(Payments, payment);
                foreach (var part in payment.Allocations)
                    (part.Id, part.PaymentId, part.DueId) = (Key(part)!.Value, payment.Id, part.Due.Id);
                foreach (var refund in payment.Refunds)
                {
                    (refund.Id, refund.PaymentId, refund.ApprovalRecord) = (Key(refund)!.Value, payment.Id, refund.ApprovalRecord ?? new ApprovalRecord { ReferenceNo = "CSE-REF-2027-0001" });
                    Track(Refunds, refund);
                }
            }
        }

        foreach (var waiver in Waivers)
        {
            waiver.AcademicTerm ??= Terms.Single(t => t.Id == waiver.AcademicTermId);
            waiver.ApprovalRecord ??= new ApprovalRecord { ReferenceNo = "CSE-FRE-2027-0001" };
        }

        foreach (var entry in Entries)
        {
            (entry.LedgerAccountId, entry.DueId, entry.PaymentId, entry.WaiverId, entry.RefundId, entry.ReversesId) =
                (entry.LedgerAccount.Id, entry.Due?.Id, entry.Payment?.Id, entry.Waiver?.Id, entry.Refund?.Id, entry.Reverses?.Id);
            if (!entry.LedgerAccount.Entries.Contains(entry))
                entry.LedgerAccount.Entries.Add(entry);
        }

        foreach (var receipt in Receipts)
            receipt.PaymentId = receipt.Payment.Id;
        Saving?.Invoke();
    }

    public static void Track<T>(List<T> rows, T row)
    {
        if (!rows.Contains(row))
            rows.Add(row);
    }

    public int? Key(EntityBase? row) => row is null ? null : row.Id != 0 ? row.Id : row.Id = Next();

    public int Next() => ++_nextId;

    private Section AddSection(string name)
    {
        var section = new Section { Id = Sections.Count + 1, BatchId = Batch.Id, Batch = Batch, Name = name, Capacity = 50, RollFrom = (short)(Sections.Count * 50 + 1), RollTo = (short)(Sections.Count * 50 + 50) };
        Batch.Sections.Add(section);
        Sections.Add(section);
        return section;
    }

    public void AddDate(CalendarEventType type, DateOnly from, DateOnly to)
    {
        var date = new CalendarEvent { Id = Next(), AcademicTermId = Term.Id, AcademicTerm = Term, EventType = type, StartDate = from, EndDate = to };
        Term.Events.Add(date);
        CalendarEvents.Add(date);
    }

    private AcademicTerm AddTerm(int id, short year, byte semesterNo, params (CalendarEventType Type, DateOnly From, DateOnly To)[] dates)
    {
        var term = new AcademicTerm { Id = id, CalendarYear = year, SemesterNo = semesterNo, PublishedAt = At(year - 1, 12, 1) };
        foreach (var (type, from, to) in dates)
        {
            var date = new CalendarEvent { Id = Next(), AcademicTermId = id, AcademicTerm = term, EventType = type, StartDate = from, EndDate = to };
            term.Events.Add(date);
            CalendarEvents.Add(date);
        }

        Terms.Add(term);
        return term;
    }

    public void AddFee(string code, string name, short? dueDays, decimal? amount, CourseType? courseType = null)
    {
        var type = new FeeType { Id = FeeTypes.Count + 1, Code = code, Name = name, DueDays = dueDays, RowVersion = [1], ChargeUnit = code == FeeTypeCodes.Semester ? FeeChargeUnit.PerSemester : FeeChargeUnit.PerRequest };
        FeeTypes.Add(type);
        if (amount is { } value)
            FeeRates.Add(new FeeRate
            {
                Id = Next(), FeeTypeId = type.Id, FeeType = type, DepartmentId = Cse, FromAdmissionYear = 2020, EffectiveFrom = new(2020, 1, 1), Amount = value, CourseType = courseType, IsProvisional = true, VersionNo = 1
            });
    }

    private void AddStudent(string id, int userId, string name)
    {
        var student = new Student
        {
            StudentId = id, NameEnglish = name, Gender = Gender.Female, EarlierReadmissions = 0, SectionId = SectionA.Id, Section = SectionA, UserAccountId = userId,
            UserAccount = new UserAccount { Id = userId, DisplayName = name }
        };
        Students.Add(student);
        Accounts.Add(new LedgerAccount { Id = Next(), StudentId = id, Student = student, RowVersion = [7] });
    }
}
