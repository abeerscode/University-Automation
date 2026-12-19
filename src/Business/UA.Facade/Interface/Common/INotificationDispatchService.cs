namespace UA.Facade.Interface.Common;

/// <summary>Sends the queued emails and SMS (NFR-INT-07 to NFR-INT-09). A background job calls it.</summary>
public interface INotificationDispatchService
{
    /// <summary>Tries every message that is due once.</summary>
    /// <returns>The number of messages tried.</returns>
    Task<int> DispatchDueAsync(CancellationToken cancellationToken = default);
}
