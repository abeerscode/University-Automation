using Microsoft.Data.SqlClient;
using UA.Tests.Shared;

namespace UA.DataAccess.Tests.Common;

/// <summary>The tests share a server with the development data, so they must never reach its database (ADR-0017).</summary>
public sealed class TestSqlServerTests(SqlServerFixture fixture)
{
    [Theory]
    [InlineData("UniversityAutomationDb", "UasTest_UniversityAutomationDb")]
    [InlineData("uastest_x", "UasTest_uastest_x")]
    [InlineData("UasTest_Site", "UasTest_Site")]
    public void Every_test_database_has_the_prefix(string asked, string expected) =>
        Assert.Equal(expected, new SqlConnectionStringBuilder(fixture.ConnectionString(asked)).InitialCatalog);

    [Fact]
    public void Only_system_databases_open_without_the_prefix() =>
        Assert.Throws<ArgumentException>(() => fixture.SystemConnectionString("UniversityAutomationDb"));

    [Fact]
    public void A_server_on_another_computer_is_refused() =>
        Assert.Throws<InvalidOperationException>(() => TestSqlServer.RequireLocal("Server=tcp:10.0.0.5,1433;Database=master"));
}
