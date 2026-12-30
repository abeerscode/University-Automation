using UA.Facade.DTO.Common;
using UA.Facade.DTO.Finance;

namespace UA.Facade.Interface.Finance;

/// <summary>The finance reports of Section 12.1, each with its export (FR-FIN-16, FR-SEC-12).</summary>
public interface IFinanceReportService
{
    /// <param name="request">Null for the present month by day.</param>
    /// <param name="cancellationToken">Ends the queries.</param>
    /// <exception cref="Framework.Exceptions.BusinessRuleException">The days are the wrong way round, or more than a year.</exception>
    Task<CollectionReportDto> GetCollectionAsync(CollectionRequest? request, CancellationToken cancellationToken = default);

    Task<FileDownload> ExportCollectionAsync(CollectionRequest request, ExportFormat format, CancellationToken cancellationToken = default);

    /// <summary>A Chairman gets the own department only (SR-04).</summary>
    Task<DuesReportDto> GetDuesAsync(DuesRequest request, CancellationToken cancellationToken = default);

    Task<FileDownload> ExportDuesAsync(DuesRequest request, ExportFormat format, CancellationToken cancellationToken = default);

    Task<WaiverReportDto> GetWaiversAsync(int? termId, int pageNumber, CancellationToken cancellationToken = default);

    Task<FileDownload> ExportWaiversAsync(int termId, ExportFormat format, CancellationToken cancellationToken = default);

    Task<FileDownload> ExportRefundsAsync(string? status, ExportFormat format, CancellationToken cancellationToken = default);

    /// <summary>UI-33. Null when the user is not the Accountant, or the role may not see the reports.</summary>
    Task<FinanceSummaryDto?> FindSummaryAsync(CancellationToken cancellationToken = default);
}

/// <summary>For the background job: tells students that a due date is near (Section 12.2).</summary>
public interface IDueReminderService
{
    /// <summary>Safe to repeat: each due is named once.</summary>
    /// <returns>How many messages were queued.</returns>
    Task<int> RemindAsync(CancellationToken cancellationToken = default);
}
