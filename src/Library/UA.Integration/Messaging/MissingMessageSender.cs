using UA.Facade.Interface.Integration;

namespace UA.Integration.Messaging;

/// <summary>Outside development, until the providers are chosen (Q-02): every message fails with a clear reason.</summary>
internal sealed class MissingMessageSender : IEmailSender, ISmsSender
{
    Task<string?> IEmailSender.SendAsync(string address, string subject, string body, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("No email provider is set up.");

    Task<string?> ISmsSender.SendAsync(string mobileNumber, string body, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("No SMS provider is set up.");
}
