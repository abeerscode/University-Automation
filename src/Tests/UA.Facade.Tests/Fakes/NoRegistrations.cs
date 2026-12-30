using NSubstitute;
using UA.DataAccess.Interface.Common;
using UA.Entities.Common;
using UA.Facade.Implementation.Academics;
using UA.Facade.Implementation.Examinations;
using UA.Facade.Implementation.Finance;
using UA.Facade.Interface.Common;

namespace UA.Facade.Tests.Fakes;

internal static class NoRegistrations
{
    /// <summary>A registration book without a published semester: a change of a student or an offering has no registration to follow it.</summary>
    public static RegistrationBook Book(FixedClock clock)
    {
        var notifications = Substitute.For<INotificationQueue>();
        var ledger = new LedgerBook(Empty<Entities.Finance.LedgerAccount>(), new List<Entities.Students.Student>().AsRepository(), Empty<Entities.Finance.FeeType>(), Empty<Entities.Finance.FeeRate>(),
            Empty<Entities.Finance.LedgerEntry>(), Empty<Entities.Finance.Receipt>(), notifications, clock);
        return new RegistrationBook(Empty<Entities.Academics.Registration>(), Empty<Entities.Academics.AcademicTerm>(), Empty<Entities.Academics.Offering>(),
            Empty<Entities.Academics.Section>(), Empty<Entities.Finance.Waiver>(), ledger,
            new ExamEntryBook(Empty<Entities.Examinations.ExamEvent>(), Empty<Entities.Academics.CalendarEvent>(), Empty<Entities.Examinations.ExamEntryForm>(), Empty<Entities.Examinations.ExamEntryCourse>(),
                Empty<Entities.Examinations.ExamCourse>(), Empty<Entities.Examinations.CourseResult>(), Empty<Entities.Academics.Registration>(), Empty<Entities.Academics.CourseEquivalence>(),
                Empty<Entities.Academics.Offering>(), Substitute.For<IConfigurationParameterService>(), ledger, clock), notifications, clock);
    }

    /// <summary>A routine book of a university without classes.</summary>
    public static RoutineBook Routine(FixedClock clock) => new(Empty<Entities.Academics.ClassRoutine>(), Empty<Entities.Academics.RoutineSlot>(), Empty<Entities.Academics.ClassSession>(), Empty<Entities.Academics.CalendarEvent>(),
        new List<Entities.Students.Student>().AsRepository(), Empty<Entities.Faculty.Faculty>(), Substitute.For<INotificationQueue>(), clock);

    private static IRepository<T> Empty<T>() where T : EntityBase => new List<T>().AsRepository();
}
