using UA.Entities.Students;
using UA.Entities.Students.Enums;
using UA.Facade.Rules.Students;
using UA.Framework.Security;

namespace UA.Facade.Tests.Rules.Students;

/// <summary>Today is 10 January 2027.</summary>
public class StudentStatusRuleTests
{
    private static readonly DateOnly Today = new(2027, 1, 10);
    private static readonly DateOnly Joined = new(2024, 1, 8);
    private static readonly StudentStatusHistory First = Row(1, null, StudentStatus.Active, Joined);

    [Fact]
    public void BR44_Only_the_changes_of_the_state_diagram_are_allowed()
    {
        (StudentStatus, StudentStatus)[] diagram =
        [
            (StudentStatus.Active, StudentStatus.Graduated), (StudentStatus.Graduated, StudentStatus.Alumni), (StudentStatus.Active, StudentStatus.AwaitingReadmission),
            (StudentStatus.AwaitingReadmission, StudentStatus.Active), (StudentStatus.Active, StudentStatus.Suspended),
            (StudentStatus.Suspended, StudentStatus.AwaitingReadmission), (StudentStatus.Suspended, StudentStatus.Active), (StudentStatus.Active, StudentStatus.Withdrawn),
            (StudentStatus.Active, StudentStatus.StudentshipCancelled), (StudentStatus.AwaitingReadmission, StudentStatus.StudentshipCancelled),
            (StudentStatus.Active, StudentStatus.Expelled), (StudentStatus.Suspended, StudentStatus.Expelled),
            (StudentStatus.AwaitingReadmission, StudentStatus.Withdrawn), (StudentStatus.Suspended, StudentStatus.StudentshipCancelled)
        ];
        var all = Enum.GetValues<StudentStatus>();

        Assert.Equal(diagram.Order(), (from a in all from b in all where StudentStatusRule.IsAllowed(a, b) select (a, b)).Order());
    }

    [Theory]
    [InlineData(StudentStatus.Active, StudentStatus.Suspended, StudentStatus.StudentshipCancelled, StudentStatus.Expelled)]
    [InlineData(StudentStatus.Suspended, StudentStatus.StudentshipCancelled, StudentStatus.Expelled)]
    [InlineData(StudentStatus.AwaitingReadmission, StudentStatus.StudentshipCancelled)]
    [InlineData(StudentStatus.Expelled)]
    [InlineData(StudentStatus.Graduated)]
    public void BR44_A_decision_alone_starts_only_a_suspension_a_cancellation_or_an_expulsion(StudentStatus from, params StudentStatus[] next) =>
        Assert.Equal(next, StudentStatusRule.NextByDecision(from));

    [Fact]
    public void BR44_The_Controller_decides_on_Graduated_and_the_Registrar_on_the_rest()
    {
        Assert.All(Enum.GetValues<StudentStatus>(), s =>
            Assert.Equal(s == StudentStatus.Graduated ? Roles.ControllerOfExaminations : Roles.Registrar, StudentStatusRule.OfficeFor(s)));
        Assert.Equal(Roles.ControllerOfExaminations, StudentStatusRule.OfficeForCorrection(StudentStatus.Graduated, StudentStatus.Active));
        Assert.Equal(Roles.ControllerOfExaminations, StudentStatusRule.OfficeForCorrection(StudentStatus.Active, StudentStatus.Graduated));
        Assert.Equal(Roles.Registrar, StudentStatusRule.OfficeForCorrection(StudentStatus.Active, StudentStatus.Expelled));
    }

    [Theory]
    [InlineData("Expelled", "2027-01-10", null)]
    [InlineData("Expelled", "2024-01-08", null)] // the day of the status before
    [InlineData("Expelled", "2024-01-07", "too early")]
    [InlineData("Expelled", "2027-01-11", "future")]
    [InlineData("Active", "2027-01-10", "already")]
    [InlineData("Alumni", "2027-01-10", "cannot become")]
    [InlineData("Withdrawn", "2027-01-10", "step of its own")]
    [InlineData("Graduated", "2027-01-10", "step of its own")]
    public void BR44_A_change_follows_the_diagram_and_the_status_in_force(string status, string date, string? problem) =>
        AssertProblem(problem, StudentStatusRule.FindChangeProblem([First], new StatusValues(Enum.Parse<StudentStatus>(status), DateOnly.Parse(date), null, null, null), Today));

