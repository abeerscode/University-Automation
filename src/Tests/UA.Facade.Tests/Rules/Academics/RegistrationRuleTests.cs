using UA.Entities.Academics.Enums;
using UA.Facade.Rules.Academics;

namespace UA.Facade.Tests.Rules.Academics;

/// <summary>Registration from 3 to 7 January, late from 10 to 14, last day 21 January 2027.</summary>
public class RegistrationRuleTests
{
    private static readonly RegistrationWindow Window = new(new(Day(3), Day(7)), new(Day(10), Day(14)), Day(21), Day(12));

    private static DateOnly Day(int day) => new(2027, 1, day);

    [Theory]
    [InlineData(2, RegistrationPhase.Ahead)]
    [InlineData(3, RegistrationPhase.Open)]
    [InlineData(7, RegistrationPhase.Open)]
    [InlineData(8, RegistrationPhase.Late)]
    [InlineData(14, RegistrationPhase.Late)]
    [InlineData(15, RegistrationPhase.PaymentOnly)]
    [InlineData(21, RegistrationPhase.PaymentOnly)]
    [InlineData(22, RegistrationPhase.Closed)]
    public void BR09_The_registration_has_its_windows(int day, RegistrationPhase phase) => Assert.Equal(phase, RegistrationRule.PhaseOn(Window, Day(day)));

    [Theory]
    [InlineData(RegistrationStatus.Provisional, RegistrationPhase.Open, null)]
    [InlineData(RegistrationStatus.Provisional, RegistrationPhase.Late, null)]
    [InlineData(RegistrationStatus.Provisional, RegistrationPhase.Ahead, "not open yet")]
    [InlineData(RegistrationStatus.Provisional, RegistrationPhase.PaymentOnly, "has ended")]
    [InlineData(RegistrationStatus.Provisional, RegistrationPhase.Closed, "has ended")]
    [InlineData(RegistrationStatus.Submitted, RegistrationPhase.Open, "already")]
    [InlineData(RegistrationStatus.Confirmed, RegistrationPhase.Open, "already")]
    [InlineData(RegistrationStatus.Cancelled, RegistrationPhase.Open, "cancelled")]
    public void BR09_A_registration_is_submitted_once_in_the_two_windows(RegistrationStatus status, RegistrationPhase phase, string? problem)
    {
        var found = RegistrationRule.FindSubmitProblem(status, phase, []);

        if (problem is null)
            Assert.Null(found);
        else
            Assert.Contains(problem, found, StringComparison.Ordinal);
    }

    [Fact]
    public void BR09_Overdue_dues_block_the_registration_and_are_named() =>
        Assert.Contains("Semester fee, 2026; Late fine", RegistrationRule.FindSubmitProblem(RegistrationStatus.Provisional, RegistrationPhase.Open, ["Semester fee, 2026", "Late fine"]), StringComparison.Ordinal);

    [Theory]
    [InlineData(RegistrationStatus.Submitted, RegistrationPhase.PaymentOnly, true, false, true)]
    [InlineData(RegistrationStatus.Submitted, RegistrationPhase.Closed, true, false, false)] // no registration after the last day
    [InlineData(RegistrationStatus.Submitted, RegistrationPhase.Open, false, false, false)]
    [InlineData(RegistrationStatus.Submitted, RegistrationPhase.Open, true, true, false)]
    [InlineData(RegistrationStatus.Provisional, RegistrationPhase.Open, true, false, false)]
    [InlineData(RegistrationStatus.Confirmed, RegistrationPhase.Open, true, false, false)]
    public void BR09_A_paid_registration_is_confirmed_until_the_last_day(RegistrationStatus status, RegistrationPhase phase, bool isPaid, bool hasOverdue, bool may) =>
        Assert.Equal(may, RegistrationRule.MayConfirm(status, phase, isPaid, hasOverdue));

    [Fact]
    public void FRSTU04_A_registration_comes_back_as_it_was()
    {
        DateTimeOffset at = new(2027, 1, 5, 9, 0, 0, TimeSpan.FromHours(6));

        Assert.Equal(RegistrationStatus.Provisional, RegistrationRule.Restored(null, null));
        Assert.Equal(RegistrationStatus.Submitted, RegistrationRule.Restored(at, null));
        Assert.Equal(RegistrationStatus.Confirmed, RegistrationRule.Restored(at, at));
    }

    [Fact]
    public void FRACA08_The_office_submits_only_for_who_could_not_do_it_before_the_last_day_to_submit()
    {
        Assert.True(RegistrationRule.IsSubmittedByOffice(Window, RegistrationPhase.PaymentOnly, null));
        Assert.True(RegistrationRule.IsSubmittedByOffice(Window, RegistrationPhase.PaymentOnly, Day(14)));
        Assert.False(RegistrationRule.IsSubmittedByOffice(Window, RegistrationPhase.PaymentOnly, Day(15)));
        Assert.False(RegistrationRule.IsSubmittedByOffice(Window, RegistrationPhase.Late, null));
        Assert.False(RegistrationRule.IsSubmittedByOffice(Window, RegistrationPhase.Closed, null));
    }

    [Theory]
    [InlineData(RegistrationStatus.Confirmed, true, "Confirmed")]
    [InlineData(RegistrationStatus.Cancelled, true, "Cancelled")]
    [InlineData(RegistrationStatus.Submitted, true, "Unregistered")]
    [InlineData(null, true, "Unregistered")]
    [InlineData(null, false, "NotOpened")]
    [InlineData(RegistrationStatus.Submitted, false, "Submitted")]
    public void FRACA09_Who_is_not_confirmed_after_the_last_day_is_unregistered(RegistrationStatus? status, bool isClosed, string state) =>
        Assert.Equal(state, RegistrationRule.StateOf(status, isClosed));
}
