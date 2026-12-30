using System.Globalization;
using System.Text;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using UA.Facade;
using UA.Facade.DTO.Academics;
using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Examinations;
using UA.Facade.DTO.Faculty;
using UA.Facade.DTO.Students;
using UA.Facade.Interface.Academics;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Examinations;
using UA.Facade.Interface.Faculty;
using UA.Facade.Interface.Integration;
using UA.Facade.Interface.Students;
using UA.Framework.Common;
using UA.Framework.Constants;
using UA.Framework.Options;
using UA.Framework.Security;
using UA.Framework.Time;
using UA.Integration;
using UA.Tests.Shared;
using UA.Web.UI.Tests.Common;

namespace UA.Web.UI.Tests.DemoData;

/// <summary>
/// Fills a development database with a small demo university, so that the pages have something to show. Everything goes through
/// the services of the Facade, as the person whose work it is: the rules, the written orders and the audit log hold as on the
/// pages. It adds only what is missing, so it can run again after a new feature got its demo data. It removes nothing, and changes only a password.
/// </summary>
/// <remarks>A new feature adds a step to <see cref="FillAsync"/>, after the steps it needs.</remarks>
internal sealed partial class DemoDataFiller : IAsyncDisposable
{
    private readonly ServiceProvider _services;
    private readonly Type _contextType;
    private readonly Outbox _outbox = new();
    private readonly string _password;
    private readonly CancellationToken _cancellation;
    private readonly DateOnly _today;
    private Dictionary<string, int> _departments = [];

