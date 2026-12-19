using UA.Entities.Administration;
using UA.Facade.Implementation.Common;
using UA.Facade.Tests.Fakes;

namespace UA.Facade.Tests.Services.Common;

public class ConfigurationParameterServiceTests
{
    private static readonly ConfigurationParameter Parameter = new() { Code = "ACA.SectionSize" };

    private readonly ConfigurationParameterService _service = new(new List<ConfigurationParameterValue>
    {
        Value("40", 2000), Value("45", 2027), Value("50", 2028),
        Value("30", 2026, departmentId: 1), Value("99", 2027, isCurrent: false)
    }.AsRepository(), new FixedClock());

    private static ConfigurationParameterValue Value(string value, int year, int? departmentId = null, bool isCurrent = true) => new()
    {
        ConfigurationParameter = Parameter,
        Value = value,
        EffectiveFrom = new DateOnly(year, 1, 1),
        DepartmentId = departmentId,
        IsCurrent = isCurrent
    };

    [Theory]
    [InlineData(null, null, 45)]
    [InlineData(2, null, 45)] // no value of its own
    [InlineData(1, null, 30)]
    [InlineData(1, 2025, 40)] // before the department's own value
    [InlineData(null, 2028, 50)]
    public async Task FRSEC08_Value_in_force_is_the_departments_own_then_the_default(int? departmentId, int? year, int expected) =>
        Assert.Equal(expected, await _service.GetIntAsync("ACA.SectionSize", departmentId,
            year is null ? null : new DateOnly(year.Value, 6, 30), TestContext.Current.CancellationToken));

    [Fact]
    public async Task FRSEC08_Unknown_parameter_is_an_error() =>
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.GetIntAsync("ACA.Unknown", cancellationToken: TestContext.Current.CancellationToken));
}
