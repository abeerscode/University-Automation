using System.Text;
using ClosedXML.Excel;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using UA.Facade.DTO.Common;
using UA.Facade.Interface.Integration;
using UA.Facade.Rules.Common;
using UA.Facade.Tests.Fakes;
using UA.Framework.Exceptions;
using UA.Framework.Time;
using UA.Integration;

namespace UA.Facade.Tests.Integration;

public class ImportFileReaderTests
{
    private static readonly ServiceProvider Services = new ServiceCollection()
        .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
        .AddSingleton<IClock>(new FixedClock())
        .AddUniversityAutomationIntegration(useFakeAdapters: true)
        .BuildServiceProvider();

    private static IReadOnlyList<ImportFileRow> Read(byte[] content, string contentType, int maxRows = 100) =>
        Services.GetRequiredService<IImportFileReader>().Read(content, contentType, maxRows);

    private static byte[] Workbook(Action<XLWorkbook> fill)
    {
        using var workbook = new XLWorkbook();
        fill(workbook);
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static string Refusal(byte[] content, string contentType) =>
        Assert.Throws<BusinessRuleException>(() => Read(content, contentType)).Message;

    [Fact]
    public void SR18_Reading_ends_after_the_highest_number_of_filled_rows() =>
        Assert.Equal([1, 3], Read("a,b\n\n1,2\n3,4"u8.ToArray(), FileContent.Csv, maxRows: 2).Select(r => r.RowNo));

    [Fact]
    public void SR18_Csv_with_quotes_line_breaks_and_bangla_is_read()
    {
        var rows = Read(Encoding.UTF8.GetBytes("\uFEFFName,Note\r\n\"রহিম, উদ্দিন\",\"a \"\"b\"\"\nc\"\r\n,\r\nKarim, 3 "), FileContent.Csv);

        Assert.Equal([1, 2, 4], rows.Select(r => r.RowNo)); // the empty row keeps its number
        Assert.Equal(["Name", "Note"], rows[0].Cells);
        Assert.Equal(["রহিম, উদ্দিন", "a \"b\"\nc"], rows[1].Cells);
        Assert.Equal(["Karim", "3"], rows[2].Cells);
        Assert.Contains("quotation mark", Refusal("a,b\n\"x,y"u8.ToArray(), FileContent.Csv));
    }

    [Fact]
    public void SR18_Excel_gives_numbers_dates_and_the_results_of_formulas_as_text()
    {
        var content = Workbook(workbook =>
        {
            var sheet = workbook.Worksheets.Add("Data");
            sheet.Cell(3, 1).Value = " CSE 1101 ";
            sheet.Cell(3, 2).Value = 1.5;
            sheet.Cell(3, 4).Value = new DateTime(2027, 1, 5);
            sheet.Cell(5, 2).Value = 120;
            workbook.Worksheets.Add("Empty");
        });

        var rows = Read(content, FileContent.Excel);

        Assert.Equal(FileContent.Excel, FileContent.DetectType(content));
        Assert.Equal([3, 5], rows.Select(r => r.RowNo));
        Assert.Equal(["CSE 1101", "1.5", "", "2027-01-05"], rows[0].Cells);
        Assert.Equal(["", "120"], rows[1].Cells);
    }

    [Fact]
    public void SR18_A_file_that_is_not_one_table_is_refused()
    {
        Assert.Contains("more than one sheet", Refusal(Workbook(workbook =>
        {
            workbook.Worksheets.Add("A").Cell(1, 1).Value = 1;
            workbook.Worksheets.Add("B").Cell(1, 1).Value = 1;
        }), FileContent.Excel));
        Assert.Contains("cannot be opened", Refusal([0x50, 0x4B, 0x03, 0x04, 1, 2], FileContent.Excel));
        Assert.Contains("more than 50 columns", Refusal(Encoding.UTF8.GetBytes(new string(',', 50) + "x\n"), FileContent.Csv));
    }

    [Fact]
    public void SR18_The_template_of_the_exporter_is_read_back()
    {
        var table = new ExportTable("Batches", "import-batch", ["One row for each batch."], [new ExportColumn("Program"), new ExportColumn("Seats")], [["CSE", 120]]);
        var writer = Services.GetRequiredService<IExportFileWriter>();

        Assert.Equal(["Program", "Seats"], Read(writer.Write(table, ExportFormat.Excel).Content, FileContent.Excel)[^2].Cells);
        Assert.Equal(["CSE", "120"], Read(writer.Write(table, ExportFormat.Csv).Content, FileContent.Csv)[^1].Cells);
    }
}
