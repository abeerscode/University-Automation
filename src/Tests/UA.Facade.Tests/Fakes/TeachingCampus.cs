using NSubstitute;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Common;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;
using UA.Entities.Faculty;
using UA.Entities.Faculty.Enums;
using UA.Facade.DTO.Administration;
using UA.Facade.Implementation.Academics;
using UA.Framework.Security;
using FacultyMember = UA.Entities.Faculty.Faculty;

namespace UA.Facade.Tests.Fakes;

/// <summary>
/// The <see cref="Fakes.Campus"/> with teachers, rooms, class periods and weekly classes. Dr. Sultana (1) teaches Algorithms and its lab for section A; Mr. Karim (2) and
/// Ms. Dipa (3, of BBA) are free. Teaching runs from Monday 11 January to 9 May 2027; Friday is the weekly holiday.
/// </summary>
internal sealed class TeachingCampus
{
    public const int Sultana = 1;
    public const int Karim = 2;
    public const int Dipa = 3;
    public const int Nine = 1;
    public const int Ten = 2;
    public const int LabNine = 3;
    public const int LabHalfPastTen = 4;

    public TeachingCampus()
    {
        Campus.AddDate(CalendarEventType.Teaching, new(2027, 1, 11), new(2027, 5, 9));
        AddTeacher(Sultana, "Dr. Sultana", Campus.Cse);
        AddTeacher(Karim, "Mr. Karim", Campus.Cse);
        AddTeacher(Dipa, "Ms. Dipa", Campus.Bba);
        var set = new ClassPeriodSet { Id = 1, DepartmentId = Campus.Cse, Department = Campus.Program.Department, VersionNo = 1, EffectiveFrom = new(2020, 1, 1) };
        foreach (var (id, type, no, start, end) in new[]
        {
            (Nine, ClassPeriodType.Theory, 1, new TimeOnly(9, 0), new TimeOnly(10, 0)), (Ten, ClassPeriodType.Theory, 2, new TimeOnly(10, 0), new TimeOnly(11, 0)),
            (LabNine, ClassPeriodType.Sessional, 1, new TimeOnly(9, 0), new TimeOnly(10, 30)), (LabHalfPastTen, ClassPeriodType.Sessional, 2, new TimeOnly(10, 30), new TimeOnly(12, 0))
        })
            set.Periods.Add(new ClassPeriod { Id = id, ClassPeriodSet = set, PeriodType = type, PeriodNo = (byte)no, StartTime = start, EndTime = end });
        PeriodSets.Add(set);
        var scheme = new MarkSchemeVersion { Id = 1 };
        foreach (var (component, no) in new[] { MarkComponentType.Attendance, MarkComponentType.ContinuousAssessment, MarkComponentType.SemesterFinal }.Select((c, i) => (c, i)))
            scheme.Components.Add(new MarkSchemeComponent { ComponentType = component, SortOrder = (byte)no });
        foreach (var offering in Campus.Offerings)
        {
            (offering.MarkSchemeVersion, offering.RowVersion) = (scheme, [1]);
            Teach(offering, Sultana);
        }

        Campus.Saving = Sync;
        Campus.Access.FindScopeAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(new AccessScopeDto(false, [], []));
        Book = new RoutineBook(Routines.AsRepository(), Slots.AsRepository(), Sessions.AsRepository(), Campus.CalendarEvents.AsRepository(), Campus.Students.AsRepository(), Teachers.AsRepository(),
            Campus.Notifications, Campus.Clock);
    }

    public Campus Campus { get; } = new();

    public List<FacultyMember> Teachers { get; } = [];

    public List<OfferingTeacher> Assignments { get; } = [];

    public List<ClassRoutine> Routines { get; } = [];

    public List<RoutineSlot> Slots { get; } = [];

    public List<ClassSession> Sessions { get; } = [];

    public List<ClassPeriodSet> PeriodSets { get; } = [];

    public List<Room> Rooms { get; } =
    [
        new Room { Id = 1, Building = "Academic", Name = "301" }, new Room { Id = 2, Building = "Academic", Name = "302" }, new Room { Id = 3, Building = "Old", Name = "101", IsActive = false }
    ];

    public RoutineBook Book { get; }

    public Offering Theory => Campus.Offerings[0];

    public Offering Lab => Campus.Offerings[1];

    public static string VersionOf(AuditableEntity row) => Convert.ToBase64String(row.RowVersion);

    public static IRepository<T> Empty<T>() where T : EntityBase => new List<T>().AsRepository();

