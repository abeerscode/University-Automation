using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Finance;
using UA.Entities.Finance.Enums;
using UA.Facade.DTO.Academics;
using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Finance;
using UA.Facade.Implementation.Common;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Finance;
using UA.Facade.Rules.Academics;
using UA.Facade.Rules.Common;
using UA.Facade.Rules.Finance;
using UA.Framework.Common;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Finance;

/// <summary>FR-FIN-16. Everything is read from the ledgers at the moment of the request; nothing is stored.</summary>
internal sealed class FinanceReportService(
    IRepository<Payment> payments, IRepository<Refund> refunds, IRepository<Due> dues, IRepository<Waiver> waivers, IRepository<GatewayPayment> attempts, IRepository<Receipt> receipts,
    IRepository<AcademicTerm> terms, IReferenceDataService reference, Exporter exporter, IAccessService access, ICurrentUser currentUser, IClock clock) : IFinanceReportService
{
    private const string RuleId = "FR-FIN-16";
    private const string ByDay = "Day", ByFeeType = "FeeType", ByDepartment = "Department";

    public async Task<CollectionReportDto> GetCollectionAsync(CollectionRequest? request, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.FinanceReportView, null, cancellationToken);
        var today = clock.Today;
        return await CollectAsync(request ?? new CollectionRequest(new DateOnly(today.Year, today.Month, 1), today, null, ByDay), cancellationToken);
    }

    public async Task<FileDownload> ExportCollectionAsync(CollectionRequest request, ExportFormat format, CancellationToken cancellationToken = default)
    {
        var report = await GetCollectionAsync(request, cancellationToken);
        await exporter.CheckAsync(Permissions.FinanceReportExport, null, format, report.Rows.Count, cancellationToken);
        var filters = $"{DateText.Show(report.From)} to {DateText.Show(report.To)}, by {NameOf(report.GroupBy).ToLowerInvariant()}{await DepartmentTextAsync(request.DepartmentId, cancellationToken)}";
        return await exporter.WriteAsync(new ExportTable("Collection", "collection",
            [filters, $"Refunded in these days: {LedgerView.Money(report.Refunded)}. It is not taken off the rows.", exporter.ExportedOn()],
            [
                report.GroupBy == ByDay ? new ExportColumn("Day", ExportColumnKind.Date) : new ExportColumn(NameOf(report.GroupBy)), new("Payments", ExportColumnKind.Number),
                new("Bank booth", ExportColumnKind.Money), new("Online", ExportColumnKind.Money), new("Total", ExportColumnKind.Money)
            ],
            [.. report.Rows.Select(r => (IReadOnlyList<object?>)[r.Day is { } day ? day : r.Name, r.Payments, r.BankBooth, r.Online, r.Total])]),
            format, ModuleCodes.Finance, ReportCodes.Collection, filters, hasPersonalData: false, cancellationToken);
    }

    public async Task<DuesReportDto> GetDuesAsync(DuesRequest request, CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.DueView, cancellationToken);
        var all = await FindDuesAsync(request, scope, cancellationToken);
        var departments = (await reference.GetDepartmentsAsync(cancellationToken)).Where(d => scope.Covers(d.Id)).Select(d => new OptionDto(d.Id, $"{d.Code}: {d.Name}"));
        List<SectionDuesDto>? sections = !request.BySection ? null :
        [
            .. all.GroupBy(s => (s.DepartmentId, s.Student.ProgramCode, s.Student.AdmissionYear, s.Student.SectionName))
                .OrderBy(g => g.Key.ProgramCode, StringComparer.Ordinal).ThenByDescending(g => g.Key.AdmissionYear).ThenBy(g => g.Key.SectionName, StringComparer.Ordinal)
                .Select(g => new SectionDuesDto(g.Key.DepartmentId, g.Key.ProgramCode, g.Key.AdmissionYear, g.Key.SectionName, g.Count(), g.Count(s => s.Student.Overdue > 0),
                    g.Sum(s => s.Student.ToPay), g.Sum(s => s.Student.Overdue)))
        ];
        return new DuesReportDto(all.Sum(s => s.Student.ToPay), all.Sum(s => s.Student.Overdue), all.Count(s => s.Student.Overdue > 0), [.. departments],
            sections is null ? null : ToPage(sections, request.PageNumber), sections is null ? ToPage([.. all.Select(s => s.Student)], request.PageNumber) : null,
            (await access.FindScopeAsync(Permissions.LedgerView, cancellationToken)).IsUniversityWide, await ReachesAsync(Permissions.DueExport, cancellationToken));
    }

    public async Task<FileDownload> ExportDuesAsync(DuesRequest request, ExportFormat format, CancellationToken cancellationToken = default)
    {
        await access.RequireAsync(Permissions.DueView, cancellationToken);
        var scope = await access.RequireAsync(Permissions.DueExport, cancellationToken);
        var all = await FindDuesAsync(request, scope, cancellationToken);
        await exporter.CheckAsync(Permissions.DueExport, request.DepartmentId is { } asked && scope.Covers(asked) ? asked
            : scope.IsUniversityWide ? null : scope.DepartmentIds.Cast<int?>().FirstOrDefault(), format, all.Sum(s => s.Student.Dues.Count), cancellationToken);
        var filters = (request.OnlyOverdue ? "Overdue dues" : "Open dues") + $" on {DateText.Show(clock.Today)}" + await DepartmentTextAsync(request.DepartmentId, cancellationToken)
            + (request.AdmissionYear is { } year ? string.Create(CultureInfo.InvariantCulture, $". Batch: {year}") : "")
            + (string.IsNullOrWhiteSpace(request.Section) ? "" : $". Section: {request.Section.Trim()}") + (string.IsNullOrWhiteSpace(request.Text) ? "" : $". Student: {request.Text.Trim()}");
        return await exporter.WriteAsync(new ExportTable(request.OnlyOverdue ? "Defaulters" : "Dues", request.OnlyOverdue ? "defaulters" : "dues", [filters, exporter.ExportedOn()],
            [
                new("Student ID"), new("Name"), new("Program"), new("Batch"), new("Section"), new("Due"), new("Pay by", ExportColumnKind.Date), new("To pay", ExportColumnKind.Money), new("Overdue")
            ],
            [
                .. all.SelectMany(s => s.Student.Dues.Select(d => (IReadOnlyList<object?>)
                [
                    s.Student.StudentId, s.Student.Name, s.Student.ProgramCode, s.Student.AdmissionYear.ToString(CultureInfo.InvariantCulture), s.Student.SectionName, d.Description,
                    d.DueDate, d.ToPay, d.IsOverdue ? "Yes" : "No"
                ]))
            ]), format, ModuleCodes.Finance, ReportCodes.Dues, filters, hasPersonalData: true, cancellationToken);
    }

    public async Task<WaiverReportDto> GetWaiversAsync(int? termId, int pageNumber, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.WaiverView, null, cancellationToken);
        var published = await terms.Query().AsNoTracking().Where(t => t.PublishedAt != null).OrderByDescending(t => t.CalendarYear).ThenByDescending(t => t.SemesterNo)
            .ToListAsync(cancellationToken);
        List<OfferingTermDto> choices = [.. published.Select(t =>
        {
            var semester = AcademicCalendarRule.Semester(t.CalendarYear, t.SemesterNo);
            return new OfferingTermDto(t.Id, t.CalendarYear, t.SemesterNo, semester.Contains(clock.Today), clock.Today <= semester.End);
        })];
        var term = choices.Find(t => t.Id == termId) ?? choices.Find(t => t.IsPresent) ?? choices.FirstOrDefault();
        var all = term is null ? [] : await FindWaiversAsync(term.Id, cancellationToken);
        var page = ListPaging.PageFor(pageNumber, all.Count);
        return new WaiverReportDto(choices, term, all.Where(w => w.RevokedAt is null).Sum(w => w.Amount ?? 0),
            new PagedResult<WaiverRowDto>([.. all.Skip((page - 1) * ListPaging.PageSize).Take(ListPaging.PageSize)], page, ListPaging.PageSize, all.Count),
            (await access.FindScopeAsync(Permissions.LedgerView, cancellationToken)).IsUniversityWide, await ReachesAsync(Permissions.FinanceReportExport, cancellationToken));
    }

    public async Task<FileDownload> ExportWaiversAsync(int termId, ExportFormat format, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.WaiverView, null, cancellationToken);
        var term = await terms.Query().AsNoTracking().SingleOrDefaultAsync(t => t.Id == termId && t.PublishedAt != null, cancellationToken)
            ?? throw new NotFoundException("This semester has no published academic calendar. Choose one from the list.");
        var all = await FindWaiversAsync(termId, cancellationToken);
        await exporter.CheckAsync(Permissions.FinanceReportExport, null, format, all.Count, cancellationToken);
        var filters = "Semester: " + LedgerView.TermText(term);
        return await exporter.WriteAsync(new ExportTable("Free-studentships", "free-studentships", [filters, exporter.ExportedOn()],
            [
                new("Student ID"), new("Name"), new("Program"), new("Batch"), new("Section"), new("Share"), new("Amount", ExportColumnKind.Money), new("Approval"),
                new("Granted on", ExportColumnKind.Date), new("Ended on", ExportColumnKind.Date), new("Ended because")
            ],
            [
                .. all.Select(w => (IReadOnlyList<object?>)
                [
                    w.StudentId, w.Name, w.ProgramCode, w.AdmissionYear.ToString(CultureInfo.InvariantCulture), w.SectionName, w.Share, w.Amount, w.ApprovalReference,
                    DateOnly.FromDateTime(w.GrantedAt.DateTime), w.RevokedAt is { } ended ? DateOnly.FromDateTime(ended.DateTime) : null, w.RevocationReason
                ])
            ]), format, ModuleCodes.Finance, ReportCodes.Waivers, filters, hasPersonalData: true, cancellationToken);
    }

    public async Task<FileDownload> ExportRefundsAsync(string? status, ExportFormat format, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.FinanceReportView, null, cancellationToken);
        var query = refunds.Query().AsNoTracking();
        if (Enum.TryParse<RefundStatus>(status, out var chosen))
            query = query.Where(r => r.Status == chosen);
        var rows = await query.OrderBy(r => r.Id).Select(r => new
        {
            r.Payment.LedgerAccount.StudentId, r.Payment.LedgerAccount.Student!.NameEnglish, r.CreatedAt, r.Amount, r.Method, r.Reason, r.ApprovalRecord.ReferenceNo, r.Status, r.RefundedOn,
            r.TransferReference, ReceiptNo = receipts.Query().Where(x => x.PaymentId == r.PaymentId).Select(x => x.ReceiptNo).FirstOrDefault()
        }).ToListAsync(cancellationToken);
        await exporter.CheckAsync(Permissions.FinanceReportExport, null, format, rows.Count, cancellationToken);
        var filters = "Status: " + (string.IsNullOrEmpty(status) ? "all" : TextOf(status));
        return await exporter.WriteAsync(new ExportTable("Refunds", "refunds", [filters, exporter.ExportedOn()],
            [
                new("Student ID"), new("Name"), new("Receipt"), new("Recorded on", ExportColumnKind.Date), new("Amount", ExportColumnKind.Money), new("Method"), new("Reason"), new("Approval"),
                new("Status"), new("Refunded on", ExportColumnKind.Date), new("Transfer")
            ],
            [
                .. rows.Select(r => (IReadOnlyList<object?>)
                [
                    r.StudentId, r.NameEnglish, r.ReceiptNo, DateOnly.FromDateTime(r.CreatedAt.DateTime), r.Amount, TextOf(r.Method.ToString()), r.Reason, r.ReferenceNo,
                    TextOf(r.Status.ToString()), r.RefundedOn, r.TransferReference
                ])
            ]), format, ModuleCodes.Finance, ReportCodes.Refunds, filters, hasPersonalData: true, cancellationToken);
    }

    public async Task<FinanceSummaryDto?> FindSummaryAsync(CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsInRole(Roles.Accountant) || !await MayAsync(Permissions.DashboardView) || !await MayAsync(Permissions.FinanceReportView))
            return null;
        var today = clock.Today;
        var start = AcademicCalendarRule.Semester(today.Year, today.Month <= 6 ? 1 : 2).Start;
        var semester = await CollectAsync(new CollectionRequest(start, today, null, ByDepartment), cancellationToken);
        var open = await MayAsync(Permissions.DueView) ? (await OpenDues().ToListAsync(cancellationToken)).Select(d => LedgerView.ToDto(d, today)).ToList() : null;
        return new FinanceSummaryDto(
            await payments.Query().Where(p => p.PaidOn == today && p.ReversedAt == null).SumAsync(p => p.Amount, cancellationToken), semester.Total,
            open?.Sum(d => d.ToPay), open?.Where(d => d.IsOverdue).Sum(d => d.ToPay),
            !await MayAsync(Permissions.GatewayReconcile) ? null : await attempts.Query().CountAsync(a => a.ResolvedAt == null && (a.Status == GatewayPaymentStatus.Mismatch || a.Status == GatewayPaymentStatus.Unconfirmed), cancellationToken),
            !await MayAsync(Permissions.RefundManage) ? null : await refunds.Query().CountAsync(r => r.Status == RefundStatus.RefundPending, cancellationToken), start, semester.Rows);

        async Task<bool> MayAsync(string permission) => (await access.FindScopeAsync(permission, Roles.Accountant, cancellationToken)).IsUniversityWide;
    }

    private static PagedResult<T> ToPage<T>(IReadOnlyList<T> all, int pageNumber)
    {
        var page = ListPaging.PageFor(pageNumber, all.Count);
        return new PagedResult<T>([.. all.Skip((page - 1) * ListPaging.PageSize).Take(ListPaging.PageSize)], page, ListPaging.PageSize, all.Count);
    }

    private async Task<CollectionReportDto> CollectAsync(CollectionRequest request, CancellationToken cancellationToken)
    {
        var (from, to, departmentId) = (request.From, request.To, request.DepartmentId);
        if (to < from)
            throw new BusinessRuleException(RuleId, "The last day lies before the first day. Correct the days.");
        if (to > from.AddYears(1))
            throw new BusinessRuleException(RuleId, "Choose at most one year.");
        var groupBy = request.GroupBy is ByFeeType or ByDepartment ? request.GroupBy : ByDay;
        var rows = await payments.Query().AsNoTracking().Where(p => p.PaidOn >= from && p.PaidOn <= to && p.ReversedAt == null
                && (departmentId == null || p.LedgerAccount.Student!.Section.Batch.Program.DepartmentId == departmentId))
            .Select(p => new Received(p.Id, p.PaidOn, p.Channel, p.Amount, p.LedgerAccount.Student!.Section.Batch.Program.Department.Code)).ToListAsync(cancellationToken);
        var back = await refunds.Query().Where(r => r.Status == RefundStatus.Refunded && r.RefundedOn >= from && r.RefundedOn <= to
                && (departmentId == null || r.Payment.LedgerAccount.Student!.Section.Batch.Program.DepartmentId == departmentId)).SumAsync(r => r.Amount, cancellationToken);
        return new CollectionReportDto(from, to, groupBy,
            groupBy switch
            {
                ByDay => [.. rows.GroupBy(r => r.PaidOn).OrderBy(g => g.Key).Select(g => ToRow(DateText.Show(g.Key), g.Key, g.Select(r => (r.Id, r.Channel, r.Amount))))],
                ByDepartment => [.. rows.GroupBy(r => r.Department).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => ToRow(g.Key, null, g.Select(r => (r.Id, r.Channel, r.Amount))))],
                _ => await ByFeeTypeAsync(from, to, departmentId, rows, cancellationToken)
            },
            rows.Where(r => r.Channel != PaymentChannel.Online).Sum(r => r.Amount), rows.Where(r => r.Channel == PaymentChannel.Online).Sum(r => r.Amount), back,
            await ReachesAsync(Permissions.FinanceReportExport, cancellationToken));
    }

    /// <summary>By what the money pays now; what pays nothing is a credit or went back to the student.</summary>
    private async Task<IReadOnlyList<CollectionRowDto>> ByFeeTypeAsync(DateOnly from, DateOnly to, int? departmentId, List<Received> rows, CancellationToken cancellationToken)
    {
        var paid = await payments.Query().AsNoTracking().Where(p => p.PaidOn >= from && p.PaidOn <= to && p.ReversedAt == null
                && (departmentId == null || p.LedgerAccount.Student!.Section.Batch.Program.DepartmentId == departmentId))
            .SelectMany(p => p.Allocations.Where(a => a.ReleasedAt == null), (p, a) => new { p.Id, p.Channel, a.Amount, a.Due.FeeType.Name }).ToListAsync(cancellationToken);
        var used = paid.GroupBy(p => p.Id).ToDictionary(g => g.Key, g => g.Sum(p => p.Amount));
        var rest = rows.Select(r => (r.Id, r.Channel, Amount: r.Amount - used.GetValueOrDefault(r.Id))).Where(r => r.Amount > 0).ToList();
        List<CollectionRowDto> result = [.. paid.GroupBy(p => p.Name).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => ToRow(g.Key, null, g.Select(p => (p.Id, p.Channel, p.Amount))))];
        if (rest.Count > 0)
            result.Add(ToRow("Not used for a fee: credit or refunded", null, rest));
        return result;
    }

    private static CollectionRowDto ToRow(string name, DateOnly? day, IEnumerable<(int Id, PaymentChannel Channel, decimal Amount)> rows)
    {
        var all = rows.ToList();
        return new CollectionRowDto(name, day, all.Select(r => r.Id).Distinct().Count(), all.Where(r => r.Channel != PaymentChannel.Online).Sum(r => r.Amount),
            all.Where(r => r.Channel == PaymentChannel.Online).Sum(r => r.Amount));
    }

    private IQueryable<Due> OpenDues() => dues.Query().AsNoTracking().AsSplitQuery().Include(d => d.AcademicTerm).Include(d => d.Waivers).Include(d => d.Allocations)
        .Where(d => d.Status == DueStatus.Open && d.LedgerAccount.StudentId != null);

    private async Task<List<(int DepartmentId, StudentDuesDto Student)>> FindDuesAsync(DuesRequest request, AccessScopeDto scope, CancellationToken cancellationToken)
    {
        var (wide, own, departmentId, year, today) = (scope.IsUniversityWide, scope.DepartmentIds.ToList(), request.DepartmentId, request.AdmissionYear, clock.Today);
        var (section, text, onlyOverdue) = (request.Section?.Trim() ?? "", request.Text?.Trim() ?? "", request.OnlyOverdue);
        var rows = await OpenDues().Include(d => d.LedgerAccount).ThenInclude(a => a.Student!).ThenInclude(s => s.Section).ThenInclude(s => s.Batch).ThenInclude(b => b.Program)
            .Where(d => (wide || own.Contains(d.LedgerAccount.Student!.Section.Batch.Program.DepartmentId))
                && (departmentId == null || d.LedgerAccount.Student!.Section.Batch.Program.DepartmentId == departmentId)
                && (year == null || d.LedgerAccount.Student!.Section.Batch.AdmissionYear == year) && (section == "" || d.LedgerAccount.Student!.Section.Name == section)
                && (text == "" || d.LedgerAccount.StudentId!.Contains(text) || d.LedgerAccount.Student!.NameEnglish.Contains(text))
                && (!onlyOverdue || d.DueDate < today)).ToListAsync(cancellationToken);
        return
        [
            .. rows.GroupBy(d => d.LedgerAccount.StudentId!).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g =>
            {
                var student = g.First().LedgerAccount.Student!;
                List<DueDto> open = [.. g.OrderBy(d => d.DueDate).ThenBy(d => d.Id).Select(d => LedgerView.ToDto(d, today))];
                return (student.Section.Batch.Program.DepartmentId, new StudentDuesDto(g.Key, student.NameEnglish, student.Section.Batch.Program.Code, student.Section.Batch.AdmissionYear,
                    student.Section.Name, open, open.Sum(d => d.ToPay), open.Where(d => d.IsOverdue).Sum(d => d.ToPay), open[0].DueDate));
            })
        ];
    }

    private async Task<List<WaiverRowDto>> FindWaiversAsync(int termId, CancellationToken cancellationToken) =>
        [
            .. (await waivers.Query().AsNoTracking().Where(w => w.AcademicTermId == termId && w.LedgerAccount.StudentId != null).OrderBy(w => w.LedgerAccount.StudentId).ThenBy(w => w.Id)
                .Select(w => new
                {
                    w.LedgerAccount.StudentId, w.LedgerAccount.Student!.NameEnglish, w.LedgerAccount.Student.Section.Batch.Program.Code, w.LedgerAccount.Student.Section.Batch.AdmissionYear,
                    w.LedgerAccount.Student.Section.Name, w.AcademicTerm, w.Share, w.Amount, w.ApprovalRecord.ReferenceNo, w.CreatedAt, w.RevokedAt, w.RevocationReason
                }).ToListAsync(cancellationToken))
                .Select(w => new WaiverRowDto(w.StudentId!, w.NameEnglish, w.Code, w.AdmissionYear, w.Name, LedgerView.TermText(w.AcademicTerm)!, w.Share.ToString(), w.Amount, w.ReferenceNo,
                    w.CreatedAt, w.RevokedAt, w.RevocationReason))
        ];

    private async Task<string> DepartmentTextAsync(int? departmentId, CancellationToken cancellationToken) => departmentId is null ? ""
        : ". Department: " + (await reference.GetDepartmentsAsync(cancellationToken)).FirstOrDefault(d => d.Id == departmentId)?.Code;

    private async Task<bool> ReachesAsync(string permission, CancellationToken cancellationToken) =>
        await access.FindScopeAsync(permission, cancellationToken) is { } scope && (scope.IsUniversityWide || scope.DepartmentIds.Count > 0);

    private static string NameOf(string groupBy) => groupBy switch { ByFeeType => "Fee type", ByDepartment => "Department", _ => "Day" };

    private static string TextOf(string code) => code switch { "RefundPending" => "Refund pending", "BankTransfer" => "Bank transfer", _ => code };

    private sealed record Received(int Id, DateOnly PaidOn, PaymentChannel Channel, decimal Amount, string Department);
}
