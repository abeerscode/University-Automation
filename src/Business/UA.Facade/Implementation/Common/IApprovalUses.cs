namespace UA.Facade.Implementation.Common;

/// <summary>What the approvals of one module authorise, for the page of an approval record (FR-SEC-09). A module adds its own class.</summary>
internal interface IApprovalUses
{
    /// <param name="recordIds">The record with the wrong ones that it replaced.</param>
    /// <returns>One line for each use.</returns>
    Task<IReadOnlyList<string>> FindAsync(IReadOnlyCollection<int> recordIds, CancellationToken cancellationToken);
}
