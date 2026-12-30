using UA.Facade.DTO.Common;
using UA.Facade.DTO.Finance;

namespace UA.Facade.Interface.Finance;

/// <summary>Online payment of the own dues of the signed-in person (FR-FIN-05, FR-FIN-08, FR-FIN-17, UR-12).</summary>
public interface IOnlinePaymentService
{
    /// <summary>False while the university has no gateway.</summary>
    bool IsAvailable { get; }

    Task<OnlinePaymentPlanDto> PlanAsync(IReadOnlyList<int> dueIds, CancellationToken cancellationToken = default);

    /// <summary>Starts a payment of the chosen dues.</summary>
    /// <param name="shownTotal">What the payer agreed to; another amount means that something changed in the meantime.</param>
    /// <returns>The address of the page of the gateway.</returns>
    Task<string> StartAsync(IReadOnlyList<int> dueIds, decimal shownTotal, CancellationToken cancellationToken = default);

    Task<OnlinePaymentDto> GetAsync(string orderNo, CancellationToken cancellationToken = default);
}

/// <summary>The messages of a gateway (NFR-INT-01, NFR-INT-02). They need no signed-in person: the signature decides.</summary>
public interface IGatewayCallbackService
{
    Task<CallbackResult> ReceiveAsync(string gateway, string payload, string? signature, CancellationToken cancellationToken = default);
}

/// <summary>For the job of NFR-INT-03.</summary>
public interface IGatewayCheckService
{
    Task<IReadOnlyList<int>> FindDueAsync(CancellationToken cancellationToken = default);

    Task CheckAsync(int id, CancellationToken cancellationToken = default);
}

/// <summary>The page of the invented gateway; it exists only in development.</summary>
public interface ITestGatewayService
{
    /// <summary>Null when there is no such order or no test gateway.</summary>
    (decimal Amount, decimal ServiceCharge)? Find(string orderNo);

    /// <param name="choice">A name of SimulatedPayment.</param>
    Task SettleAsync(string orderNo, string choice, CancellationToken cancellationToken = default);
}

/// <summary>What the gateway paid out against what is recorded (FR-FIN-13, NFR-INT-05).</summary>
public interface IReconciliationService
{
    Task<ReconciliationReportDto> GetAsync(ReconciliationRequest? request, CancellationToken cancellationToken = default);

    Task<FileDownload> ExportAsync(ReconciliationRequest request, ExportFormat format, CancellationToken cancellationToken = default);

    Task<FileDownload> GetTemplateAsync(CancellationToken cancellationToken = default);

    /// <summary>Imports a settlement file of the gateway. Nothing is saved while one row is wrong.</summary>
    Task<SettlementImportDto> ImportAsync(FileUpload file, CancellationToken cancellationToken = default);

    /// <summary>For settled money that no payment names: the attempts that failed or were not confirmed.</summary>
    /// <param name="transactionId">Of an imported settlement line.</param>
    /// <param name="text">A part of the student ID, the name or the order number.</param>
    /// <param name="cancellationToken">Ends the queries.</param>
    Task<SettledMoneyDto> FindAttemptsAsync(string transactionId, string? text, CancellationToken cancellationToken = default);

    Task<AttemptDetailsDto> GetAttemptAsync(int id, CancellationToken cancellationToken = default);

    Task RecordAttemptAsync(RecordAttemptRequest request, CancellationToken cancellationToken = default);

    /// <summary>Ends an unconfirmed payment for which no money came.</summary>
    Task EndAttemptAsync(int id, string rowVersion, string note, CancellationToken cancellationToken = default);
}
