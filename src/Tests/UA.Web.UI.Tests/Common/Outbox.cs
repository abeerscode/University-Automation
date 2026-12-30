using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using UA.Facade.Interface.Integration;

namespace UA.Web.UI.Tests.Common;

/// <summary>Keeps the messages of the site instead of sending them, so that a test can read the code or link inside.</summary>
public sealed partial class Outbox : IEmailSender, ISmsSender
{
    private readonly ConcurrentQueue<(string To, string Body)> _messages = new();

    Task<string?> IEmailSender.SendAsync(string address, string subject, string body, CancellationToken cancellationToken) => Keep(address, body);

    Task<string?> ISmsSender.SendAsync(string mobileNumber, string body, CancellationToken cancellationToken) => Keep(mobileNumber, body);

    public int CodesTo(string address) => _messages.Count(message => message.To == address && Code().IsMatch(message.Body));

    public string LastCodeTo(string address) => LastMatch(address, Code());

    /// <summary>The path and query of the newest link to set a password.</summary>
    public string LastLinkTo(string address) => LastMatch(address, Link());

    private Task<string?> Keep(string to, string body)
    {
        _messages.Enqueue((to, body));
        return Task.FromResult<string?>(null);
    }

    private string LastMatch(string address, Regex pattern) => _messages.Where(message => message.To == address)
        .Select(message => pattern.Match(message.Body)).Last(match => match.Success).Value;

    [GeneratedRegex(@"\b[0-9]{6}\b")]
    private static partial Regex Code();

    [GeneratedRegex(@"/Account/ResetPassword\?token=[^\s]+")]
    private static partial Regex Link();
}