    /// <param name="connectionString">A database on this computer with all migrations applied.</param>
    /// <param name="password">Of every demo account, also of those added later. It is never written in a file of the project.</param>
    /// <param name="cancellationToken">Ends the work after the present step.</param>
    public DemoDataFiller(string connectionString, string password, CancellationToken cancellationToken)
    {
        RequireLocal(connectionString);
        _password = password;
        _cancellation = cancellationToken;

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build()); // no settings: the defaults of development hold
        services.AddUniversityAutomationBusiness(connectionString);
        services.AddUniversityAutomationIntegration(useFakeAdapters: true); // its background jobs start only in a host
        services.Replace(ServiceDescriptor.Singleton<IEmailSender>(_outbox));
        services.Replace(ServiceDescriptor.Singleton<ISmsSender>(_outbox));
        services.Replace(ServiceDescriptor.Singleton<IClock>(_clock));
        services.Configure<SiteOptions>(site => site.BaseUrl = UasSite.Address);
        services.AddScoped<Actor>();
        services.AddScoped<ICurrentUser>(provider => provider.GetRequiredService<Actor>());
        _contextType = UasSite.ContextTypeOf(services);
        _services = services.BuildServiceProvider();
        _today = _services.GetRequiredService<IClock>().Today;
    }

    /// <summary>The key of this computer that encrypts the identity numbers.</summary>
    public string PersonalDataKey => _services.GetRequiredService<IOptions<PersonalDataOptions>>().Value.Key!;

    /// <summary>Where this computer keeps the uploaded files, with their key.</summary>
    public FileStoreOptions Files => _services.GetRequiredService<IOptions<FileStoreOptions>>().Value;

    public ValueTask DisposeAsync() => _services.DisposeAsync();

    /// <summary>The live system never gets invented people: only a database on this computer is accepted.</summary>
    internal static void RequireLocal(string connectionString) => TestSqlServer.RequireLocal(connectionString);

    public async Task FillAsync()
    {
        await RequireMigratedAsync();
        _departments = (await GetAsync<IReferenceDataService, IReadOnlyList<DepartmentDto>>(null, s => s.GetDepartmentsAsync(_cancellation)))
            .ToDictionary(d => d.Code, d => d.Id);

        await AddFirstOfficersAsync();
        await AddAccountsAsync();
        await SetPasswordsAsync(DemoPeople.All.Select(p => (p.UserName, p.Email)));
        await AddActingRegistrarAsync();
        await AddProfilesAsync();
        await AddRoomsAsync();
        foreach (var department in _departments.Keys.Where(DemoCurricula.All.ContainsKey))
            await AddCurriculumAsync(department);
        await AddSecondCseCurriculumAsync();
        await AddCalendarsAsync();
        await AddBatchesAsync();
        await AddStudentsAsync();
        await AddOfferingsAsync();
        await AddTeachersAsync();
        await AddMentorsAsync();
        await AddMarkSchemesAsync();
        await AddRoutinesAsync();
        await AddFeesAsync();
        await AddPaymentsAsync();
        await AddRegistrationsAsync();
        await AddAttendanceAsync();
        await AddInCourseMarksAsync();
        await AddExaminationsAsync();
        await AddEntryFormsAsync();
        await AddExamRoutinesAsync();
        await AddSettlementAsync();
        await AddOpeningBalancesAsync();
        await AddNoticesAsync();
        await SendMessagesAsync();
    }

    // ---- Accounts and roles (FR-SEC-04, FR-SEC-05, BR-41) ----

    /// <summary>
    /// The System Administrator of the installation gives only the first two roles, as in a real one: the first Registrar, and a
    /// second System Administrator. That one does the rest.
    /// </summary>
    private async Task AddFirstOfficersAsync()
    {
        var first = await FirstAdministratorAsync();
        await AddAccountAsync(first, Person(DemoPeople.Registrar));
        await GiveRolesByOrderAsync(first, recorder: first, "SYN", "Appointment of the Registrar",
            [(DemoPeople.Registrar, Roles.Registrar, null)]);
        await AddAccountAsync(first, Person(DemoPeople.Administrator));
        await GiveRolesByOrderAsync(first, await AsAsync(DemoPeople.Registrar), "REG", "Appointment of a second System Administrator",
            [(DemoPeople.Administrator, Roles.SystemAdministrator, null)]);
    }

    private async Task AddAccountsAsync()
    {
        var administrator = await AsAsync(DemoPeople.Administrator);
        foreach (var person in DemoPeople.All)
            await AddAccountAsync(administrator, person);

        var registrar = await AsAsync(DemoPeople.Registrar);
        await GiveRolesByOrderAsync(administrator, registrar, "SYN", "Appointment of the Controller of Examinations and the Accounts Officer",
            [.. RolesOf(Roles.ControllerOfExaminations), .. RolesOf(Roles.Accountant)]);
        await GiveRolesByOrderAsync(administrator, registrar, "REG", "Appointment of the Department Chairmen", [.. RolesOf(Roles.DepartmentChairman)]);

        string[] ordered = [Roles.Registrar, Roles.SystemAdministrator, Roles.ControllerOfExaminations, Roles.Accountant, Roles.DepartmentChairman];
        foreach (var role in DemoPeople.All.SelectMany(p => p.Roles).Distinct().Except(ordered))
            foreach (var (userName, _, department) in RolesOf(role))
                await GiveRoleAsync(administrator, userName, role, department, null);
    }

    private static IEnumerable<(string UserName, string Role, string? Department)> RolesOf(string role) =>
        DemoPeople.All.Where(p => p.Roles.Contains(role)).Select(p =>
            (p.UserName, role, role is Roles.DepartmentChairman or Roles.DepartmentCoordinator ? p.Department : null));

    private async Task AddAccountAsync(Actor administrator, DemoPerson person)
    {
        if (await FindAccountAsync(person.UserName) is null)
            await GetAsync<IUserAccountService, int>(administrator, s => s.CreateAsync(
                new CreateUserRequest(person.UserName, person.Name, person.Email, null, null, null), _cancellation));
    }

    /// <summary>One written order for all who do not hold their role yet.</summary>
    private async Task GiveRolesByOrderAsync(
        Actor administrator, Actor recorder, string body, string subject, IReadOnlyList<(string UserName, string Role, string? Department)> lines)
    {
        var missing = new List<(string UserName, string Role, string? Department)>();
        foreach (var line in lines)
            if (!await HoldsAsync(line.UserName, line.Role))
                missing.Add(line);
        if (missing.Count == 0)
            return;

        var referenceNo = await RecordDecisionAsync(recorder, body, ApprovalTypeCodes.RoleAssignment, subject, lines: missing);
        foreach (var (userName, role, department) in missing)
            await GiveRoleAsync(administrator, userName, role, department, referenceNo);
    }

    private async Task GiveRoleAsync(Actor administrator, string userName, string role, string? department, string? referenceNo)
    {
        if (await HoldsAsync(userName, role))
            return;
        var account = await RequireAccountAsync(userName);
        await RunAsync<IUserAccountService>(administrator, s => s.AddRoleAsync(
            account.Id, new NewRole(role, department is null ? null : _departments[department], _today, null, referenceNo), _cancellation));
    }

    /// <summary>
    /// Every person sets the password through the link that the system sends. An account with another password gets this one
    /// again, so that a change of the password reaches the people who are there already.
    /// </summary>
    private async Task SetPasswordsAsync(IEnumerable<(string UserName, string Email)> people)
    {
        var waiting = new List<(string UserName, string Email)>();
        foreach (var person in people)
            if (!await HasDemoPasswordAsync(person.UserName))
                waiting.Add(person);

        // All links first, because each can take a second to be due.
        foreach (var (userName, _) in waiting)
            await RunAsync<IPasswordResetService>(null, s => s.RequestAsync(userName, _cancellation));
        foreach (var (_, email) in waiting)
        {
            var link = await ReceiveLinkAsync(email);
            var token = link[(link.IndexOf('=', StringComparison.Ordinal) + 1)..];
            await RunAsync<IPasswordResetService>(null, s => s.ResetAsync(new ResetPasswordRequest(token, _password), _cancellation));
        }
    }

    /// <summary>The database keeps the time of a message in whole seconds, so it can be due up to a second later.</summary>
    private async Task<string> ReceiveLinkAsync(string email)
    {
        for (var attempt = 1; ; attempt++)
        {
            await SendMessagesAsync();
            try
            {
                return _outbox.LastLinkTo(email);
            }
            catch (InvalidOperationException) when (attempt < 10)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(200), _cancellation);
            }
            catch (InvalidOperationException)
            {
                throw new InvalidOperationException($"No link reached {email}. If the site is running, it took the message: stop it, then fill the demo data again.");
            }
        }
    }

    private async Task<bool> HasDemoPasswordAsync(string userName)
    {
        await using var scope = _services.CreateAsyncScope();
        var context = (DbContext)scope.ServiceProvider.GetRequiredService(_contextType);
        var hash = await context.Database.SqlQuery<string?>($"SELECT PasswordHash AS Value FROM sec.UserAccount WHERE UserName = {userName}")
            .SingleAsync(_cancellation);
        return hash is not null && scope.ServiceProvider.GetRequiredService<IPasswordHasher>().Verify(_password, hash);
    }

    private async Task AddActingRegistrarAsync()
    {
        if (await FindProfileAsync(DemoPeople.Registrar) is not null || await HoldsAsync(DemoPeople.DeputyRegistrar, Roles.Registrar))
            return;
        var last = _today.AddDays(14);
        var referenceNo = await RecordDecisionAsync(await AsAsync(DemoPeople.Registrar), "SYN", ApprovalTypeCodes.ActingAppointment,
            $"The Deputy Registrar acts as Registrar during the leave of the Registrar until {Show(last)}",
            lines: [(DemoPeople.DeputyRegistrar, Roles.Registrar, null)]);
        await RunAsync<IActingAppointmentService>(await AsAsync(DemoPeople.Administrator), s => s.RecordAsync(
            new NewActingAppointment(DemoPeople.DeputyRegistrar, Roles.Registrar, null, _today, last, referenceNo), _cancellation));
    }

    // ---- Faculty and staff (FR-FAC-01 to FR-FAC-04) ----

    private async Task AddProfilesAsync()
    {
        var registrar = await AsAsync(DemoPeople.Registrar);
        var offices = (await GetAsync<IEmployeeService, EmployeeChoicesDto>(registrar, s => s.GetChoicesAsync(_cancellation))).Offices
            .ToDictionary(o => o.Code, o => o.Id);
        for (var index = 0; index < DemoPeople.All.Count; index++)
        {
            var person = DemoPeople.All[index];
            if (await FindProfileAsync(person.UserName) is not null)
                continue;

            // Nobody keeps the own profile (BR-43), so the acting Registrar makes the one of the Registrar.
            var keeper = person.UserName == DemoPeople.Registrar ? await AsAsync(DemoPeople.DeputyRegistrar) : registrar;
            var account = await RequireAccountAsync(person.UserName);
            int? department = person.Department is null ? null : _departments[person.Department];
            var id = await GetAsync<IEmployeeService, int>(keeper, s => s.CreateAsync(new CreateEmployeeRequest(
                account.Id, string.Create(CultureInfo.InvariantCulture, $"EMP-{1001 + index}"), person.Name, person.Bangla,
                person.FacultyType is null ? null : new TeacherPostRequest(department!.Value, person.Designation, person.FacultyType, person.Specialisation),
                person.FacultyType is null ? new StaffPostRequest(person.Designation, department, person.Office is null ? null : offices[person.Office]) : null),
                _cancellation));
            foreach (var part in person.Degrees.Select(degree => degree.Split('|')))
                await RunAsync<IEmployeeService>(keeper, async s => await s.SaveQualificationAsync(new SaveQualificationRequest(
                    id, (await s.GetAsync(id, _cancellation)).RowVersion, null, part[0], part[1], part[2],
                    int.Parse(part[3], CultureInfo.InvariantCulture), true), _cancellation));
            if (person.UserName == DemoPeople.TeacherOnLeave)
                await StartStudyLeaveAsync(keeper, id, person);
        }
    }

    private async Task StartStudyLeaveAsync(Actor registrar, int id, DemoPerson person)
    {
        var referenceNo = await RecordDecisionAsync(registrar, "REG", ApprovalTypeCodes.OtherOrder, $"Study leave of {person.Name}",
            departments: [_departments[person.Department!]]);
        await RunAsync<IEmployeeService>(registrar, async s => await s.ChangeStatusAsync(new ChangeStatusRequest(
            id, (await s.GetAsync(id, _cancellation)).RowVersion, "OnLeave", _today, "Study leave for a master's degree abroad", referenceNo), _cancellation));
    }

    // ---- Rooms, curricula, calendars, batches and offerings (FR-ACA-02 to FR-ACA-10) ----

    private async Task AddRoomsAsync()
    {
        var registrar = await AsAsync(DemoPeople.Registrar);
        var existing = await AllAsync<IRoomService, RoomDto>(registrar, (s, page) => s.SearchAsync(new RoomSearchRequest(null, null, null, page), _cancellation));
        foreach (var room in DemoCampus.Rooms.Where(room => !existing.Any(e => e.Building == room.Building && e.Name == room.Name)))
            await GetAsync<IRoomService, int>(registrar, s => s.SaveAsync(new SaveRoomRequest(
                null, null, room.Building, room.Name, room.Type, room.Capacity, room.Rows, room.Columns, true), _cancellation));
    }

    /// <summary>The first curriculum of a program: written by the Coordinator, approved by the Academic Council.</summary>
    private async Task AddCurriculumAsync(string department)
    {
        var coordinator = await AsAsync(DemoPeople.CoordinatorOf(department));
        if ((await VersionsAsync(coordinator, department)).Count > 0)
            return;

        var programId = await ProgramIdAsync(coordinator);
        var id = await GetAsync<ICurriculumService, int>(coordinator, s => s.CreateAsync(
            new CreateCurriculumRequest(programId, (short)(_today.Year - 3), null), _cancellation));
        await AddCoursesAsync(coordinator, id, DemoCurricula.All[department]);
        await AddOutcomesAsync(coordinator, id, department);
        await ApproveCurriculumAsync(id, department, $"Curriculum of {department} for the intakes from {_today.Year - 3}");
    }

    /// <summary>A revised curriculum for the next intake, with the table of equivalent courses.</summary>
    private async Task AddSecondCseCurriculumAsync()
    {
        const string department = "CSE";
        var coordinator = await AsAsync(DemoPeople.CoordinatorOf(department));
        var versions = await VersionsAsync(coordinator, department);
        if (versions is not [{ Status: "Approved" } first])
            return;

        var programId = await ProgramIdAsync(coordinator);
        var id = await GetAsync<ICurriculumService, int>(coordinator, s => s.CreateAsync(
            new CreateCurriculumRequest(programId, (short)(_today.Year + 1), first.Id), _cancellation));
        foreach (var code in DemoCurricula.LeavingCse)
            await RunAsync<ICurriculumService>(coordinator, async s =>
            {
                var version = await s.GetAsync(id, _cancellation);
                await s.RemoveCourseAsync(new RemoveCurriculumCourseRequest(id, version.RowVersion, CoursesOf(version)[code].Id), _cancellation);
            });
        await AddCoursesAsync(coordinator, id, DemoCurricula.NewInCse);
        await ApproveCurriculumAsync(id, department, $"Revised curriculum of {department} for the intakes from {_today.Year + 1}");

        var tableId = await GetAsync<IEquivalenceService, int>(coordinator, s => s.CreateAsync(new CreateEquivalenceRequest(first.Id, id), _cancellation));
        await RunAsync<IEquivalenceService>(coordinator, async s =>
        {
            var table = await s.GetAsync(tableId, _cancellation);
            var replacement = table.NewCourses.Single(c => c.Name.StartsWith("CSE 4209 ", StringComparison.Ordinal)).Id;
            await s.SaveAsync(new SaveEquivalenceRequest(tableId, table.RowVersion, [.. table.Lines.Select(line => new EquivalenceChoice(
                line.OldLineId, line.OldCode == "CSE 4205" ? replacement : line.NewLineId))]), _cancellation);
        });
        var chairman = await AsAsync(DemoPeople.ChairmanOf(department));
        var referenceNo = await RecordDecisionAsync(chairman, ApprovingBodyCodes.DepartmentChairman, ApprovalTypeCodes.Equivalence,
            "Equivalent courses of the first and the revised curriculum", ownDepartment: department);
        await RunAsync<IEquivalenceService>(chairman, async s => await s.ApproveAsync(new ApproveEquivalenceRequest(
            tableId, (await s.GetAsync(tableId, _cancellation)).RowVersion, referenceNo), _cancellation));
    }

    private async Task AddCoursesAsync(Actor coordinator, int versionId, IReadOnlyList<DemoCourse> courses)
    {
        var schemes = (await GetAsync<ICurriculumService, IReadOnlyList<MarkSchemeOptionDto>>(coordinator, s => s.GetMarkSchemesAsync(versionId, _cancellation)))
            .GroupBy(m => m.CourseType).ToDictionary(m => m.Key, m => m.First().Id);
        foreach (var course in courses)
            await RunAsync<ICurriculumService>(coordinator, async s => await s.SaveCourseAsync(new SaveCurriculumCourseRequest(
                versionId, (await s.GetAsync(versionId, _cancellation)).RowVersion, null, course.Code, course.Title, course.Credits, course.Year,
                course.Semester, course.Semesters, schemes[course.Type]), _cancellation));
        foreach (var course in courses.Where(c => c.Requires.Length > 0))
            await RunAsync<ICurriculumService>(coordinator, async s =>
            {
                var version = await s.GetAsync(versionId, _cancellation);
                var lines = CoursesOf(version);
                await s.SetPrerequisitesAsync(new SetPrerequisitesRequest(
                    versionId, version.RowVersion, lines[course.Code].Id, [.. course.Requires.Select(code => lines[code].Id)]), _cancellation);
            });
    }

    private async Task AddOutcomesAsync(Actor coordinator, int versionId, string department)
    {
        foreach (var (index, text) in DemoCurricula.ObjectivesOf(department).Index())
            await RunAsync<IOutcomeService>(coordinator, async s => await s.SaveObjectiveAsync(new SaveObjectiveRequest(
                versionId, (await s.GetAsync(versionId, _cancellation)).Version.RowVersion, null, index + 1, text), _cancellation));
        foreach (var (index, outcome) in DemoCurricula.ProgramOutcomes.Index())
            await RunAsync<IOutcomeService>(coordinator, async s => await s.SaveProgramOutcomeAsync(new SaveProgramOutcomeRequest(
                versionId, (await s.GetAsync(versionId, _cancellation)).Version.RowVersion, null, index + 1, outcome.Title, outcome.Description), _cancellation));

        var lines = CoursesOf(await GetAsync<ICurriculumService, CurriculumVersionDto>(coordinator, s => s.GetAsync(versionId, _cancellation)));
        foreach (var part in DemoCurricula.CourseOutcomes[department].Select(line => line.Split('|')))
            await RunAsync<IOutcomeService>(coordinator, async s =>
            {
                var course = await s.GetCourseAsync(versionId, lines[part[0]].Id, _cancellation);
                await s.SaveCourseOutcomeAsync(new SaveCourseOutcomeRequest(versionId, course.Version.RowVersion, course.LineId, null, course.NextNumber, part[1],
                    [.. part[2].Split(',').Select(pair => new OutcomeMapping(
                        course.ProgramOutcomes.Single(o => o.Number == pair[0] - '0').Id, pair[2] - '0'))]), _cancellation);
            });
    }

    private async Task ApproveCurriculumAsync(int versionId, string department, string subject)
    {
        var registrar = await AsAsync(DemoPeople.Registrar);
        var referenceNo = await RecordDecisionAsync(registrar, ApprovingBodyCodes.AcademicCouncil, ApprovalTypeCodes.Curriculum, subject,
            departments: [_departments[department]]);
        await RunAsync<ICurriculumService>(registrar, async s => await s.ApproveAsync(new ApproveCurriculumRequest(
            versionId, (await s.GetAsync(versionId, _cancellation)).RowVersion, referenceNo), _cancellation));
    }

    /// <summary>The present semester and the next one.</summary>
    private async Task AddCalendarsAsync()
    {
        var registrar = await AsAsync(DemoPeople.Registrar);
        var existing = await GetAsync<IAcademicCalendarService, IReadOnlyList<CalendarListItemDto>>(registrar, s => s.ListAsync(_cancellation));
        var present = (Year: _today.Year, SemesterNo: _today.Month < 7 ? 1 : 2);
        var next = present.SemesterNo == 1 ? (present.Year, SemesterNo: 2) : (Year: present.Year + 1, SemesterNo: 1);
        foreach (var (year, semesterNo) in new[] { present, next })
        {
            if (existing.Any(c => c.CalendarYear == year && c.SemesterNo == semesterNo))
                continue;
            var id = await GetAsync<IAcademicCalendarService, int>(registrar, s => s.CreateAsync(new CreateCalendarRequest(year, semesterNo), _cancellation));
            foreach (var (title, start, end) in DemoCampus.HolidaysOf(year, semesterNo))
                await RunAsync<IAcademicCalendarService>(registrar, async s => await s.AddHolidayAsync(new AddHolidayRequest(
                    id, (await s.GetAsync(id, _cancellation)).RowVersion, title, start, end), _cancellation));
            await RunAsync<IAcademicCalendarService>(registrar, async s =>
            {
                var calendar = await s.GetAsync(id, _cancellation);
                await s.SaveDatesAsync(new SaveCalendarDatesRequest(id, calendar.RowVersion,
                    [.. DemoCampus.DatesOf(calendar.SemesterStart).Select(d => new CalendarDateInput(d.Type, d.Start, d.End))]), _cancellation);
            });
            await RunAsync<IAcademicCalendarService>(registrar, async s => await s.PublishAsync(new PublishCalendarRequest(
                id, (await s.GetAsync(id, _cancellation)).RowVersion), _cancellation));
        }
    }

    /// <summary>The intakes of this year and the next, the only ones that can be made without an import (FR-SEC-14).</summary>
    private async Task AddBatchesAsync()
    {
        var registrar = await AsAsync(DemoPeople.Registrar);
        foreach (var year in new[] { _today.Year, _today.Year + 1 })
        {
            var stamps = (await GetAsync<IBatchService, IReadOnlyList<BatchPlanDto>>(registrar, s => s.GetPlanAsync(year, _cancellation)))
                .Select(p => p.Stamp).OfType<string>().ToList();
            if (stamps.Count > 0)
                await GetAsync<IBatchService, int>(registrar, s => s.CreateAsync(year, stamps, _cancellation));
        }
    }

    // ---- Students (FR-STU-01 to FR-STU-03, FR-STU-05, FR-STU-06, FR-SEC-14) ----

    /// <summary>
    /// The students of the first batches, brought in with an import file as at the go-live, and then completed by the Registrar.
    /// Some records keep their gaps, so that the list of incomplete records has something to show.
    /// </summary>
    private async Task AddStudentsAsync()
    {
        var registrar = await AsAsync(DemoPeople.Registrar);
        var year = await FirstBatchYearAsync();
        var existing = (await AllAsync<IStudentRecordService, StudentListItemDto>(registrar, (s, page) => s.SearchAsync(
            new StudentSearchRequest(PageNumber: page), _cancellation))).Select(s => s.StudentId).ToHashSet();
        var missing = DemoStudents.All.Where(s => !existing.Contains(s.IdIn(year))).ToList();
        if (missing.Count > 0)
            await ImportStudentsAsync(registrar, missing, year);

        foreach (var student in DemoStudents.All.Where(s => s.IsComplete))
            await CompleteStudentAsync(registrar, student, year);
        await SetPasswordsAsync(DemoStudents.All.Select(s => (s.IdIn(year), EmailOf(s, year))));
        await MoveStudentAsync(DemoStudents.All.Single(s => s.Name == DemoStudents.Moved), year);
        await CancelStudentshipAsync(registrar, DemoStudents.All.Single(s => s.Name == DemoStudents.Cancelled), year);
        await ExpelByMistakeAsync(registrar, DemoStudents.All.Single(s => s.Name == DemoStudents.ExpelledByMistake), year);
        await ChangeOwnContactAsync(DemoStudents.All.Single(s => s.Name == DemoStudents.ChangedOwnContact), year);
        await CorrectAdmissionAsync(registrar, DemoStudents.All.Single(s => s.Name == DemoStudents.AdmissionCorrected), year);
    }

    private async Task ChangeOwnContactAsync(DemoStudent student, int year)
    {
        const string address = "Rokeya Hall, University of Dhaka, Dhaka";
        var self = await AsAsync(student.IdIn(year));
        var own = (await GetAsync<IMyStudentRecordService, MyStudentRecordDto?>(self, s => s.GetAsync(_cancellation)))!;
        if (own.PresentAddress != address)
            await RunAsync<IMyStudentRecordService>(self, s => s.SaveAddressesAsync(new MyAddressesRequest(own.RowVersion, address, own.PermanentAddress), _cancellation));
        if (own.MobileNumber != student.MobileOf(4))
            await RunAsync<IMyStudentRecordService>(self, s => s.ChangeMobileNumberAsync(new MyMobileNumberRequest(student.MobileOf(4), _password), _cancellation));
    }

    private async Task CorrectAdmissionAsync(Actor registrar, DemoStudent student, int year)
    {
        var record = await GetAsync<IStudentRecordService, StudentDto>(registrar, s => s.GetAsync(student.IdIn(year), _cancellation));
        if (record.Personal!.Changes.Count > 0)
            return;
        var referenceNo = await RecordDecisionAsync(registrar, "REG", ApprovalTypeCodes.StudentRecordChange,
            $"Admission date of {student.Name}, {student.IdIn(year)}", departments: [_departments[student.Department]]);
        await RunAsync<IStudentRecordService>(registrar, s => s.CorrectAdmissionAsync(new CorrectAdmissionRequest(
            new RecordChangeRequest(record.StudentId, record.RowVersion, referenceNo, "The admission form carries an earlier day than the old list"),
            record.Personal.AdmissionDate.AddDays(-3), record.Personal.EarlierReadmissions), _cancellation));
    }

    /// <summary>A section change by the Coordinator, with the approval of the Chairman (FR-STU-06).</summary>
    private async Task MoveStudentAsync(DemoStudent student, int year)
    {
        var coordinator = await AsAsync(DemoPeople.CoordinatorOf(student.Department));
        var form = await GetAsync<IStudentSectionService, StudentSectionFormDto>(coordinator, s => s.GetFormAsync(student.IdIn(year), _cancellation));
        if (form.Correctable.Count > 0)
            return;
        var referenceNo = await RecordDecisionAsync(await AsAsync(DemoPeople.Registrar), ApprovingBodyCodes.DepartmentChairman, ApprovalTypeCodes.SectionChange,
            $"Section change of {student.Name}, {student.IdIn(year)}", ownDepartment: student.Department);
        await RunAsync<IStudentSectionService>(coordinator, s => s.ChangeAsync(new ChangeSectionRequest(
            new StudentDecisionRequest(form.StudentId, form.RowVersion, referenceNo, "The laboratory group of section B clashes with the treatment times of the student"),
            form.Others.First(o => !o.IsFull).Id, _today), _cancellation));
    }

    private async Task CancelStudentshipAsync(Actor registrar, DemoStudent student, int year)
    {
        if ((await StatusFormAsync(registrar, student, year)).Status == "Active")
            await ChangeStatusAsync(registrar, student, year, "StudentshipCancelled", "Registration not completed by the last registration day, readmission refused");
    }

    /// <summary>A wrong status that was taken back, so that the history shows both entries (BR-42).</summary>
    private async Task ExpelByMistakeAsync(Actor registrar, DemoStudent student, int year)
    {
        var id = student.IdIn(year);
        if ((await GetAsync<IStudentRecordService, StudentDto>(registrar, s => s.GetAsync(id, _cancellation))).History.Any(h => h.New == "Expelled" && h.IsCorrected))
            return;
        if ((await StatusFormAsync(registrar, student, year)).Status == "Active")
            await ChangeStatusAsync(registrar, student, year, "Expelled", "Decision on an unfair means case");
        var decision = await DecisionAsync(registrar, student, year, "Entered for the wrong student: the decision names another roll");
        await RunAsync<IStudentStatusService>(registrar, s => s.TakeBackAsync(new TakeBackStatusRequest(decision, null, null), _cancellation));
    }

    private async Task ChangeStatusAsync(Actor registrar, DemoStudent student, int year, string status, string reason)
    {
        var decision = await DecisionAsync(registrar, student, year, reason);
        await RunAsync<IStudentStatusService>(registrar, s => s.ChangeAsync(new StudentStatusRequest(decision, status, _today, null, null, null), _cancellation));
    }

    private async Task<StudentDecisionRequest> DecisionAsync(Actor registrar, DemoStudent student, int year, string reason)
    {
        var referenceNo = await RecordDecisionAsync(registrar, "REG", ApprovalTypeCodes.StudentStatusChange, $"Status of {student.Name}, {student.IdIn(year)}",
            departments: [_departments[student.Department]]);
        return new StudentDecisionRequest(student.IdIn(year), (await StatusFormAsync(registrar, student, year)).RowVersion, referenceNo, reason);
    }

    private Task<StudentStatusFormDto> StatusFormAsync(Actor registrar, DemoStudent student, int year) =>
        GetAsync<IStudentStatusService, StudentStatusFormDto>(registrar, s => s.GetFormAsync(student.IdIn(year), _cancellation));

    private static string EmailOf(DemoStudent student, int year) => $"{student.IdIn(year)}@example.com";

    private async Task ImportStudentsAsync(Actor registrar, List<DemoStudent> students, int year)
    {
        var classStart = new DateOnly(year, 1, 8);
        var admitted = classStart < _today ? classStart : _today;
        var suspendedUntil = _today.AddMonths(6);
        var administrator = await AsAsync(DemoPeople.Administrator);
        var headings = (await GetAsync<IImportService, IReadOnlyList<ImportKindDto>>(administrator, s => s.GetKindsAsync(_cancellation)))
            .Single(k => k.Type == "Student").Columns.Select(c => c.Heading).ToList();
        var file = new StringBuilder().AppendLine(LineOf(headings));
        foreach (var student in students)
        {
            var values = new Dictionary<string, string>
            {
                ["Student ID"] = student.IdIn(year),
                ["Batch"] = year.ToString(CultureInfo.InvariantCulture),
                ["Section"] = student.Section,
                ["Name in English"] = student.Name,
                ["Father's name"] = student.Father,
                ["Mother's name"] = student.Name == DemoStudents.Corrected ? DemoStudents.MisspelledMother : student.Mother,
                ["Date of birth"] = ForFile(student.BornFor(year)),
                ["Gender"] = student.Gender,
                ["Admission date"] = ForFile(admitted),
                ["Earlier readmissions"] = "0",
                ["Status"] = student.Status,
                ["Email"] = EmailOf(student, year),
                ["Mobile"] = student.MobileOf(1),
                ["Blood group"] = student.Blood ?? "",
                ["Permanent address"] = student.Home
            };
            if (student.Status != "Active")
            {
                values["Status since"] = ForFile(_today);
                values["Approval reference"] = await RecordDecisionAsync(registrar, "REG", ApprovalTypeCodes.StudentStatusChange,
                    $"Status of {student.Name}, {student.IdIn(year)}", departments: [_departments[student.Department]]);
            }
            var back = student.Status switch
            {
                "Suspended" => suspendedUntil.Month < 7 ? (suspendedUntil.Year, Semester: 2) : (Year: suspendedUntil.Year + 1, Semester: 1),
                "AwaitingReadmission" => (Year: _today.Year + 1, Semester: 1),
                _ => ((int Year, int Semester)?)null
            };
            if (back is { } expected)
                (values["Return year"], values["Return semester"]) = (
                    expected.Year.ToString(CultureInfo.InvariantCulture), expected.Semester.ToString(CultureInfo.InvariantCulture));
            if (student.Status == "Suspended")
                values["Suspended until"] = ForFile(suspendedUntil);
            if (values.Keys.Except(headings).FirstOrDefault() is { } unknown)
                throw new InvalidOperationException($"The import file of the students has no column {unknown} any more.");
            file.AppendLine(LineOf(headings.Select(h => values.GetValueOrDefault(h, ""))));
        }

        await ImportFileAsync(administrator, "Student", file.ToString());

        static string LineOf(IEnumerable<string> cells) => string.Join(',', cells.Select(c => $"\"{c.Replace("\"", "\"\"", StringComparison.Ordinal)}\""));
    }

    private static string ForFile(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>Uploads the file and runs the import (SR-18).</summary>
    private async Task ImportFileAsync(Actor administrator, string type, string content)
    {
        var id = await GetAsync<IImportService, int>(administrator, s => s.UploadAsync(
            new ImportFileRequest(type, new FileUpload($"{type.ToLowerInvariant()}.csv", Encoding.UTF8.GetBytes(content))), _cancellation));
        var import = await GetAsync<IImportService, ImportDetailsDto>(administrator, s => s.GetAsync(id, 1, _cancellation));
        if (!import.MayImport || !await GetAsync<IImportService, bool>(administrator, s => s.RunAsync(id, import.RowVersion, _cancellation)))
            throw new InvalidOperationException($"The sample file {type} cannot be imported: " + string.Join(" ", import.Errors.Items.Select(e => $"Row {e.RowNo}: {e.Message}")));
    }

    /// <summary>What the old lists did not hold. Filling a gap of an imported student needs no approval, a correction does (FR-STU-16).</summary>
    private async Task CompleteStudentAsync(Actor registrar, DemoStudent student, int year)
    {
        var id = student.IdIn(year);
        var gaps = (await ReadAsync()).Personal!.Gaps;
        if (gaps.Contains("name in Bangla"))
            await UpdatePersonAsync(null, null, personal => personal.MotherName);
        if (gaps.Contains("present address"))
            await ChangeAsync((s, change) => s.UpdateAddressesAsync(
                new UpdateAddressesRequest(change, "Student mess, College Road, near the main gate", student.Home), _cancellation));
        if (gaps.Contains("emergency contact"))
            await ChangeAsync((s, change) => s.UpdateContactsAsync(new UpdateContactsRequest(change,
                new ContactPersonDto(student.Father, "Father", student.MobileOf(2)), new ContactPersonDto(student.Mother, "Mother", student.MobileOf(3))), _cancellation));
        if (gaps.Contains("NID or birth registration number"))
            await ChangeAsync((s, change) => s.SetIdentityNumberAsync(
                new SetIdentityNumberRequest(change, "BirthRegistration", student.BirthRegistrationFor(year)), _cancellation));
        var exams = student.Exams.Split('|');
        if (gaps.Contains("SSC result"))
            await AddExamAsync("SSC", exams[0], exams[1], year - 3);
        if (gaps.Contains("HSC result"))
            await AddExamAsync("HSC", exams[2], exams[3], year - 1);
        if (student.Name == DemoStudents.Corrected && (await ReadAsync()).Personal!.MotherName == DemoStudents.MisspelledMother)
        {
            var referenceNo = await RecordDecisionAsync(registrar, "REG", ApprovalTypeCodes.StudentRecordChange,
                $"Mother's name of {student.Name}, {id}", departments: [_departments[student.Department]]);
            await UpdatePersonAsync(referenceNo, "Spelling as on the SSC certificate", _ => student.Mother);
        }

        Task<StudentDto> ReadAsync() => GetAsync<IStudentRecordService, StudentDto>(registrar, s => s.GetAsync(id, _cancellation));

        Task ChangeAsync(Func<IStudentRecordService, RecordChangeRequest, Task> work) => RunAsync<IStudentRecordService>(registrar, async s =>
            await work(s, new RecordChangeRequest(id, (await s.GetAsync(id, _cancellation)).RowVersion, null, null)));

        Task UpdatePersonAsync(string? referenceNo, string? reason, Func<StudentPersonalDto, string> mother) => RunAsync<IStudentRecordService>(registrar, async s =>
        {
            var record = await s.GetAsync(id, _cancellation);
            var personal = record.Personal!;
            await s.UpdatePersonAsync(new UpdatePersonRequest(new RecordChangeRequest(id, record.RowVersion, referenceNo, reason),
                record.NameEnglish, student.Bangla, personal.FatherName, mother(personal), personal.DateOfBirth, personal.Gender, personal.Nationality,
                personal.BloodGroup), _cancellation);
        });

        Task AddExamAsync(string level, string name, string gpa, int passingYear) => ChangeAsync((s, change) =>
        {
            var ofBoard = name is not ("OLevel" or "ALevel");
            var value = decimal.Parse(gpa, CultureInfo.InvariantCulture);
            var (group, subjects) = DemoStudents.SubjectsOf(student.Department);
            return s.SavePriorExamAsync(new SavePriorExamRequest(change, new PriorExamDto(
                level, name, DemoStudents.BoardOf(name, student.Home),
                ofBoard ? string.Create(CultureInfo.InvariantCulture, $"{100000 + (student.Roll * 37)}") : null,
                ofBoard ? string.Create(CultureInfo.InvariantCulture, $"{passingYear - 2}{100000 + (student.Roll * 53)}") : null,
                passingYear, ofBoard ? group : null, value,
                string.Join('\n', subjects.Index().Select(subject => $"{subject.Item}: {(value == 5 || subject.Index > 1 ? "A+" : "A")}")))), _cancellation);
        });
    }

    private async Task AddOfferingsAsync()
    {
        foreach (var department in _departments.Keys.Where(DemoCurricula.All.ContainsKey))
        {
            var coordinator = await AsAsync(DemoPeople.CoordinatorOf(department));
            foreach (var term in (await GetAsync<IOfferingService, IReadOnlyList<OfferingTermDto>>(coordinator, s => s.GetTermsAsync(_cancellation))).Where(t => t.IsOpen))
                if ((await GetAsync<IOfferingService, IReadOnlyList<OfferingPlanDto>>(coordinator, s => s.GetPlanAsync(term.Id, _cancellation))).Any(p => p.ToAdd > 0))
                    await GetAsync<IOfferingService, int>(coordinator, s => s.GenerateAsync(term.Id, _cancellation));
        }
    }

    // ---- Mark schemes (FR-EXM-11) ----

    /// <summary>English adds a second scheme, for language laboratories; BBA gives class work more marks from the next semester on.</summary>
    private async Task AddMarkSchemesAsync()
    {
        const string language = "Sessional without final test";
        var english = await AsAsync(DemoPeople.ChairmanOf("ENG"));
        if ((await SchemesAsync(english)).All(s => s.Name != language))
            await GetAsync<IMarkSchemeService, int>(english, s => s.AddAsync(new AddMarkSchemeRequest(_departments["ENG"], "Sessional", language,
                [new("Attendance", 10), new("LabPerformance", 60), new("VivaVoce", 30)], null, "Language laboratories are marked during the semester"), _cancellation));

        var business = await AsAsync(DemoPeople.ChairmanOf("BBA"));
        var theoryId = (await SchemesAsync(business)).Single(s => s is { CourseType: "Theory", Name: "Theory" }).Id;
        var theory = await GetAsync<IMarkSchemeService, MarkSchemeDetailsDto>(business, s => s.GetAsync(theoryId, _cancellation));
        if (theory.Versions.Count > 1)
            return;
        var referenceNo = await RecordDecisionAsync(business, ApprovingBodyCodes.DepartmentChairman, ApprovalTypeCodes.ParameterChange,
            "Marks of theory courses: 40 for continuous assessment and 50 for the semester-final examination", ownDepartment: "BBA");
        await GetAsync<IMarkSchemeService, DateOnly>(business, s => s.ChangeAsync(new ChangeMarkSchemeRequest(theoryId, 1,
            [new("Attendance", 10), new("ContinuousAssessment", 40), new("SemesterFinal", 50)], referenceNo,
            "Case studies and presentations get more weight"), _cancellation));
    }

    private Task<IReadOnlyList<MarkSchemeListItemDto>> SchemesAsync(Actor chairman) =>
        GetAsync<IMarkSchemeService, IReadOnlyList<MarkSchemeListItemDto>>(chairman, s => s.ListAsync(_cancellation));

    // ---- Notices (FR-SEC-10, BR-43) ----

    private async Task AddNoticesAsync()
    {
        var registrar = await AsAsync(DemoPeople.Registrar);
        var calendar = (await GetAsync<IAcademicCalendarService, IReadOnlyList<CalendarListItemDto>>(registrar, s => s.ListAsync(_cancellation)))
            .Where(c => c.IsPublished).MaxBy(c => (c.CalendarYear, c.SemesterNo))!;
        var semester = $"Semester {calendar.SemesterNo}, {calendar.CalendarYear}";

        await AddNoticeAsync(DemoPeople.Registrar, null, $"Class start of {semester}", isPublic: true, DemoPeople.Controller,
            $"""
            Classes of {semester} begin on {Show(calendar.TeachingStart!.Value)} and end on {Show(calendar.TeachingEnd!.Value)}.

            Every student registers with the department in the first days of the semester. Please bring the receipt of the semester fee.
            """);
        await AddNoticeAsync(DemoPeople.Controller, null, $"Semester final examinations of {semester}", isPublic: false, null,
            $"""
            The semester final examinations are planned from {Show(calendar.ExaminationStart!.Value)} to {Show(calendar.ExaminationEnd!.Value)}.

            The detailed routine follows from the Office of the Controller of Examinations. Teachers are asked to complete their classes in time.
            """);
        await AddNoticeAsync(DemoPeople.CoordinatorOf("CSE"), "CSE", "Programming contest for first-year students", isPublic: false, null,
            """
            The CSE department holds an internal programming contest in the Software Laboratory of Academic Building 1.

            Teams of three students register with Rakibul Hasan, Lecturer. Snacks and certificates are provided.
            """);
        await AddNoticeAsync(DemoPeople.CoordinatorOf("BBA"), "BBA", "Seminar: starting a small business in Bangladesh", isPublic: true, DemoPeople.ChairmanOf("BBA"),
            """
            Three young entrepreneurs from Dhaka, Rajshahi and Khulna tell how they started and what went wrong first.

            The seminar takes place in Hall B of the Central Auditorium. Students of every department are welcome.
            """);
        await AddNoticeAsync(DemoPeople.CoordinatorOf("CIVIL"), "CIVIL", "Field survey camp for second-year students", isPublic: false, null,
            """
            The practical survey camp runs for five days. Wear closed shoes and bring a field book, a scale and a water bottle.

            The Laboratory Technician hands out the instruments every morning at 8:30.
            """);

        // This one waits, so that the approval can be tried on the page.
        await AddNoticeAsync(DemoPeople.CoordinatorOf("ENG"), "ENG", "Annual drama evening of the English department", isPublic: true, null,
            """
            The students of the English department stage scenes from Shakespeare and Rabindranath Tagore in the Central Auditorium.

            Entry is free. Families and friends are welcome.
            """);
    }

    /// <param name="approver">Who approves a public notice; null leaves it waiting.</param>
    private async Task AddNoticeAsync(string author, string? department, string title, bool isPublic, string? approver, string body)
    {
        var writer = await AsAsync(author);
        if ((await AllAsync<INoticeService, NoticeListItemDto>(writer, (s, page) => s.ListAsync(null, page, _cancellation))).Any(n => n.Title == title))
            return;
        var id = await GetAsync<INoticeService, int>(writer, s => s.SaveAsync(new SaveNoticeRequest(
            null, null, null, title, body, department is null ? null : _departments[department], isPublic, _today.AddMonths(3), Submit: true), _cancellation));
        if (isPublic && approver is not null)
            await RunAsync<INoticeService>(await AsAsync(approver), async s => await s.DecideAsync(new NoticeDecision(
                id, (await s.GetAsync(id, _cancellation)).Versions[0].Id, Approve: true, null), _cancellation));
    }

    // ---- Shared parts ----

    /// <summary>Records a paper decision of the day of the clock under the next free number, and returns the number (BR-41).</summary>
    /// <param name="departments">Those the decision names; null for a decision that counts for the whole university.</param>
    /// <param name="ownDepartment">The department of a departmental body.</param>
    private async Task<string> RecordDecisionAsync(
        Actor recorder, string body, string type, string subject, IReadOnlyList<int>? departments = null, string? ownDepartment = null,
        IReadOnlyList<(string UserName, string Role, string? Department)>? lines = null)
    {
        var prefix = string.Create(CultureInfo.InvariantCulture, $"{ownDepartment ?? body}-{type}-{_clock.Today.Year}-");
        var used = (await AllAsync<IApprovalRecordService, ApprovalListItemDto>(recorder, (s, page) => s.SearchAsync(
            new ApprovalSearchRequest(prefix, type, page), _cancellation))).Select(r => r.ReferenceNo).ToHashSet();
        var referenceNo = Enumerable.Range(1, 9999).Select(number => prefix + number.ToString("0000", CultureInfo.InvariantCulture))
            .First(number => !used.Contains(number));
        await GetAsync<IApprovalRecordService, int>(recorder, s => s.RecordAsync(new ApprovalRequest(
            referenceNo, type, body, ownDepartment is null ? null : _departments[ownDepartment], null, _clock.Today, subject, null,
            ownDepartment is not null ? null : departments is null ? "University" : "SelectedDepartments", departments,
            lines is null ? null : [.. lines.Select(l => new ApprovalLineRequest(l.UserName, l.Role, l.Department is null ? null : _departments[l.Department]))]),
            _cancellation));
        return referenceNo;
    }

    private static DemoPerson Person(string userName) => DemoPeople.All.Single(p => p.UserName == userName);

    private static Dictionary<string, CurriculumCourseDto> CoursesOf(CurriculumVersionDto version) =>
        version.Semesters.SelectMany(s => s.Courses).ToDictionary(c => c.CourseCode);

    private async Task<int> ProgramIdAsync(Actor coordinator) =>
        (await GetAsync<ICurriculumService, CurriculumCreateOptionsDto>(coordinator, s => s.GetCreateOptionsAsync(_cancellation))).Programs[0].Id;

    private Task<List<CurriculumListItemDto>> VersionsAsync(Actor coordinator, string department) =>
        AllAsync<ICurriculumService, CurriculumListItemDto>(coordinator, (s, page) => s.SearchAsync(
            new CurriculumSearchRequest(_departments[department], null, page), _cancellation));

    private async Task<EmployeeListItemDto?> FindProfileAsync(string userName) =>
        (await AllAsync<IEmployeeService, EmployeeListItemDto>(await AsAsync(DemoPeople.Registrar), (s, page) => s.SearchAsync(
            new EmployeeSearchRequest(Person(userName).Name, null, null, null, null, page), _cancellation)))
        .SingleOrDefault(e => e.Name == Person(userName).Name);

    private static string Show(DateOnly date) => date.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);

    // ---- Who acts ----

    /// <summary>The person with the roles that the database says they hold today, acting ones included.</summary>
    private async Task<Actor> AsAsync(string userName)
    {
        var account = await RequireAccountAsync(userName);
        var administrator = await FirstAdministratorAsync();
        var codes = (await GetAsync<IReferenceDataService, IReadOnlyList<RoleDto>>(null, s => s.GetRolesAsync(_cancellation))).ToDictionary(r => r.Name, r => r.Code);
        var names = (await GetAsync<IReferenceDataService, IReadOnlyList<DepartmentDto>>(null, s => s.GetDepartmentsAsync(_cancellation))).ToDictionary(d => d.Name, d => d.Id);
        var acting = await AllAsync<IActingAppointmentService, ActingAppointmentDto>(administrator, (s, page) => s.ListAsync(page, _cancellation));
        return new Actor
        {
            UserId = account.Id,
            HeldRoles =
            [
                .. account.Roles.Where(r => r.State == "In force").Select(r => new HeldRole(codes[r.RoleName], DepartmentOf(r.DepartmentName))),
                .. acting.Where(a => a.UserId == account.Id && a.State == "In force")
                    .Select(a => new HeldRole(codes[a.RoleName], DepartmentOf(a.DepartmentName), a.Id))
            ]
        };

        int? DepartmentOf(string? name) => name is null ? null : names[name];
    }

    private async Task<bool> HoldsAsync(string userName, string role) => (await AsAsync(userName)).HeldRoles.Any(held => held.Role == role);

    /// <summary>The account that the site makes when it starts for the first time.</summary>
    private async Task<Actor> FirstAdministratorAsync()
    {
        var reader = new Actor { HeldRoles = [new HeldRole(Roles.SystemAdministrator)] };
        var administrators = await AllAsync<IUserAccountService, UserListItemDto>(reader, (s, page) => s.SearchAsync(
            new UserSearchRequest(null, Roles.SystemAdministrator, "Active", page), _cancellation));
        var first = administrators.MinBy(a => a.Id)
            ?? throw new InvalidOperationException("There is no System Administrator yet. Start the site once with the FirstAdministrator settings, then fill the demo data.");
        return new Actor { UserId = first.Id, HeldRoles = reader.HeldRoles };
    }

    private async Task<UserDetailsDto?> FindAccountAsync(string userName)
    {
        var reader = new Actor { HeldRoles = [new HeldRole(Roles.SystemAdministrator)] };
        var found = (await AllAsync<IUserAccountService, UserListItemDto>(reader, (s, page) => s.SearchAsync(
            new UserSearchRequest(userName, null, null, page), _cancellation))).SingleOrDefault(a => a.UserName == userName);
        return found is null ? null : await GetAsync<IUserAccountService, UserDetailsDto>(reader, s => s.GetAsync(found.Id, _cancellation));
    }

    private async Task<UserDetailsDto> RequireAccountAsync(string userName) =>
        await FindAccountAsync(userName) ?? throw new InvalidOperationException($"The demo account {userName} is missing.");

    // ---- Calls ----

    private async Task RequireMigratedAsync()
    {
        await using var scope = _services.CreateAsyncScope();
        var context = (DbContext)scope.ServiceProvider.GetRequiredService(_contextType);
        if ((await context.Database.GetPendingMigrationsAsync(_cancellation)).Any())
            throw new InvalidOperationException("The database misses the newest migrations. Apply them first (dotnet ef database update), then fill the demo data.");
    }

    private async Task SendMessagesAsync()
    {
        while (await GetAsync<INotificationDispatchService, int>(null, s => s.DispatchDueAsync(_cancellation)) > 0)
        {
            // The next ones are due.
        }
    }

    private async Task<List<TItem>> AllAsync<TService, TItem>(Actor actor, Func<TService, int, Task<PagedResult<TItem>>> readPage) where TService : notnull
    {
        var items = new List<TItem>();
        for (var page = 1; ; page++)
        {
            var result = await GetAsync<TService, PagedResult<TItem>>(actor, s => readPage(s, page));
            items.AddRange(result.Items);
            if (result.Items.Count == 0 || items.Count >= result.TotalCount)
                return items;
        }
    }

    private Task<bool> RunAsync<TService>(Actor? actor, Func<TService, Task> work) where TService : notnull =>
        GetAsync<TService, bool>(actor, async service =>
        {
            await work(service);
            return true;
        });

    /// <summary>One call is one request: it has its own scope, database connection and user.</summary>
    private async Task<TResult> GetAsync<TService, TResult>(Actor? actor, Func<TService, Task<TResult>> work) where TService : notnull
    {
        await using var scope = _services.CreateAsyncScope();
        var current = scope.ServiceProvider.GetRequiredService<Actor>();
        current.UserId = actor?.UserId;
        current.HeldRoles = actor?.HeldRoles ?? [];
        scope.ServiceProvider.GetRequiredService<AuditContext>().SourceAddress = "demo data"; // tells these entries apart in the audit log
        return await work(scope.ServiceProvider.GetRequiredService<TService>());
    }

    private sealed class Actor : ICurrentUser
    {
        public int? UserId { get; set; }

        public IReadOnlyCollection<HeldRole> HeldRoles { get; set; } = [];
    }
}