    public FacultyMember Teacher(int id) => Teachers.Single(t => t.Id == id);

    public OfferingTeacher Current(Offering offering) => offering.Teachers.Single(t => t.EndedAt is null);

    public OfferingTeacher Teach(Offering offering, int teacherId)
    {
        var assignment = new OfferingTeacher
        {
            Id = Campus.Next(), OfferingId = offering.Id, Offering = offering, FacultyId = teacherId, Faculty = Teacher(teacherId), AssignedAt = Campus.At(2026, 12, 20)
        };
        offering.Teachers.Add(assignment);
        Assignments.Add(assignment);
        return assignment;
    }

    /// <summary>A second section of the batch that takes Algorithms with Mr. Karim.</summary>
    public Offering AddSectionB()
    {
        var offering = Campus.AddOffering(Campus.Algorithms, Campus.SectionB);
        (offering.MarkSchemeVersion, offering.RowVersion) = (Theory.MarkSchemeVersion, [1]);
        Teach(offering, Karim);
        return offering;
    }

    public ClassRoutine AddRoutine(Section section, DateTimeOffset? publishedAt)
    {
        var routine = new ClassRoutine { Id = Campus.Next(), AcademicTermId = Campus.Term.Id, AcademicTerm = Campus.Term, SectionId = section.Id, Section = section, PublishedAt = publishedAt, RowVersion = [3] };
        Routines.Add(routine);
        return routine;
    }

    public RoutineSlot AddSlot(ClassRoutine routine, Offering offering, int teacherId, DayOfWeek day, int period = Nine, int roomId = 1)
    {
        var slot = new RoutineSlot
        {
            Id = Campus.Next(), ClassRoutineId = routine.Id, ClassRoutine = routine, AcademicTermId = Campus.Term.Id, OfferingId = offering.Id, FacultyId = teacherId, RoomId = roomId, DayOfWeek = day,
            FirstPeriodId = period, LastPeriodId = period, EffectiveFrom = new(2027, 1, 11)
        };
        Slots.Add(slot);
        Sync();
        return slot;
    }

    public ClassSession AddSession(RoutineSlot slot, DateOnly on, ClassStatus status)
    {
        var session = new ClassSession
        {
            Id = Campus.Next(), OfferingId = slot.OfferingId, Offering = slot.Offering, RoutineSlotId = slot.Id, RoutineSlot = slot, ClassDate = on, StartTime = slot.FirstPeriod.StartTime,
            EndTime = slot.LastPeriod.EndTime, RoomId = slot.RoomId, Room = slot.Room, FacultyId = slot.FacultyId, Faculty = slot.Faculty, Status = status
        };
        Sessions.Add(session);
        return session;
    }

    private void AddTeacher(int id, string name, int departmentId) => Teachers.Add(new FacultyMember
    {
        Id = id, DepartmentId = departmentId, Department = new Department { Id = departmentId, Code = departmentId == Campus.Cse ? "CSE" : "BBA" }, Designation = Designation.AssistantProfessor,
        Employee = new Employee
        {
            Id = id, EmployeeReference = $"E-{id}", NameEnglish = name, UserAccountId = 20 + id, UserAccount = new UserAccount { Id = 20 + id, DisplayName = name, Status = UserAccountStatus.Active }
        }
    });

    private void Sync()
    {
        foreach (var assignment in Assignments)
        {
            assignment.Offering ??= Campus.Offerings.Single(o => o.Id == assignment.OfferingId);
            if (!assignment.Offering.Teachers.Contains(assignment))
                assignment.Offering.Teachers.Add(assignment);
        }

        foreach (var routine in Routines)
        {
            routine.Section ??= Campus.Sections.Single(s => s.Id == routine.SectionId);
            routine.AcademicTerm ??= Campus.Term;
            if (routine.RowVersion.Length == 0)
                routine.RowVersion = [3];
        }

        var periods = PeriodSets.SelectMany(s => s.Periods).ToList();
        foreach (var slot in Slots)
        {
            slot.ClassRoutine ??= Routines.Single(r => r.Id == slot.ClassRoutineId);
            slot.ClassRoutineId = slot.ClassRoutine.Id;
            slot.Offering = Campus.Offerings.Single(o => o.Id == slot.OfferingId);
            slot.Faculty = Teacher(slot.FacultyId);
            slot.Room = Rooms.Single(r => r.Id == slot.RoomId);
            slot.FirstPeriod = periods.Single(p => p.Id == slot.FirstPeriodId);
            slot.LastPeriod = periods.Single(p => p.Id == slot.LastPeriodId);
        }
    }
}