    [Theory]
    [InlineData("2027-06-30", 2027, 2, null)] // free from 1 July, so semester 2
    [InlineData("2027-06-30", 2027, 1, "before 2027, semester 2")]
    [InlineData("2027-06-29", 2027, 1, null)]
    [InlineData("2027-12-31", 2028, 1, null)]
    [InlineData("2027-12-31", 2027, 2, "before 2028, semester 1")]
    [InlineData("2027-01-10", 2027, 2, "last day of the suspension")] // must be later than the first day
    [InlineData(null, 2027, 2, "last day of the suspension")]
    [InlineData("2027-06-30", null, 2, "expected back")]
    [InlineData("2027-06-30", 2027, null, "expected back")]
    [InlineData("2027-06-30", 2027, 3, "expected back")]
    public void FRSTU04_A_suspension_has_a_last_day_and_an_expected_return_after_it(string? until, int? year, int? semester, string? problem) =>
        AssertProblem(problem, StudentStatusRule.FindChangeProblem([First],
            new StatusValues(StudentStatus.Suspended, Today, until is null ? null : DateOnly.Parse(until), year, semester), Today));

    [Fact]
    public void FRSTU04_A_final_status_has_neither_an_end_nor_a_return()
    {
        AssertProblem("Only a suspension", StudentStatusRule.FindChangeProblem([First], new StatusValues(StudentStatus.Expelled, Today, Today.AddDays(9), null, null), Today));
        AssertProblem("expected return", StudentStatusRule.FindChangeProblem([First], new StatusValues(StudentStatus.Expelled, Today, null, 2028, 1), Today));
    }

    [Fact]
    public void BR42_A_correction_stays_between_the_entries_before_and_after()
    {
        var suspended = Suspended(2, new(2026, 3, 1));
        var expelled = Row(3, StudentStatus.Suspended, StudentStatus.Expelled, new(2026, 5, 1));
        StudentStatusHistory[] rows = [First, suspended, expelled];

        Assert.Null(Correct(rows, suspended, StatusValues.Of(suspended) with { EffectiveDate = new(2026, 5, 1) }));
        Assert.Null(Correct(rows, suspended, StatusValues.Of(suspended) with { SuspendedUntil = new(2026, 12, 31), ReturnYear = 2027, ReturnSemester = 1 }));
        AssertProblem("next entry", Correct(rows, suspended, StatusValues.Of(suspended) with { EffectiveDate = new(2026, 5, 2) }));
        AssertProblem("too early", Correct(rows, suspended, StatusValues.Of(suspended) with { EffectiveDate = new(2024, 1, 7) }));
        AssertProblem("future", Correct(rows, expelled, StatusValues.Of(expelled) with { EffectiveDate = new(2027, 1, 11) }));
        AssertProblem("already", Correct(rows, suspended, StatusValues.Of(suspended)));
        AssertProblem("Take a wrong status back", Correct(rows, expelled, StatusValues.Of(expelled) with { Status = StudentStatus.Withdrawn }));
        AssertProblem("began with the admission", Correct(rows, First, StatusValues.Of(First) with { EffectiveDate = new(2024, 2, 1) }));
    }

    [Fact]
    public void BR42_A_corrected_entry_is_replaced_by_its_correction()
    {
        var wrong = Row(2, StudentStatus.Active, StudentStatus.Expelled, new(2026, 3, 1));
        var right = Row(3, StudentStatus.Active, StudentStatus.Expelled, new(2026, 3, 2), corrects: 2);
        StudentStatusHistory[] rows = [First, wrong, right];

        Assert.Same(right, StudentHistory.StatusInForce(rows));
        AssertProblem("corrected already", Correct(rows, wrong, StatusValues.Of(wrong) with { EffectiveDate = Today }));
        Assert.Null(Correct(rows, right, StatusValues.Of(right) with { EffectiveDate = Today }));
    }

