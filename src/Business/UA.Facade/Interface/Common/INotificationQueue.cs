using UA.Entities.Administration;
using UA.Entities.Administration.Enums;

namespace UA.Facade.Interface.Common;

/// <summary>Lets the other services of the Facade notify a user (SR-16).</summary>
internal interface INotificationQueue
{
    /// <summary>
    /// Adds the in-app notice and one delivery per enabled channel for which the recipient has an address. The caller
    /// saves, so the notice is stored together with the action it reports. An event key used before for the same
    /// recipient and event adds nothing (NFR-INT-09).
    /// </summary>
    /// <param name="recipient">The user who gets the message.</param>
    /// <param name="eventCode">A constant of <see cref="Framework.Constants.NotificationEventCodes"/>.</param>
    /// <param name="eventKey">Identifies the occurrence, for example "Result:123:v2".</param>
    /// <param name="values">The placeholder values. "RecipientName" is always available.</param>
    /// <param name="tokenPurpose">Set when the message carries a link or code, which is made at the moment of sending.</param>
    /// <returns>False when no email or SMS goes out: the recipient has no address for an enabled channel.</returns>
    Task<bool> EnqueueAsync(UserAccount recipient, string eventCode, string eventKey, IReadOnlyDictionary<string, string> values,
        VerificationPurpose? tokenPurpose = null, CancellationToken cancellationToken = default);
}
