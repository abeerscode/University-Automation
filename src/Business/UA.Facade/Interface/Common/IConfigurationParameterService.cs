namespace UA.Facade.Interface.Common;

/// <summary>Reads the configuration parameters of Section 13 (SR-03, FR-SEC-08).</summary>
public interface IConfigurationParameterService
{
    /// <summary>
    /// The whole-number value in force on a date: the department's own value when it has one, otherwise the
    /// university default.
    /// </summary>
    /// <param name="code">A constant of <see cref="Framework.Constants.ParameterCodes"/>.</param>
    /// <param name="departmentId">Null for a parameter of the whole university.</param>
    /// <param name="date">Null means today.</param>
    Task<int> GetIntAsync(string code, int? departmentId = null, DateOnly? date = null, CancellationToken cancellationToken = default);

    /// <summary>The decimal value in force on a date, chosen as <see cref="GetIntAsync"/> chooses it.</summary>
    Task<decimal> GetDecimalAsync(string code, int? departmentId = null, DateOnly? date = null, CancellationToken cancellationToken = default);

    /// <summary>The text in force on a date, for example a grade, chosen as <see cref="GetIntAsync"/> chooses it.</summary>
    Task<string> GetTextAsync(string code, int? departmentId = null, DateOnly? date = null, CancellationToken cancellationToken = default);
}
