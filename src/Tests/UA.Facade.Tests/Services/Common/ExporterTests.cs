using NSubstitute;
using UA.DataAccess.Interface.Common;
using UA.Facade.DTO.Common;
using UA.Facade.Implementation.Common;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Integration;
using UA.Facade.Tests.Fakes;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.Facade.Tests.Services.Common;

public class ExporterTests
{
    private readonly IExportFileWriter _writer = Substitute.For<IExportFileWriter>();
    private readonly Exporter _exporter;

    public ExporterTests()
    {
        _writer.Supports(Arg.Any<ExportFormat>()).Returns(true);
        _exporter = new Exporter(Substitute.For<IAccessService>(), _writer, Substitute.For<IAuditLogWriter>(),
            Substitute.For<IUnitOfWork>(), new FixedClock());
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task FRSEC12_One_sheet_holds_1048575_rows_below_the_heading()
    {
        await _exporter.CheckAsync(Permissions.AuditExport, null, ExportFormat.Excel, 1_048_575, Token);

        var refused = await Assert.ThrowsAsync<BusinessRuleException>(
            () => _exporter.CheckAsync(Permissions.AuditExport, null, ExportFormat.Excel, 1_048_576, Token));
        Assert.Contains("1,048,576 rows", refused.Message);
        Assert.Contains("export in parts", refused.Message);
    }

    [Fact]
    public void FRSEC12_Exported_on_uses_the_clock_of_Dhaka()
    {
        Assert.Equal("Exported on 10 Jan 2027, 9:00 AM", _exporter.ExportedOn());
    }
}