    [Fact]
    public void BR42_Only_the_first_status_of_a_migrated_student_without_a_later_one_can_become_another()
    {
        var suspended = new StatusValues(StudentStatus.Suspended, new(2026, 9, 1), new(2027, 6, 30), 2027, 2);

        Assert.Null(Correct([First], First, suspended));
        AssertProblem("began with the admission", Correct([First], First, suspended, isMigrated: false));
        AssertProblem("began with the admission", Correct([First, Row(2, StudentStatus.Active, StudentStatus.Expelled, Today)], First, suspended));

        var graduated = Row(1, null, StudentStatus.Graduated, new(2026, 2, 1));
        Assert.Null(Correct([graduated], graduated, new StatusValues(StudentStatus.Active, Joined, null, null, null)));
        AssertProblem("since the day of joining", Correct([graduated], graduated, new StatusValues(StudentStatus.Active, new(2026, 2, 1), null, null, null)));
    }

    [Fact]
    public void BR42_Taking_back_brings_the_earlier_status_with_its_end_from_the_day_of_the_wrong_one()
    {
        var suspended = Suspended(2, new(2026, 3, 1));
        var wrong = Row(3, StudentStatus.Suspended, StudentStatus.Expelled, new(2026, 5, 1));
        StudentStatusHistory[] rows = [First, suspended, wrong];

        Assert.Null(StudentStatusRule.FindReversalProblem(rows));
        Assert.Equal(StatusValues.Of(suspended) with { EffectiveDate = new(2026, 5, 1) }, StudentStatusRule.Restored(rows));

        var back = Row(4, StudentStatus.Expelled, StudentStatus.Suspended, new(2026, 5, 1), reverses: 3);
        AssertProblem("taken back a wrong status already", StudentStatusRule.FindReversalProblem([.. rows, back]));
        AssertProblem("nothing to correct", Correct([.. rows, back], wrong, StatusValues.Of(wrong) with { EffectiveDate = Today }));
        AssertProblem("first status", StudentStatusRule.FindReversalProblem([First]));
        var active = Row(3, StudentStatus.Expelled, StudentStatus.Active, new(2026, 5, 1), reverses: 2);
        StudentStatusHistory[] simple = [First, Row(2, StudentStatus.Active, StudentStatus.Expelled, new(2026, 5, 1)), active];
        AssertProblem("nothing to correct", Correct(simple, active, StatusValues.Of(active) with { EffectiveDate = Today }));
    }

    [Fact]
    public void BR42_A_restored_suspension_can_get_another_end_and_is_still_a_take_back()
    {
        var back = new StudentStatusHistory
        {
            Id = 4, OldStatus = StudentStatus.Expelled, NewStatus = StudentStatus.Suspended, EffectiveDate = new(2026, 5, 1), SuspendedUntil = new(2026, 6, 30), ReturnYear = 2026,
            ReturnSemester = 2, ReversesId = 3
        };
        StudentStatusHistory[] rows = [First, Suspended(2, new(2026, 3, 1)), Row(3, StudentStatus.Suspended, StudentStatus.Expelled, new(2026, 5, 1)), back];
        var longer = StatusValues.Of(back) with { SuspendedUntil = new(2026, 12, 31), ReturnYear = 2027, ReturnSemester = 1 };

        Assert.True(StudentStatusRule.IsCorrectable(rows, back, isMigrated: true));
        Assert.Null(Correct(rows, back, longer));
        AssertProblem("Leave the date", Correct(rows, back, longer with { EffectiveDate = new(2026, 5, 2) }));

        var corrected = new StudentStatusHistory
        {
            Id = 5, OldStatus = StudentStatus.Expelled, NewStatus = StudentStatus.Suspended, EffectiveDate = new(2026, 5, 1), SuspendedUntil = new(2026, 12, 31), ReturnYear = 2027,
            ReturnSemester = 1, CorrectsId = 4
        };
        StudentStatusHistory[] after = [.. rows, corrected];
        Assert.Same(corrected, StudentHistory.StatusInForce(after));
        AssertProblem("taken back a wrong status already", StudentStatusRule.FindReversalProblem(after)); // or the expulsion would hold again
        Assert.Null(Correct(after, corrected, StatusValues.Of(back)));
    }

