using UA.Entities.Academics.Enums;
using UA.Entities.Finance;
using UA.Entities.Finance.Enums;
using UA.Facade.Rules.Finance;

namespace UA.Facade.Tests.Rules.Finance;

public class FinanceRuleTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 10, 9, 0, 0, TimeSpan.FromHours(6));

    private static Due NewDue(int id, decimal amount, int day = 20) => new() { Id = id, Amount = amount, DueDate = new DateOnly(2027, 1, day) };

    [Fact]
    public void BR39_A_due_is_overdue_from_the_day_after_its_due_date()
    {
        var day = new DateOnly(2027, 1, 20);

        Assert.False(DueRule.IsOverdue(DueStatus.Open, day, day));
        Assert.True(DueRule.IsOverdue(DueStatus.Open, day, day.AddDays(1)));
        Assert.False(DueRule.IsOverdue(DueStatus.Settled, day, day.AddDays(1)));
        Assert.False(DueRule.IsOverdue(DueStatus.Cancelled, day, day.AddDays(1)));
    }

    [Fact]
    public void BR39_What_is_to_pay_leaves_out_released_money_and_revoked_free_studentships()
    {
        var due = NewDue(1, 5000);
        due.Waivers.Add(new Waiver { Amount = 1000 });
        due.Waivers.Add(new Waiver { Amount = 2500, RevokedAt = Now });
        due.Allocations.Add(new PaymentAllocation { Amount = 1500 });
        due.Allocations.Add(new PaymentAllocation { Amount = 4000, ReleasedAt = Now });

        Assert.Equal(2500, DueRule.ToPay(due));
        due.Status = DueStatus.Cancelled;
        Assert.Equal(0, DueRule.ToPay(due));
    }

    [Theory]
    [InlineData(WaiverShare.Full, 4000, 4000)]
    [InlineData(WaiverShare.Half, 4000, 2000)]
    [InlineData(WaiverShare.Half, 0.01, 0.01)]
    [InlineData(WaiverShare.Half, 4001.01, 2000.51)] // 2000.505
    public void BR40_A_free_studentship_takes_off_the_full_or_half_fee(WaiverShare share, double fee, double reduction) =>
        Assert.Equal((decimal)reduction, DueRule.Reduction(share, (decimal)fee));

    [Fact]
    public void BR39_A_payment_settles_whole_dues_the_earliest_first()
    {
        Due[] dues = [NewDue(1, 3000, 25), NewDue(2, 4000, 15), NewDue(3, 500, 25), new() { Id = 4, Amount = 100, Status = DueStatus.Settled }];

        Assert.Equal([(2, 4000m), (3, 500m)], PaymentRule.Settle(5000, dues).Select(s => (s.Due.Id, s.Amount))); // 1000 is left, too little for 3000
        Assert.Equal([(2, 4000m), (1, 3000m), (3, 500m)], PaymentRule.Settle(7500, dues).Select(s => (s.Due.Id, s.Amount)));
        Assert.Empty(PaymentRule.Settle(499.99m, dues));
    }

    [Fact]
    public void FRFIN08_The_rest_of_a_payment_is_a_credit_and_goes_back_once()
    {
        var payment = new Payment { Amount = 5000, Channel = PaymentChannel.BankBooth };
        payment.Allocations.Add(new PaymentAllocation { Amount = 3000 });
        payment.Allocations.Add(new PaymentAllocation { Amount = 900, ReleasedAt = Now });
        payment.Refunds.Add(new Refund { Amount = 500, Status = RefundStatus.RefundPending });
        payment.Refunds.Add(new Refund { Amount = 700, Status = RefundStatus.Cancelled });

        Assert.Equal(1500, PaymentRule.Credit(payment));
        Assert.Null(PaymentRule.FindRefundProblem(payment, 1500));
        Assert.Contains("more than the credit", PaymentRule.FindRefundProblem(payment, 1500.01m), StringComparison.Ordinal);
        Assert.Contains("more than 0", PaymentRule.FindRefundProblem(payment, 0), StringComparison.Ordinal);
        payment.ReversedAt = Now;
        Assert.Equal(0, PaymentRule.Credit(payment));
        Assert.Contains("is reversed", PaymentRule.FindRefundProblem(payment, 1), StringComparison.Ordinal);
    }

    [Fact]
    public void BR42_Only_a_bank_entry_without_a_refund_is_reversed_and_only_once()
    {
        var payment = new Payment { Amount = 5000, Channel = PaymentChannel.BankBooth };

        Assert.Null(PaymentRule.FindReversalProblem(payment));
        payment.Refunds.Add(new Refund { Amount = 1, Status = RefundStatus.Cancelled });
        Assert.Null(PaymentRule.FindReversalProblem(payment));
        payment.Refunds.Add(new Refund { Amount = 1, Status = RefundStatus.Refunded });
        Assert.Contains("was refunded", PaymentRule.FindReversalProblem(payment), StringComparison.Ordinal);
        Assert.Contains("reversed already", PaymentRule.FindReversalProblem(new Payment { Channel = PaymentChannel.BankBooth, ReversedAt = Now }), StringComparison.Ordinal);
        Assert.Contains("did arrive", PaymentRule.FindReversalProblem(new Payment { Channel = PaymentChannel.Online }), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(2026, 2027, 1, 1)] // the batch of 2026 has no own rate
    [InlineData(2027, 2027, 1, 2)]
    [InlineData(2028, 2027, 1, 2)] // holds for later batches
    [InlineData(2025, 2027, 7, 3)] // the newer date of the first batch
    [InlineData(2025, 2027, 1, 1)]
    public void BR37_The_latest_rate_of_the_batch_is_charged(int admissionYear, int year, int month, int rate)
    {
        FeeRate[] rates = [Rate(1, 2000, 2000, 1), Rate(2, 2027, 2027, 1), Rate(3, 2000, 2027, 7), Rate(4, 2000, 2028, 1), Rate(5, 2027, 2027, 1, isCurrent: false)];

        Assert.Equal([rate], FeeRateRule.InEffect(rates, admissionYear, new DateOnly(year, month, 1)).Select(r => r.Id));
    }

    [Fact]
    public void BR37_An_examination_fee_has_one_rate_per_type_of_course_or_one_for_all()
    {
        FeeRate[] rates = [Rate(1, 2000, 2027, 1, CourseType.Sessional), Rate(2, 2000, 2027, 1, CourseType.Theory), Rate(3, 2000, 2026, 1)];

        Assert.Equal([2, 1], FeeRateRule.InEffect(rates, 2026, new DateOnly(2027, 1, 1)).Select(r => r.Id));
        Assert.Empty(FeeRateRule.InEffect(rates, 1999, new DateOnly(2027, 1, 1)));
        Assert.Null(FeeRateRule.FindMixProblem(rates[..2], CourseType.VivaVoce));
        Assert.NotNull(FeeRateRule.FindMixProblem(rates[..2], null));
        Assert.NotNull(FeeRateRule.FindMixProblem(rates[2..], CourseType.Theory));
        Assert.Null(FeeRateRule.FindMixProblem(rates[2..], null));
    }

    [Theory]
    [InlineData(2027, 7, false, true)]
    [InlineData(2027, 1, false, false)]
    [InlineData(2027, 1, true, true)] // a provisional rate of the running semester
    [InlineData(2026, 7, true, false)]
    public void SR03_A_rate_starts_with_a_semester_that_has_not_started(int year, int month, bool isProvisional, bool may) =>
        Assert.Equal(may, FeeRateRule.FindStartProblem(new DateOnly(year, month, 1), new DateOnly(2027, 1, 10), isProvisional) is null);

    [Theory]
    [InlineData(GatewayPaymentStatus.Pending, 500.0, GatewayPaymentStatus.Successful)]
    [InlineData(GatewayPaymentStatus.Pending, 499.99, GatewayPaymentStatus.Mismatch)]
    [InlineData(GatewayPaymentStatus.Pending, null, GatewayPaymentStatus.Failed)]
    [InlineData(GatewayPaymentStatus.Failed, 500.0, GatewayPaymentStatus.Successful)] // a late success wins
    [InlineData(GatewayPaymentStatus.Failed, null, null)]
    [InlineData(GatewayPaymentStatus.Unconfirmed, 500.0, GatewayPaymentStatus.Successful)]
    [InlineData(GatewayPaymentStatus.Successful, null, null)]
    [InlineData(GatewayPaymentStatus.Successful, 500.0, null)]
    [InlineData(GatewayPaymentStatus.Mismatch, 500.0, null)]
    public void FRFIN05_An_answer_of_the_gateway_counts_once(GatewayPaymentStatus current, double? received, GatewayPaymentStatus? next) =>
        Assert.Equal(next, GatewayRule.Decide(current, 500, (decimal?)received));

    [Fact]
    public void NFRINT03_The_gateway_is_asked_every_10_minutes_for_24_hours()
    {
        Assert.Equal(Now.AddMinutes(40), GatewayRule.NextCheck(Now, Now.AddMinutes(30)));
        Assert.Equal(Now.AddMinutes(30).AddDays(1), GatewayRule.NextCheck(Now, Now.AddMinutes(20).AddDays(1)));
        Assert.Null(GatewayRule.NextCheck(Now, Now.AddMinutes(21).AddDays(1)));
    }

    [Theory]
    [InlineData(500.0, 500.0, "Same amount")]
    [InlineData(490.0, 500.0, "Other amount")]
    [InlineData(null, 500.0, "Not settled")]
    [InlineData(500.0, null, "Not recorded")]
    public void FRFIN13_The_settlement_is_compared_with_the_ledger(double? settled, double? recorded, string result) =>
        Assert.Equal(result, GatewayRule.Compare((decimal?)settled, (decimal?)recorded));

    private static FeeRate Rate(int id, short fromYear, int year, int month, CourseType? type = null, bool isCurrent = true) =>
        new() { Id = id, FromAdmissionYear = fromYear, EffectiveFrom = new DateOnly(year, month, 1), CourseType = type, IsCurrent = isCurrent, Amount = 100 * id };
}
