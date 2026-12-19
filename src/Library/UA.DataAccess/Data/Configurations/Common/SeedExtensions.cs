using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace UA.DataAccess.Data.Configurations.Common;

internal static class SeedExtensions
{
    private const int FirstUserRowId = 100_000;

    /// <summary>
    /// Keeps the low IDs for seed rows. Users also add rows to these tables, and a later schema key must be able to
    /// seed more rows without meeting an ID that is already taken.
    /// </summary>
    public static PropertyBuilder<int> HasReservedSeedIds(this PropertyBuilder<int> id) => id.UseIdentityColumn(FirstUserRowId);
}
