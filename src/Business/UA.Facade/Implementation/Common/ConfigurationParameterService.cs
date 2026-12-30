using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Facade.Interface.Common;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Common;

internal sealed class ConfigurationParameterService(
    IRepository<ConfigurationParameterValue> values, IClock clock) : IConfigurationParameterService
{
    public async Task<int> GetIntAsync(
        string code, int? departmentId = null, DateOnly? date = null, CancellationToken cancellationToken = default) =>
        int.Parse(await GetValueAsync(code, departmentId, date ?? clock.Today, cancellationToken), CultureInfo.InvariantCulture);

    public async Task<decimal> GetDecimalAsync(
        string code, int? departmentId = null, DateOnly? date = null, CancellationToken cancellationToken = default) =>
        decimal.Parse(await GetValueAsync(code, departmentId, date ?? clock.Today, cancellationToken), NumberStyles.Number, CultureInfo.InvariantCulture);

    public Task<string> GetTextAsync(
        string code, int? departmentId = null, DateOnly? date = null, CancellationToken cancellationToken = default) =>
        GetValueAsync(code, departmentId, date ?? clock.Today, cancellationToken);

    private async Task<string> GetValueAsync(string code, int? departmentId, DateOnly date, CancellationToken cancellationToken) =>
        await values.Query().AsNoTracking()
            .Where(v => v.ConfigurationParameter.Code == code && v.IsCurrent && v.EffectiveFrom <= date
                && (v.DepartmentId == null || v.DepartmentId == departmentId))
            .OrderByDescending(v => v.DepartmentId != null)
            .ThenByDescending(v => v.EffectiveFrom)
            .Select(v => v.Value)
            .FirstOrDefaultAsync(cancellationToken)
        ?? throw new InvalidOperationException($"The configuration parameter {code} has no value on {date:yyyy-MM-dd}.");
}
