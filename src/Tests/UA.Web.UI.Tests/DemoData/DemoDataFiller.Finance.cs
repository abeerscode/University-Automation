using System.Globalization;
using UA.Facade.DTO.Academics;
using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Finance;
using UA.Facade.Interface.Academics;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Finance;
using UA.Framework.Common;
using UA.Framework.Constants;

namespace UA.Web.UI.Tests.DemoData;

/// <summary>Fees, deposits, free-studentships and a refund (FR-FIN-01, FR-FIN-06 to FR-FIN-12, FR-FIN-15). The amounts are invented.</summary>
internal sealed partial class DemoDataFiller
{
    private const string AccountantName = "rafiqul.islam";

    /// <summary>The Syndicate sets the semester fee of each department from the next semester on; the other fees stay provisional.</summary>
    private async Task AddFeesAsync()
    {
        var (accountant, registrar) = (await AsAsync(AccountantName), await AsAsync(DemoPeople.Registrar));
        var next = await NextTermAsync();
        string? referenceNo = null;
        foreach (var (department, amount) in new[] { ("CSE", 2500m), ("BBA", 2200m), ("CIVIL", 2500m), ("ENG", 1800m) })
        {
            var semester = (await GetAsync<IFeeService, FeeListDto>(accountant, s => s.ListAsync(_departments[department], _cancellation))).Fees.Single(f => f.Code == FeeTypeCodes.Semester);
            if (semester.Rates.Any(r => !r.IsProvisional))
                continue;
            referenceNo ??= await RecordDecisionAsync(registrar, ApprovingBodyCodes.Syndicate, ApprovalTypeCodes.FeeApproval,
                $"Semester fees of the four departments from {next.CalendarYear}, Semester {next.SemesterNo}");
            await RunAsync<IFeeService>(accountant, s => s.SetRateAsync(new SetFeeRateRequest(semester.FeeTypeId, _departments[department], null,
                semester.Rates.Min(r => r.FromAdmissionYear), next.CalendarYear, next.SemesterNo, amount, referenceNo), _cancellation));
        }
    }

    /// <summary>
    /// One student paid ahead, one more paid too much and gets a part back, one slip was typed for the wrong student and is taken back, and two
    /// hold a free-studentship for the next semester.
    /// </summary>
    private async Task AddPaymentsAsync()
    {
        var (accountant, registrar) = (await AsAsync(AccountantName), await AsAsync(DemoPeople.Registrar));
        var next = await NextTermAsync();
        var year = await FirstBatchYearAsync();
        string Id(string name) => DemoStudents.All.Single(s => s.Name == name).IdIn(year);

        await DepositAsync("Tahsin Rahman", 3000m, 1);
        if (await DepositAsync("Nusaiba Karim", 6500m, 2))
        {
            var referenceNo = await RecordDecisionAsync(registrar, ApprovingBodyCodes.AccountsOffice, ApprovalTypeCodes.Refund, $"Refund of money paid twice by the student {Id("Nusaiba Karim")}");
            await RunAsync<IRefundService>(accountant, async s =>
            {
                var ledger = await LedgerAsync("Nusaiba Karim");
                await s.RecordAsync(new RefundRequest(ledger.StudentId, ledger.RowVersion, ledger.Payments[0].Id, null, 4000m, "Paid twice at the bank booth", "BankTransfer",
                    "Invented account 0000 1111", referenceNo), _cancellation);
            });
        }
        if (await DepositAsync("Fardin Khan", 2200m, 3))
            await RunAsync<ILedgerService>(accountant, async s =>
            {
                var ledger = await LedgerAsync("Fardin Khan");
                await s.ReverseAsync(new ReversePaymentRequest(ledger.StudentId, ledger.RowVersion, ledger.Payments[0].Id, "The slip belongs to another student", null), _cancellation);
            });
        await WaiveAsync("Mong Sing Marma", "Full", "Full free-studentship on merit and need");
        await WaiveAsync("Anika Tabassum", "Half", "Half free-studentship for the second place in the admission test");

        Task<LedgerDto> LedgerAsync(string name) => GetAsync<ILedgerService, LedgerDto>(accountant, s => s.GetAsync(Id(name), _cancellation));

        async Task<bool> DepositAsync(string name, decimal amount, int slip)
        {
            var ledger = await LedgerAsync(name);
            if (ledger.Payments.Count > 0)
                return false;
            await RunAsync<ILedgerService>(accountant, s => s.RecordDepositAsync(new BankDepositRequest(ledger.StudentId, ledger.RowVersion,
                string.Create(CultureInfo.InvariantCulture, $"BB-{_today:yyMMdd}-{slip:000}"), amount, _today, []), _cancellation));
            return true;
        }

        async Task WaiveAsync(string name, string share, string subject)
        {
            var ledger = await LedgerAsync(name);
            if (ledger.Waivers.Count > 0)
                return;
            var referenceNo = await RecordDecisionAsync(registrar, ApprovingBodyCodes.Syndicate, ApprovalTypeCodes.FreeStudentship, subject);
            await RunAsync<IWaiverService>(accountant, s => s.RecordAsync(new WaiverRequest(ledger.StudentId, ledger.RowVersion, next.Id, share, referenceNo), _cancellation));
        }
    }

    /// <summary>What two students owe from the paper books of the time before the system (IMPORT-2).</summary>
    private async Task AddOpeningBalancesAsync()
    {
        var administrator = await AsAsync(DemoPeople.Administrator);
        if ((await GetAsync<IImportService, PagedResult<ImportListItemDto>>(administrator, s => s.SearchAsync(new ImportSearchRequest("OpeningBalance"), _cancellation))).TotalCount > 0)
            return;
        var year = await FirstBatchYearAsync();
        string Id(string name) => DemoStudents.All.Single(s => s.Name == name).IdIn(year);
        var payUntil = ForFile(_today.AddDays(30));
        await ImportFileAsync(administrator, "OpeningBalance", $"""
            Student ID,Amount,Due date,What it is for
            {Id("Shuvo Mondal")},2500.00,{payUntil},Rest of the admission fees
            {Id("Labiba Noor")},1200.50,{payUntil},Laboratory and library deposit
            """);
    }

    private async Task<OfferingTermDto> NextTermAsync() =>
        (await GetAsync<IOfferingService, IReadOnlyList<OfferingTermDto>>(await AsAsync(DemoPeople.CoordinatorOf("CSE")), s => s.GetTermsAsync(_cancellation)))
        .OrderBy(t => t.CalendarYear).ThenBy(t => t.SemesterNo).Last();

    private async Task<int> FirstBatchYearAsync() =>
        (await AllAsync<IBatchService, BatchListItemDto>(await AsAsync(DemoPeople.Registrar), (s, page) => s.SearchAsync(new BatchSearchRequest(null, null, page), _cancellation)))
        .Min(b => b.AdmissionYear);
}
