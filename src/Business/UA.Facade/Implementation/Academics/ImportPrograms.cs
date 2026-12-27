using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Facade.Rules.Administration;

namespace UA.Facade.Implementation.Academics;

/// <summary>The programs that the rows of an import name by their code (FR-SEC-14).</summary>
internal static class ImportPrograms
{
    /// <param name="programs">The table.</param>
    /// <param name="forUpdate">True when the import writes the programs. Otherwise they must not be tracked, or a write of a batch would write them too.</param>
    /// <param name="cancellationToken">Ends the query.</param>
    public static async Task<Dictionary<string, Program>> LoadAsync(IRepository<Program> programs, bool forUpdate, CancellationToken cancellationToken)
    {
        var active = programs.Query().Where(p => p.IsActive);
        return (await (forUpdate ? active : active.AsNoTracking()).ToListAsync(cancellationToken)).ToDictionary(p => p.Code, StringComparer.OrdinalIgnoreCase);
    }

    public static Program? Find(ImportRow row, string column, Dictionary<string, Program> byCode)
    {
        if (row.Text(column) is not { } code)
            return null;
        if (byCode.TryGetValue(code, out var program))
            return program;
        row.Refuse(column, $"There is no active program with this code. Use one of these: {string.Join(", ", byCode.Keys.Order(StringComparer.Ordinal))}.");
        return null;
    }
}
