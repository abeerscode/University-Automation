using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UA.Entities.Administration;
using UA.Entities.Finance;
using UA.Entities.Finance.Enums;
using UA.Facade.DTO.Finance;
using UA.Facade.Implementation.Common;
using UA.Facade.Implementation.Finance;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Integration;
using UA.Facade.Tests.Fakes;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using static UA.Facade.Tests.Fakes.Campus;

namespace UA.Facade.Tests.Services.Finance;

/// <summary>FR-FIN-05, FR-FIN-13, FR-FIN-17, NFR-INT-01 to NFR-INT-06: online payment, its callbacks, the later questions, and what the Accountant ends.</summary>
public class OnlinePaymentTests
{
    private readonly Campus _campus = new();
    private readonly FakeUser _user = new(NusratUser);
    private readonly List<GatewayPayment> _attempts = [];
    private readonly List<GatewayCallback> _callbacks = [];
    private readonly List<GatewaySettlementLine> _settlements = [];
    private readonly List<SecurityIncident> _incidents = [];
    private readonly IPaymentGateway _gateway = Substitute.For<IPaymentGateway>();
    private readonly OnlinePaymentService _online;
    private readonly GatewayMessageService _messages;
    private readonly ReconciliationService _reconciliation;

    public OnlinePaymentTests()
    {
        _campus.Allow(Permissions.GatewayReconcile, Permissions.FinanceReportView);
        _gateway.IsAvailable.Returns(true);
        _gateway.Code.Returns("Fake");
        _gateway.FindServiceCharge(Arg.Any<decimal>()).Returns(call => call.Arg<decimal>() / 100);
        _gateway.StartAsync(Arg.Any<string>(), Arg.Any<decimal>(), Arg.Any<decimal>(), Arg.Any<CancellationToken>()).Returns(call => "https://gateway.example/" + call.ArgAt<string>(0));
        var number = 0;
        var random = Substitute.For<IVerificationTokenGenerator>();
        random.CreateLinkToken().Returns(_ => (++number).ToString("00000000000000000000", System.Globalization.CultureInfo.InvariantCulture) + "more-of-the-token");

        var attempts = _attempts.AsRepository();
        var book = new GatewayAttempts(_campus.Payments.AsRepository(), _campus.Ledger, _campus.Registration, _campus.Clock);
        _online = new OnlinePaymentService(_campus.Accounts.AsRepository(), attempts, _campus.Payments.AsRepository(), _campus.Receipts.AsRepository(), _gateway, random, _user, _campus.Clock, _campus.UnitOfWork);
        _messages = new GatewayMessageService(attempts, _callbacks.AsRepository(), _incidents.AsRepository(), book, _gateway, [], new AuditContext { SourceAddress = "203.0.113.7" }, _campus.Clock, _campus.UnitOfWork);
        _reconciliation = new ReconciliationService(attempts, _campus.Accounts.AsRepository(), _settlements.AsRepository(), _campus.Payments.AsRepository(), _campus.Receipts.AsRepository(),
            new List<ImportBatch>().AsRepository(), _campus.Ledger, book, _gateway, Substitute.For<IDocumentService>(), Substitute.For<IImportFileReader>(), Substitute.For<IExportFileWriter>(), null!,
            _campus.Access, new FakeUser(77), _campus.Clock, _campus.UnitOfWork);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private async Task<GatewayPayment> StartAsync(params Due[] dues)
    {
        List<int> ids = [.. dues.Select(d => d.Id)];
        await _online.StartAsync(ids, (await _online.PlanAsync(ids, Token)).Total, Token);
        var attempt = _attempts[^1];
        attempt.CreatedAt = _campus.Clock.Now;
        return attempt;
    }

    private Task<CallbackResult> AnswerAsync(string orderNo, GatewayAnswer answer, bool isVerified = true)
    {
        _gateway.ReadCallback("payload", "signature").Returns(new GatewayMessage(isVerified, orderNo, answer, "safe"));
        return _messages.ReceiveAsync("fake", "payload", "signature", Token);
    }

    private static GatewayAnswer Paid(decimal amount, string transaction = "TX-1") => new(GatewayOutcome.Paid, transaction, amount);

    [Fact]
    public async Task FRFIN17_The_charge_is_shown_before_and_the_total_must_be_the_one_that_was_shown()
    {
        var due = await _campus.ChargeAsync(Nusrat);
        var plan = await _online.PlanAsync([due.Id], Token);
        Assert.Equal((RetakeFee, 8m, RetakeFee + 8, false), (plan.Amount, plan.ServiceCharge, plan.Total, plan.Waiting));

        await Assert.ThrowsAsync<BusinessRuleException>(() => _online.StartAsync([due.Id], 1, Token));
        Assert.Empty(_attempts);
        var address = await _online.StartAsync([due.Id], plan.Total, Token);

        Assert.EndsWith(_attempts[0].OrderNo, address, StringComparison.Ordinal);
        Assert.Equal((GatewayPaymentStatus.Pending, _campus.Clock.Now.AddMinutes(30)), (_attempts[0].Status, _attempts[0].NextCheckAt));
        Assert.True((await _online.PlanAsync([due.Id], Token)).Waiting);
        Assert.Equal(DueStatus.Open, due.Status); // only the gateway says that it is paid
    }

    [Fact]
    public async Task SR04_A_student_pays_only_the_own_open_dues_and_sees_only_the_own_payment()
    {
        var (own, other) = (await _campus.ChargeAsync(Nusrat), await _campus.ChargeAsync(Rafid));

        await Assert.ThrowsAsync<BusinessRuleException>(() => _online.PlanAsync([other.Id], Token));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _online.PlanAsync([own.Id, other.Id], Token));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _online.PlanAsync([], Token));
        var attempt = await StartAsync(own);
        attempt.LedgerAccount = _campus.Account(Nusrat);
        Assert.Equal("Pending", (await _online.GetAsync(attempt.OrderNo, Token)).Status);
        _user.UserId = RafidUser;
        await Assert.ThrowsAsync<NotFoundException>(() => _online.GetAsync(attempt.OrderNo, Token));
    }

    [Fact]
    public async Task NFRINT04_When_the_gateway_does_not_answer_nothing_is_paid()
    {
        var due = await _campus.ChargeAsync(Nusrat);
        _gateway.StartAsync(Arg.Any<string>(), Arg.Any<decimal>(), Arg.Any<decimal>(), Arg.Any<CancellationToken>()).ThrowsAsync(new GatewayUnavailableException("Down"));

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() => StartAsync(due));

        Assert.Equal("NFR-INT-04", error.RuleId);
        Assert.Equal((GatewayPaymentStatus.Failed, null), (_attempts[0].Status, _attempts[0].NextCheckAt));
        _gateway.IsAvailable.Returns(false);
        await Assert.ThrowsAsync<BusinessRuleException>(() => _online.PlanAsync([due.Id], Token));
    }

    [Fact]
    public async Task NFRINT02_A_repeated_message_pays_once()
    {
        var due = await _campus.ChargeAsync(Nusrat);
        var attempt = await StartAsync(due);

        Assert.Equal(CallbackResult.Accepted, await AnswerAsync(attempt.OrderNo, Paid(RetakeFee)));
        Assert.Equal(CallbackResult.Accepted, await AnswerAsync(attempt.OrderNo, Paid(RetakeFee)));
        await AnswerAsync(attempt.OrderNo, new GatewayAnswer(GatewayOutcome.Failed));

        Assert.Equal((GatewayPaymentStatus.Successful, DueStatus.Settled), (attempt.Status, due.Status));
        Assert.Single(_campus.Payments);
        Assert.Single(_campus.Receipts);
        Assert.Equal([GatewayCallbackOutcome.Applied, GatewayCallbackOutcome.Repeated, GatewayCallbackOutcome.Repeated], _callbacks.Select(c => c.Outcome));
    }

    [Fact]
    public async Task NFRINT01_A_message_without_a_valid_signature_changes_nothing_and_is_one_incident()
    {
        var due = await _campus.ChargeAsync(Nusrat);
        var attempt = await StartAsync(due);

        Assert.Equal(CallbackResult.Rejected, await AnswerAsync(attempt.OrderNo, Paid(RetakeFee), isVerified: false));
        await AnswerAsync(attempt.OrderNo, Paid(RetakeFee), isVerified: false);

        Assert.Equal((GatewayPaymentStatus.Pending, DueStatus.Open), (attempt.Status, due.Status));
        Assert.Equal("203.0.113.7", Assert.Single(_incidents).SourceAddress);
        Assert.Equal(CallbackResult.Unknown, await AnswerAsync("UAS-NOT-HERE", Paid(1)));
        Assert.Equal(CallbackResult.Unknown, await _messages.ReceiveAsync("bkash", "payload", "signature", Token));
    }

    [Fact]
    public async Task NFRINT01_A_transaction_pays_only_one_payment()
    {
        var first = await StartAsync(await _campus.ChargeAsync(Nusrat));
        var second = await StartAsync(await _campus.ChargeAsync(Nusrat));
        await AnswerAsync(first.OrderNo, Paid(RetakeFee));

        Assert.Equal(CallbackResult.Rejected, await AnswerAsync(second.OrderNo, Paid(RetakeFee)));
        Assert.Equal(GatewayPaymentStatus.Pending, second.Status);
        Assert.Single(_campus.Payments);
    }

    [Fact]
    public async Task NFRINT05_Another_amount_settles_nothing_until_the_Accountant_records_it()
    {
        var due = await _campus.ChargeAsync(Nusrat);
        var attempt = await StartAsync(due);
        await AnswerAsync(attempt.OrderNo, Paid(700));
        Assert.Equal((GatewayPaymentStatus.Mismatch, DueStatus.Open), (attempt.Status, due.Status));
        Assert.Empty(_campus.Payments);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _reconciliation.EndAttemptAsync(attempt.Id, "", "Asked", Token)); // money did arrive
        await Assert.ThrowsAsync<BusinessRuleException>(() => RecordAsync(attempt, null, "Asked", due.Id)); // 700 does not pay 800
        await Assert.ThrowsAsync<BusinessRuleException>(() => RecordAsync(attempt, null, " "));
        await RecordAsync(attempt, null, "Asked the gateway");

        Assert.Equal((RetakeFee - 700, 77), (_campus.Balance(Nusrat), attempt.ResolvedBy));
        await Assert.ThrowsAsync<BusinessRuleException>(() => RecordAsync(attempt, null, "Again"));
    }

    [Fact]
    public async Task FRFIN05_A_due_that_was_paid_in_the_meantime_leaves_a_credit()
    {
        var due = await _campus.ChargeAsync(Nusrat);
        var attempt = await StartAsync(due);
        await _campus.PayAsync(Nusrat, RetakeFee, due);

        await AnswerAsync(attempt.OrderNo, Paid(RetakeFee));

        Assert.Equal(-RetakeFee, _campus.Balance(Nusrat));
        Assert.Single(due.Allocations);
    }

    [Fact]
    public async Task NFRINT03_The_job_asks_after_30_minutes_and_gives_up_after_a_day()
    {
        var attempt = await StartAsync(await _campus.ChargeAsync(Nusrat));
        Assert.Empty(await _messages.FindDueAsync(Token));
        _campus.Clock.Now = _campus.Clock.Now.AddMinutes(30);
        Assert.Equal([attempt.Id], await _messages.FindDueAsync(Token));

        _gateway.AskAsync(attempt.OrderNo, Arg.Any<CancellationToken>()).ThrowsAsync(new GatewayUnavailableException("Down"));
        await _messages.CheckAsync(attempt.Id, Token);
        Assert.Equal((GatewayPaymentStatus.Pending, _campus.Clock.Now.AddMinutes(10)), (attempt.Status, attempt.NextCheckAt));

        _campus.Clock.Now = attempt.CreatedAt.AddHours(25);
        await _messages.CheckAsync(attempt.Id, Token);
        Assert.Equal((GatewayPaymentStatus.Unconfirmed, null), (attempt.Status, attempt.NextCheckAt));
    }

    [Fact]
    public async Task NFRINT03_A_lost_message_is_made_up_for_by_the_answer_to_the_job()
    {
        var due = await _campus.ChargeAsync(Nusrat);
        var attempt = await StartAsync(due);
        _gateway.AskAsync(attempt.OrderNo, Arg.Any<CancellationToken>()).Returns(Paid(RetakeFee));

        await _messages.CheckAsync(attempt.Id, Token);
        await _messages.CheckAsync(attempt.Id, Token);

        Assert.Equal((GatewayPaymentStatus.Successful, DueStatus.Settled), (attempt.Status, due.Status));
        Assert.Single(_campus.Payments);
    }

    [Fact]
    public async Task FRFIN13_An_unconfirmed_payment_is_recorded_only_with_money_of_a_settlement()
    {
        var due = await _campus.ChargeAsync(Nusrat);
        var attempt = await StartAsync(due);
        attempt.Status = GatewayPaymentStatus.Unconfirmed;

        await Assert.ThrowsAsync<BusinessRuleException>(() => RecordAsync(attempt, "TX-5", "Asked", due.Id));
        _settlements.Add(new GatewaySettlementLine { Id = 1, Gateway = PaymentGateway.Fake, TransactionId = "TX-5", SettledOn = new(2027, 1, 4), Amount = RetakeFee });
        await RecordAsync(attempt, " TX-5 ", "Asked", due.Id);

        Assert.Equal((DueStatus.Settled, new DateOnly(2027, 1, 4), "TX-5"), (due.Status, Assert.Single(_campus.Payments).PaidOn, attempt.TransactionId));
    }

    [Fact]
    public async Task FRFIN13_The_report_puts_settlements_and_payments_side_by_side()
    {
        var attempt = await StartAsync(await _campus.ChargeAsync(Nusrat));
        await AnswerAsync(attempt.OrderNo, Paid(RetakeFee));
        await AnswerAsync((await StartAsync(await _campus.ChargeAsync(Nusrat))).OrderNo, Paid(RetakeFee, "TX-2"));
        _settlements.Add(new GatewaySettlementLine { Id = 1, Gateway = PaymentGateway.Fake, TransactionId = "TX-1", SettledOn = new(2027, 1, 20), Amount = RetakeFee });
        _settlements.Add(new GatewaySettlementLine { Id = 2, Gateway = PaymentGateway.Fake, TransactionId = "TX-9", SettledOn = new(2027, 1, 3), Amount = 50 });

        var report = await _reconciliation.GetAsync(new ReconciliationRequest(new(2027, 1, 1), new(2027, 1, 10)), Token);

        Assert.Equal([("TX-2", "Not settled"), ("TX-9", "Not recorded"), ("TX-1", "Same amount")], report.Rows.Select(r => (r.TransactionId, r.State)).OrderBy(r => r.State == "Same amount").ThenBy(r => r.TransactionId));
        Assert.Equal(2, report.Differences);
    }

    [Fact]
    public async Task SR04_Only_the_Accountant_ends_an_open_payment()
    {
        var attempt = await StartAsync(await _campus.ChargeAsync(Nusrat));
        attempt.Status = GatewayPaymentStatus.Unconfirmed;
        await Assert.ThrowsAsync<ConcurrencyException>(() => _reconciliation.EndAttemptAsync(attempt.Id, "AAAA", "Asked", Token));
        await _reconciliation.EndAttemptAsync(attempt.Id, "", "The gateway has no money for it", Token);
        Assert.NotNull(attempt.ResolvedAt);

        _campus.Allow(Permissions.FinanceReportView);
        await Assert.ThrowsAsync<AccessDeniedException>(() => _reconciliation.EndAttemptAsync(attempt.Id, "", "x", Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => RecordAsync(attempt, "TX-1", "x"));
        _campus.Allow();
        await Assert.ThrowsAsync<AccessDeniedException>(() => _reconciliation.GetAsync(null, Token));
    }

    private Task RecordAsync(GatewayPayment attempt, string? transactionId, string note, params int[] dues) =>
        _reconciliation.RecordAttemptAsync(new RecordAttemptRequest(attempt.Id, Convert.ToBase64String(attempt.RowVersion), transactionId, dues, note), Token);
}
