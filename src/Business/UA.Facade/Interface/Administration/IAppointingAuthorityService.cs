using UA.Facade.DTO.Administration;

namespace UA.Facade.Interface.Administration;

/// <summary>
/// The list of which body may order which appointment (Q-12, Q-19 to Q-23, SEC1c). Everyone who may see user accounts sees it.
/// A System Administrator proposes a change with the Syndicate's decision; it counts once a second one confirms it.
/// </summary>
public interface IAppointingAuthorityService
{
    /// <summary>What waits comes first, then the entries in force, then the others.</summary>
    Task<AppointingAuthorityListDto> ListAsync(int pageNumber, CancellationToken cancellationToken = default);

    Task<AppointingAuthorityDetailsDto> GetAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>The roles and bodies of a new entry.</summary>
    Task<AuthorityChoicesDto> GetChoicesAsync(CancellationToken cancellationToken = default);

    /// <returns>The ID of the proposed entry.</returns>
    Task<int> ProposeAsync(NewAppointingAuthority request, CancellationToken cancellationToken = default);

    /// <summary>The entry stays in force until a second person confirms its end.</summary>
    Task ProposeEndAsync(int id, string referenceNo, string reason, CancellationToken cancellationToken = default);

    /// <summary>Confirms or rejects the change; not for the person who entered it (BR-43).</summary>
    /// <param name="changeId">The change that waits.</param>
    /// <param name="confirm">False to reject.</param>
    /// <param name="note">Required to reject.</param>
    /// <param name="cancellationToken">Ends the query.</param>
    Task DecideAsync(int changeId, bool confirm, string? note, CancellationToken cancellationToken = default);

    /// <summary>Takes back a change that still waits; only for the person who entered it.</summary>
    Task WithdrawAsync(int changeId, string reason, CancellationToken cancellationToken = default);
}
