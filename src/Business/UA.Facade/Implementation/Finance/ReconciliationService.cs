using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Finance;
using UA.Entities.Finance.Enums;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Finance;
using UA.Facade.Implementation.Common;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Finance;
using UA.Facade.Interface.Integration;
using UA.Facade.Rules.Administration;
using UA.Facade.Rules.Common;
using UA.Facade.Rules.Finance;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Finance;

/// <summary>FR-FIN-13, NFR-INT-05: compares by gateway and transaction, and lets the Accountant end what the gateway left open.</summary>
internal sealed class ReconciliationService(
    IRepository<GatewayPayment> attempts, IRepository<LedgerAccount> accounts, IRepository<GatewaySettlementLine> settlements, IRepository<Payment> payments, IRepository<Receipt> receipts,
    IRepository<ImportBatch> imports, LedgerBook book, GatewayAttempts online, IPaymentGateway gateway, IDocumentService documents, IImportFileReader reader, IExportFileWriter writer, Exporter exporter,
    IAccessService access, ICurrentUser currentUser, AuditContext auditContext, IClock clock, IUnitOfWork unitOfWork) : IReconciliationService
{
    private const string RuleId = "FR-FIN-13";
    private const int MaxRows = 5_000;
    private const int ShownCandidates = 50;
    private const string Finished = "This payment is finished already. Open the reconciliation again.";

    private static readonly ImportColumn[] Columns =
    [
        new("Transaction ID", "The number of the gateway for the payment.", "TEST0012345678901234"),
        new("Settled on", "Year-month-day.", "2027-01-15"),
        new("Amount", "In Taka, without the service charge. Below 0 when the gateway took money back.", "2500.00"),
        new("Line reference", "The number of the line in the statement. Leave it empty when there is none.", "77120", IsRequired: false)
    ];

    public async Task<ReconciliationReportDto> GetAsync(ReconciliationRequest? request, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.FinanceReportView, null, cancellationToken);
        var (from, to) = PeriodOf(request);
        var open = await attempts.Query().AsNoTracking().Where(a => a.ResolvedAt == null && (a.Status == GatewayPaymentStatus.Mismatch || a.Status == GatewayPaymentStatus.Unconfirmed))
            .OrderBy(a => a.Id).Select(a => new OpenAttemptDto(a.Id, a.OrderNo, a.LedgerAccount.StudentId ?? "", a.LedgerAccount.Student!.NameEnglish, a.Status.ToString(), a.Amount,
                a.ReceivedAmount, a.TransactionId, a.CreatedAt)).ToListAsync(cancellationToken);
        return new ReconciliationReportDto(from, to, open, await FindRowsAsync(from, to, cancellationToken),
            await MayAsync(Permissions.GatewayReconcile), await MayAsync(Permissions.FinanceReportExport));

        async Task<bool> MayAsync(string permission) => (await access.FindScopeAsync(permission, cancellationToken)).IsUniversityWide;
    }

    public async Task<FileDownload> ExportAsync(ReconciliationRequest request, ExportFormat format, CancellationToken cancellationToken = default)
    {
        var report = await GetAsync(request, cancellationToken);
        await exporter.CheckAsync(Permissions.FinanceReportExport, null, format, report.Rows.Count + report.OpenAttempts.Count, cancellationToken);
        var period = $"{DateText.Show(report.From)} to {DateText.Show(report.To)}";
        return await exporter.WriteAsync(new ExportTable("Gateway reconciliation", "gateway-reconciliation", [period, exporter.ExportedOn()],
            [
                new("Transaction ID"), new("Settled on", ExportColumnKind.Date), new("Settled", ExportColumnKind.Money), new("Paid on", ExportColumnKind.Date),
                new("Recorded", ExportColumnKind.Money), new("Student ID"), new("Receipt"), new("Result")
            ],
            [
                .. report.Rows.Select(r => (IReadOnlyList<object?>)[r.TransactionId, r.SettledOn, r.Settled, r.PaidOn, r.Recorded, r.StudentId, r.ReceiptNo, r.State]),
                .. report.OpenAttempts.Select(a => (IReadOnlyList<object?>)[a.TransactionId ?? a.OrderNo, null, a.Received, DateOnly.FromDateTime(a.StartedAt.DateTime), null, a.StudentId, null, a.Status])
            ]), format, ModuleCodes.Finance, ReportCodes.GatewayReconciliation, period, hasPersonalData: true, cancellationToken);
    }

    public async Task<FileDownload> GetTemplateAsync(CancellationToken cancellationToken = default)
    {
        await RequireAsync(cancellationToken);
        return writer.Write(new ExportTable("Settlement of the gateway", "settlement", ["One row for each transaction that the gateway paid out or took back."],
            [.. Columns.Select(c => new ExportColumn(c.Heading))], []), ExportFormat.Excel);
    }

    public async Task<SettlementImportDto> ImportAsync(FileUpload file, CancellationToken cancellationToken = default)
    {
        await RequireAsync(cancellationToken);
        if (!gateway.IsAvailable)
            throw Refuse("No payment gateway is set up, so there is nothing to compare with.");
        var code = Enum.Parse<PaymentGateway>(gateway.Code);
        SettlementImportDto? result = null;
        await documents.SaveWithAsync(file, DocumentCategoryCodes.ImportFile, async document =>
        {
            var rows = ImportTable.Read(reader.Read(file.Content, document.ContentType, MaxRows + 21), Columns, MaxRows);
            List<GatewaySettlementLine> lines = [.. rows.Select((row, index) => ReadLine(row, index, code)).OfType<GatewaySettlementLine>()];
            foreach (var twice in lines.Zip(rows).GroupBy(p => (p.First.TransactionId, p.First.LineReference)).Where(g => g.Count() > 1).SelectMany(g => g.Skip(1)))
                twice.Second.Refuse("Line reference", "This line is in the file twice. Remove one of them.");
            List<SettlementProblemDto> problems = [.. rows.SelectMany(r => r.Problems).OrderBy(p => p.RowNo).Take(200).Select(p => new SettlementProblemDto(p.RowNo, p.Column ?? "", p.Value, p.Message))];

            var import = new ImportBatch
            {
                ImportType = ImportType.GatewaySettlement, SourceDocument = document, TotalRows = rows.Count, Status = problems.Count == 0 ? ImportStatus.Imported : ImportStatus.Rejected,
                ImportedAt = problems.Count == 0 ? clock.Now : null
            };
            foreach (var problem in problems)
                import.Errors.Add(new ImportError { ImportBatch = import, RowNo = problem.RowNo, ColumnName = problem.Column, RejectedValue = problem.Value, Message = problem.Message });
            await imports.AddAsync(import, cancellationToken);
            var added = 0;
            if (problems.Count == 0)
            {
                var ids = lines.Select(l => l.TransactionId).Distinct().ToList();
                var known = (await settlements.Query().AsNoTracking().Where(l => l.Gateway == code && ids.Contains(l.TransactionId)).Select(l => new { l.TransactionId, l.LineReference })
                    .ToListAsync(cancellationToken)).Select(l => (l.TransactionId, l.LineReference)).ToHashSet();
                foreach (var line in lines.Where(l => !known.Contains((l.TransactionId, l.LineReference))))
                {
                    line.ImportBatch = import;
                    await settlements.AddAsync(line, cancellationToken);
                    added++;
                }
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
            result = new SettlementImportDto(added, problems.Count == 0 ? lines.Count - added : 0, problems);
        }, cancellationToken);
        return result!;
    }

    public async Task<SettledMoneyDto> FindAttemptsAsync(string transactionId, string? text, CancellationToken cancellationToken = default)
    {
        await RequireAsync(cancellationToken);
        var (number, wanted) = (transactionId.Trim(), text?.Trim() ?? "");
        var lines = await settlements.Query().AsNoTracking().Where(l => l.TransactionId == number).ToListAsync(cancellationToken);
        if (lines.Count == 0)
            throw new NotFoundException("No imported settlement names this transaction. Choose one from the reconciliation.");
        var (amount, day, code) = (lines.Sum(l => l.Amount), lines.Min(l => l.SettledOn), lines[0].Gateway);
        if (await attempts.Query().AnyAsync(a => a.Gateway == code && a.TransactionId == number, cancellationToken))
            throw Refuse("This transaction belongs to a payment already. Open the reconciliation again.");
        var until = new DateTimeOffset(day.AddDays(1), TimeOnly.MinValue, clock.Now.Offset);
        var found = await attempts.Query().AsNoTracking().Where(a => a.Gateway == code && (a.Status == GatewayPaymentStatus.Failed || a.Status == GatewayPaymentStatus.Unconfirmed)
                && a.CreatedAt < until && !payments.Query().Any(p => p.GatewayPaymentId == a.Id)
                && (wanted == "" || a.OrderNo.Contains(wanted) || a.LedgerAccount.StudentId!.Contains(wanted) || a.LedgerAccount.Student!.NameEnglish.Contains(wanted)))
            .OrderBy(a => a.Amount == amount ? 0 : 1).ThenByDescending(a => a.Id).Take(ShownCandidates)
            .Select(a => new OpenAttemptDto(a.Id, a.OrderNo, a.LedgerAccount.StudentId ?? "", a.LedgerAccount.Student!.NameEnglish, a.Status.ToString(), a.Amount,
                a.ReceivedAmount, a.TransactionId, a.CreatedAt)).ToListAsync(cancellationToken);
        return new SettledMoneyDto(number, day, amount, found);
    }

    public async Task<AttemptDetailsDto> GetAttemptAsync(int id, CancellationToken cancellationToken = default)
    {
        await RequireAsync(cancellationToken);
        var attempt = await attempts.Query().AsNoTracking().Include(a => a.Dues).SingleOrDefaultAsync(a => a.Id == id, cancellationToken) ?? throw NotFound();
        var accountId = attempt.LedgerAccountId;
        var account = await LedgerBook.Whole(accounts.Query()).AsNoTrackingWithIdentityResolution().SingleAsync(a => a.Id == accountId, cancellationToken);
        return new AttemptDetailsDto(new OpenAttemptDto(attempt.Id, attempt.OrderNo, account.StudentId ?? "", account.Student?.NameEnglish ?? "", attempt.Status.ToString(), attempt.Amount,
                attempt.ReceivedAmount, attempt.TransactionId, attempt.CreatedAt),
            [.. account.Dues.Where(d => d.Status == DueStatus.Open).OrderBy(d => d.DueDate).ThenBy(d => d.Id).Select(d => LedgerView.ToDto(d, clock.Today))],
            [.. attempt.Dues.Select(d => d.DueId)], Convert.ToBase64String(attempt.RowVersion));
    }

    public Task RecordAttemptAsync(RecordAttemptRequest request, CancellationToken cancellationToken = default) => ResolveAsync(request.AttemptId, request.RowVersion, request.Note, async attempt =>
    {
        // A settlement also proves money for an attempt that failed, or that was ended without money before.
        var mayRecord = attempt.Status is GatewayPaymentStatus.Unconfirmed or GatewayPaymentStatus.Failed || attempt is { Status: GatewayPaymentStatus.Mismatch, ResolvedAt: null };
        if (!mayRecord || await payments.Query().AnyAsync(p => p.GatewayPaymentId == attempt.Id, cancellationToken))
            throw Refuse(Finished);
        var (amount, paidOn) = attempt.Status == GatewayPaymentStatus.Mismatch
            ? (attempt.ReceivedAmount!.Value, DateOnly.FromDateTime(attempt.CompletedAt!.Value.DateTime))
            : await ProveAsync(attempt, request.TransactionId, cancellationToken);
        var account = await book.OpenAsync(attempt.LedgerAccountId, cancellationToken);
        var dues = account.Dues.Where(d => request.DueIds.Contains(d.Id) && d.Status == DueStatus.Open).ToList();
        if (dues.Count != request.DueIds.Distinct().Count())
            throw Refuse("One of the dues is not open any more. Open the page again.");
        if (dues.Count > 0 && dues.Sum(DueRule.ToPay) != amount)
            throw Refuse("The dues must come to exactly the amount that arrived. Choose others, or none, to return the money.");
        await online.PayAsync(account, attempt, amount, dues, paidOn, cancellationToken);
    }, cancellationToken);

    public Task EndAttemptAsync(int id, string rowVersion, string note, CancellationToken cancellationToken = default) => ResolveAsync(id, rowVersion, note,
        attempt => attempt is { Status: GatewayPaymentStatus.Unconfirmed, ResolvedAt: null } ? Task.CompletedTask
            : attempt is not { Status: GatewayPaymentStatus.Mismatch, ResolvedAt: null } ? throw Refuse(Finished) : throw Refuse("Money did arrive for this payment. Record it for dues of the same amount, or without a due, to return it."), cancellationToken);

    private async Task ResolveAsync(int id, string rowVersion, string note, Func<GatewayPayment, Task> work, CancellationToken cancellationToken)
    {
        await RequireAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(note))
            throw Refuse("Say what you did, for example whom you asked at the gateway.");
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var attempt = await attempts.Query().Include(a => a.Dues).SingleOrDefaultAsync(a => a.Id == id, cancellationToken) ?? throw NotFound();
            if (Convert.ToBase64String(attempt.RowVersion) != rowVersion)
                throw new ConcurrencyException();
            await work(attempt);
            (attempt.ResolvedAt, attempt.ResolvedBy, attempt.Resolution) = (clock.Now, currentUser.UserId, note.Trim());
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }, cancellationToken);
    }

    /// <summary>Only money that the gateway paid out counts for an unconfirmed payment (FIN1, GatewayPayment).</summary>
    private async Task<(decimal Amount, DateOnly PaidOn)> ProveAsync(GatewayPayment attempt, string? transactionId, CancellationToken cancellationToken)
    {
        var number = transactionId?.Trim();
        if (string.IsNullOrEmpty(number))
            throw Refuse("Enter the transaction ID from the settlement of the gateway.");
        if (await attempts.Query().AnyAsync(a => a.Id != attempt.Id && a.Gateway == attempt.Gateway && a.TransactionId == number, cancellationToken))
            throw Refuse("This transaction belongs to another payment. Compare the number with the settlement.");
        var lines = await settlements.Query().AsNoTracking().Where(l => l.Gateway == attempt.Gateway && l.TransactionId == number).ToListAsync(cancellationToken);
        if (lines.Sum(l => l.Amount) <= 0)
            throw Refuse("No settlement of the gateway holds money for this transaction. Import the settlement first, or end the payment without money.");
        attempt.TransactionId = number;
        return (lines.Sum(l => l.Amount), lines.Min(l => l.SettledOn));
    }

    private async Task<IReadOnlyList<ReconciliationRowDto>> FindRowsAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        // A transaction of the days counts whole: its settlement or its payment may lie on another day.
        var keys = settlements.Query().Where(l => l.SettledOn >= from && l.SettledOn <= to).Select(l => l.TransactionId)
            .Union(payments.Query().Where(p => p.Channel == PaymentChannel.Online && p.PaidOn >= from && p.PaidOn <= to).Select(p => p.GatewayPayment!.TransactionId!));
        var settled = (await settlements.Query().AsNoTracking().Where(l => keys.Contains(l.TransactionId)).ToListAsync(cancellationToken)).ToLookup(l => (l.Gateway, l.TransactionId));
        var recorded = (await payments.Query().AsNoTracking().Where(p => p.Channel == PaymentChannel.Online && keys.Contains(p.GatewayPayment!.TransactionId!)).Select(p => new
        {
            p.GatewayPayment!.Gateway, TransactionId = p.GatewayPayment.TransactionId!, p.PaidOn, p.LedgerAccount.StudentId,
            Amount = p.Amount - p.Refunds.Where(r => r.Method == RefundMethod.Gateway && r.Status == RefundStatus.Refunded).Sum(r => r.Amount),
            ReceiptNo = receipts.Query().Where(r => r.PaymentId == p.Id).Select(r => r.ReceiptNo).FirstOrDefault()
        }).ToListAsync(cancellationToken)).ToDictionary(p => (p.Gateway, p.TransactionId));

        return
        [
            .. settled.Select(g => g.Key).Union(recorded.Keys).Select(key =>
            {
                var lines = settled[key].ToList();
                var payment = recorded.GetValueOrDefault(key);
                decimal? paidOut = lines.Count == 0 ? null : lines.Sum(l => l.Amount);
                return new ReconciliationRowDto(key.TransactionId, lines.Count == 0 ? null : lines.Min(l => l.SettledOn), paidOut, payment?.PaidOn, payment?.Amount, payment?.StudentId,
                    payment?.ReceiptNo, GatewayRule.Compare(paidOut, payment?.Amount));
            }).OrderBy(r => r.State == GatewayRule.SameAmount).ThenBy(r => r.SettledOn ?? r.PaidOn).ThenBy(r => r.TransactionId, StringComparer.Ordinal)
        ];
    }

    private (DateOnly From, DateOnly To) PeriodOf(ReconciliationRequest? request)
    {
        var (from, to) = request is null ? (new DateOnly(clock.Today.Year, clock.Today.Month, 1), clock.Today) : (request.From, request.To);
        return to < from ? throw Refuse("The last day lies before the first day. Correct the days.")
            : to > from.AddYears(1) ? throw Refuse("Choose at most one year.") : (from, to);
    }

    private static GatewaySettlementLine? ReadLine(ImportRow row, int index, PaymentGateway gateway)
    {
        var (transactionId, day, text, reference) = (row.Text("Transaction ID"), row.Date("Settled on"), row.Text("Amount"), row.Text("Line reference"));
        if (!decimal.TryParse(text, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var amount) || amount == 0 || decimal.Round(amount, 2) != amount)
        {
            if (text is not null)
                row.Refuse("Amount", "This must be an amount in Taka, not 0, with at most two decimals and without a comma. Correct it.");
        }

        if (transactionId?.Length > 100 || reference?.Length > 100)
            row.Refuse("Transaction ID", "The transaction ID or the line reference is longer than 100 characters. Correct it.");
        return new GatewaySettlementLine
        {
            Gateway = gateway, TransactionId = transactionId ?? "", SettledOn = day ?? default, Amount = amount,
            LineReference = reference ?? string.Create(CultureInfo.InvariantCulture, $"{day:yyyy-MM-dd} {index + 1}")
        };
    }

    private Task RequireAsync(CancellationToken cancellationToken) => access.RequireForAsync(Permissions.GatewayReconcile, null, cancellationToken);

    private static NotFoundException NotFound() => new("This online payment does not exist. Choose one from the reconciliation.");

    private static BusinessRuleException Refuse(string message) => new(RuleId, message);
}
