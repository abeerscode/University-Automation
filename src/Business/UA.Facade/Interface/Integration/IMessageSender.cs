namespace UA.Facade.Interface.Integration;

/// <summary>Hands one email to the provider. A failure is an exception; the queue then tries again (NFR-INT-07).</summary>
public interface IEmailSender
{
    /// <returns>The provider's message ID, when it gives one.</returns>
    Task<string?> SendAsync(string address, string subject, string body, CancellationToken cancellationToken = default);
}

/// <summary>Hands one SMS to the provider. A failure is an exception; the queue then tries again (NFR-INT-07).</summary>
public interface ISmsSender
{
    /// <returns>The provider's message ID, when it gives one.</returns>
    Task<string?> SendAsync(string mobileNumber, string body, CancellationToken cancellationToken = default);
}
