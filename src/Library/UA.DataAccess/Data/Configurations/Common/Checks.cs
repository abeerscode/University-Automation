using UA.Framework.Constants;

namespace UA.DataAccess.Data.Configurations.Common;

/// <summary>SQL of the check constraints that several tables share.</summary>
internal static class Checks
{
    /// <summary>The column holds one of the names of the enum.</summary>
    public static string In<TEnum>(string column)
        where TEnum : struct, Enum => In(column, Enum.GetNames<TEnum>());

    public static string ModuleCode(string column) => In(column, ModuleCodes.All);

    /// <summary>The code starts with a module code and a dot, for example <c>SEC.Audit.View</c>.</summary>
    public static string ModulePrefix(string column) => In($"LEFT([{column}], 4)", ModuleCodes.All.Select(code => code + "."));

    public static string BothOrNeither(string first, string second) =>
        $"([{first}] IS NULL AND [{second}] IS NULL) OR ([{first}] IS NOT NULL AND [{second}] IS NOT NULL)";

    private static string In(string columnOrExpression, IEnumerable<string> values)
    {
        var left = columnOrExpression.Contains('[', StringComparison.Ordinal) ? columnOrExpression : $"[{columnOrExpression}]";
        return $"{left} IN ({string.Join(", ", values.Select(value => $"N'{value}'"))})";
    }
}