    [Theory]
    [InlineData("2026-06-29", false)]
    [InlineData("2026-06-30", true)] // the last day itself: the restored row could not begin before its end
    public void BR42_A_suspension_that_had_ended_is_not_restored_as_it_is(string wrongSince, bool isRefused) =>
        Assert.Equal(isRefused, StudentStatusRule.FindReversalProblem(
            [First, Suspended(2, new(2026, 3, 1)), Row(3, StudentStatus.Suspended, StudentStatus.Expelled, DateOnly.Parse(wrongSince))]) is not null);

    [Fact]
    public void FRSTU06_A_section_changes_inside_the_batch_and_not_before_the_present_one()
    {
        StudentPlacement[] rows = [Place(1, 11, PlacementCause.Migration, Joined), Place(2, 12, PlacementCause.SectionChange, new(2026, 1, 5))];

        Assert.Null(Move(11, new(2026, 1, 5)));
        Assert.Null(Move(13, Today, status: StudentStatus.Suspended));
        AssertProblem("already", Move(12, Today));
        AssertProblem("too early", Move(13, new(2026, 1, 4)));
        AssertProblem("future", Move(13, Today.AddDays(1)));
        AssertProblem("another batch", Move(13, Today, isInBatch: false));
        AssertProblem("takes no seat", Move(13, Today, status: StudentStatus.AwaitingReadmission));

        string? Move(int section, DateOnly date, StudentStatus status = StudentStatus.Active, bool isInBatch = true) =>
            SectionChangeRule.FindMoveProblem(rows, status, section, isInBatch, date, Today);
    }

    [Fact]
    public void FRSTU05_Only_the_date_of_a_section_change_is_corrected_between_its_neighbours()
    {
        StudentPlacement[] rows =
        [
            Place(1, 11, PlacementCause.Migration, Joined), Place(2, 12, PlacementCause.SectionChange, new(2026, 1, 5)), Place(3, 13, PlacementCause.SectionChange, new(2026, 7, 5))
        ];

        Assert.Null(SectionChangeRule.FindCorrectionProblem(rows, rows[1], Joined, Today));
        Assert.Null(SectionChangeRule.FindCorrectionProblem(rows, rows[1], new(2026, 7, 5), Today));
        AssertProblem("next entry", SectionChangeRule.FindCorrectionProblem(rows, rows[1], new(2026, 7, 6), Today));
        AssertProblem("too early", SectionChangeRule.FindCorrectionProblem(rows, rows[1], Joined.AddDays(-1), Today));
        AssertProblem("already", SectionChangeRule.FindCorrectionProblem(rows, rows[1], new(2026, 1, 5), Today));
        AssertProblem("no section change", SectionChangeRule.FindCorrectionProblem(rows, rows[0], Today, Today));
    }

    private static string? Correct(StudentStatusHistory[] rows, StudentStatusHistory wrong, StatusValues values, bool isMigrated = true) =>
        StudentStatusRule.FindCorrectionProblem(rows, wrong, values, isMigrated, Joined, Today);

    private static void AssertProblem(string? expected, string? problem)
    {
        if (expected is null)
            Assert.Null(problem);
        else
            Assert.Contains(expected, problem, StringComparison.Ordinal);
    }

    private static StudentStatusHistory Suspended(int id, DateOnly from) => new()
    {
        Id = id, OldStatus = StudentStatus.Active, NewStatus = StudentStatus.Suspended, EffectiveDate = from, SuspendedUntil = new DateOnly(2026, 6, 30), ReturnYear = 2026,
        ReturnSemester = 2
    };

    private static StudentStatusHistory Row(int id, StudentStatus? old, StudentStatus status, DateOnly from, int? corrects = null, int? reverses = null) => new()
    {
        Id = id, OldStatus = old, NewStatus = status, EffectiveDate = from, CorrectsId = corrects, ReversesId = reverses
    };

    private static StudentPlacement Place(int id, int section, PlacementCause cause, DateOnly from) => new() { Id = id, SectionId = section, Cause = cause, StartDate = from };
}
