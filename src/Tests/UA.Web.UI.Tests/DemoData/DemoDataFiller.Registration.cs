using System.Globalization;
using System.Text;
using UA.Facade.DTO.Academics;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Finance;
using UA.Facade.Interface.Academics;
using UA.Facade.Interface.Finance;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Web.UI.Tests.DemoData;

/// <summary>The registration of the present semester with its dues and payments (FR-ACA-08, FR-ACA-09, FR-FIN-03, FR-FIN-05, FR-FIN-14).</summary>
internal sealed partial class DemoDataFiller
{
    /// <summary>Did not submit at all, and submitted but never paid: both are in the list of unregistered students.</summary>
    private static readonly string[] NeverSubmitted = ["Shuvo Mondal"];
    private static readonly string[] NeverPaid = ["Fariha Zaman"];

    /// <summary>Submitted after the first five days, with the late fine.</summary>
    private static readonly string[] Late = ["Maliha Chowdhury", "Mehedi Hasan Rifat"];

    private readonly DemoClock _clock = new();

    /// <summary>
    /// The registration of this semester is over when its days have passed, so it is written as the history that a running system would have: every
    /// step on its own day. While the days are still to come or running, the job of the site opens the registrations, and nothing is added here.
    /// </summary>
    private async Task AddRegistrationsAsync()
    {
        var registrar = await AsAsync(DemoPeople.Registrar);
        var page = await GetAsync<IRegistrationService, RegistrationPageDto>(registrar, s => s.SearchAsync(new RegistrationSearchRequest(null), _cancellation));
        if (page.Window is not { Phase: "Closed" } window || page.Counts.Keys.Any(state => state != "Unregistered") || page.Registrations.Items.Any(r => r.Id is not null))
            return;

        var accountant = await AsAsync(AccountantName);
        var year = await FirstBatchYearAsync();
        var students = new Dictionary<DemoStudent, Actor>();
        foreach (var student in DemoStudents.All)
        {
            var account = await RequireAccountAsync(student.IdIn(year));
            students.Add(student, new Actor { UserId = account.Id, HeldRoles = [new HeldRole(Roles.Student)] });
        }

        try
        {
            _clock.Set(window.OpenFrom, 6);
            var opened = await GetAsync<IRegistrationOpeningService, RegistrationOpeningResult?>(null, s => s.RunAsync(true, _cancellation));
            if (opened is { Problems.Count: > 0 })
                throw new InvalidOperationException(string.Join(" ", opened.Problems));

            var no = 0;
            foreach (var (student, actor) in students)
            {
                no++;
                if (NeverSubmitted.Contains(student.Name))
                    continue;
                _clock.Set(Late.Contains(student.Name) ? window.LateFrom.AddDays(no % 3) : window.OpenFrom.AddDays(no % 4), 10 + no % 8);
                var mine = await GetAsync<IMyRegistrationService, MyRegistrationDto?>(actor, s => s.GetAsync(_cancellation));
                if (mine?.State != "Provisional")
                    continue; // not Active, so without a registration
                await RunAsync<IMyRegistrationService>(actor, s => s.SubmitAsync(mine.LateFine, _cancellation));
                if (NeverPaid.Contains(student.Name))
                    continue;
                if (no % 3 == 0)
                    await PayOnlineAsync(actor);
                else
                    await PayAtBankAsync(accountant, student.IdIn(year), no);
            }
        }
        finally
        {
            _clock.Reset();
        }
    }

    /// <summary>The statement of the gateway: one payment is not in it yet, and one line names money that no student has (FR-FIN-13).</summary>
    private async Task AddSettlementAsync()
    {
        var accountant = await AsAsync(AccountantName);
        var period = new ReconciliationRequest(_today.AddDays(-300), _today);
        var rows = (await GetAsync<IReconciliationService, ReconciliationReportDto>(accountant, s => s.GetAsync(period, _cancellation))).Rows;
        if (rows.Count < 2 || rows.Any(r => r.Settled is not null))
            return;
        List<string> lines = ["Transaction ID,Settled on,Amount,Line reference"];
        lines.AddRange(rows.Skip(1).Select((r, i) => string.Create(CultureInfo.InvariantCulture, $"{r.TransactionId},{r.PaidOn!.Value.AddDays(2):yyyy-MM-dd},{r.Recorded:0.00},{i + 1}")));
        lines.Add(string.Create(CultureInfo.InvariantCulture, $"TEST0000000000000042,{rows[^1].PaidOn!.Value.AddDays(2):yyyy-MM-dd},1500.00,{lines.Count}"));
        await GetAsync<IReconciliationService, SettlementImportDto>(accountant, s => s.ImportAsync(
            new FileUpload("test-gateway-settlement.csv", Encoding.UTF8.GetBytes(string.Join('\n', lines))), _cancellation));
    }

    private async Task PayAtBankAsync(Actor accountant, string studentId, int no)
    {
        var ledger = await GetAsync<ILedgerService, LedgerDto>(accountant, s => s.GetAsync(studentId, _cancellation));
        var today = DateOnly.FromDateTime(_clock.Now.DateTime);
        await RunAsync<ILedgerService>(accountant, s => s.RecordDepositAsync(new BankDepositRequest(studentId, ledger.RowVersion,
            string.Create(CultureInfo.InvariantCulture, $"BB-{today:yyMMdd}-{no:000}"), ledger.OpenDues.Sum(d => d.ToPay), today, [.. ledger.OpenDues.Select(d => d.Id)]), _cancellation));
    }

    /// <summary>Through the test gateway of development, which answers at once.</summary>
    private async Task PayOnlineAsync(Actor student)
    {
        var ledger = (await GetAsync<IMyFeesService, LedgerDto?>(student, s => s.GetAsync(_cancellation)))!;
        List<int> dues = [.. ledger.OpenDues.Select(d => d.Id)];
        var plan = await GetAsync<IOnlinePaymentService, OnlinePaymentPlanDto>(student, s => s.PlanAsync(dues, _cancellation));
        var page = await GetAsync<IOnlinePaymentService, string>(student, s => s.StartAsync(dues, plan.Total, _cancellation));
        await RunAsync<ITestGatewayService>(null, s => s.SettleAsync(page[(page.LastIndexOf('/') + 1)..], "Paid", _cancellation));
    }

    /// <summary>The time of this computer, except while a step writes what happened on an earlier day.</summary>
    private sealed class DemoClock : IClock
    {
        private readonly DhakaClock _real = new();
        private DateTimeOffset? _set;

        public DateTimeOffset Now => _set ?? _real.Now;

        public DateOnly Today => DateOnly.FromDateTime(Now.DateTime);

        public void Set(DateOnly day, int hour) => _set = new DateTimeOffset(day.ToDateTime(new TimeOnly(hour, 15)), TimeSpan.FromHours(6));

        public void Reset() => _set = null;
    }
}
