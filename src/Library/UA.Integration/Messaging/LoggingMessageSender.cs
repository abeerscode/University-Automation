using Microsoft.Extensions.Logging;
using UA.Facade.Interface.Integration;

namespace UA.Integration.Messaging;

/// <summary>
/// Development only: writes each message to the log instead of sending it (Q-02). Messages carry reset links, so it
/// must never run on the live system.
/// </summary>
internal sealed partial class LoggingMessageSender(ILogger<LoggingMessageSender> logger) : IEmailSender, ISmsSender
{
    Task<string?> IEmailSender.SendAsync(string address, string subject, string body, CancellationToken cancellationToken)
    {
        LogEmail(address, subject, body);
        return Task.FromResult<string?>(null);
    }

    Task<string?> ISmsSender.SendAsync(string mobileNumber, string body, CancellationToken cancellationToken)
    {
        LogSms(mobileNumber, body);
        return Task.FromResult<string?>(null);
    }

    [LoggerMessage(LogLevel.Information, "Email to {Address}: {Subject}\n{Body}")]
    private partial void LogEmail(string address, string subject, string body);

    [LoggerMessage(LogLevel.Information, "SMS to {MobileNumber}: {Body}")]
    private partial void LogSms(string mobileNumber, string body);
}
