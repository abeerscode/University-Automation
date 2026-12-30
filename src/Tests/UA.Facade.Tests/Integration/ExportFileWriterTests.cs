using System.Text;
using ClosedXML.Excel;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using UA.Facade.DTO.Common;
using UA.Facade.Interface.Integration;
using UA.Facade.Tests.Fakes;
using UA.Framework.Time;
using UA.Integration;

namespace UA.Facade.Tests.Integration;

public class ExportFileWriterTests
{
    private static readonly DateTimeOffset Time = new(2026, 12, 21, 9, 14, 0, TimeSpan.FromHours(6));

    private static readonly ExportTable Table = new("Audit log", "audit-log", ["From 1 Dec 2026 to today."],
        [new ExportColumn("Time", ExportColumnKind.DateTime), new ExportColumn("Who"), new ExportColumn("Amount", ExportColumnKind.Money)],
        [
            [Time, "রহিম উদ্দিন, CSE", 12500.5m],
            [null, "=HYPERLINK(\"http://x\")", null],
            [Time, "-2+3\u0007", 0m]
        ]);

    private static IExportFileWriter Writer() => new ServiceCollection()
        .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
        .AddSingleton<IClock>(new FixedClock())
        .AddUniversityAutomationIntegration(useFakeAdapters: true)
        .BuildServiceProvider().GetRequiredService<IExportFileWriter>();

    [Fact]
    public void FRSEC12_Csv_is_utf8_with_formula_like_text_escaped()
    {
        var file = Writer().Write(Table, ExportFormat.Csv);

        Assert.Equal("audit-log-2027-01-10.csv", file.FileName);
        Assert.Equal(Encoding.UTF8.GetPreamble(), file.Content[..3]);
        var lines = Encoding.UTF8.GetString(file.Content[3..]).Split("\r\n");
        Assert.Equal("Time,Who,Amount", lines[0]);
        Assert.Equal("\"21 Dec 2026, 9:14 AM\",\"রহিম উদ্দিন, CSE\",12500.50", lines[1]);
        Assert.Equal(",\"'=HYPERLINK(\"\"http://x\"\")\",", lines[2]);
        Assert.StartsWith("\"21 Dec 2026, 9:14 AM\",'-2+3", lines[3]);
    }

    [Fact]
    public void FRSEC12_Excel_keeps_dates_as_dates_and_text_as_text()
    {
        var file = Writer().Write(Table, ExportFormat.Excel);

        Assert.Equal("audit-log-2027-01-10.xlsx", file.FileName);
        using var workbook = new XLWorkbook(new MemoryStream(file.Content));
        var sheet = workbook.Worksheet(1);
        Assert.Equal("Audit log", sheet.Cell(1, 1).GetString());
        Assert.Equal("From 1 Dec 2026 to today.", sheet.Cell(2, 1).GetString());
        Assert.Equal("Who", sheet.Cell(4, 2).GetString());

        var time = sheet.Cell(5, 1);
        Assert.Equal(XLDataType.DateTime, time.DataType);
        Assert.Equal(new DateTime(2026, 12, 21, 9, 14, 0), time.GetDateTime());
        Assert.Equal("রহিম উদ্দিন, CSE", sheet.Cell(5, 2).GetString());
        Assert.Equal(12500.5, sheet.Cell(5, 3).GetDouble());

        var formulaLike = sheet.Cell(6, 2);
        Assert.False(formulaLike.HasFormula);
        Assert.Equal("=HYPERLINK(\"http://x\")", formulaLike.GetString());
        Assert.Equal("-2+3", sheet.Cell(7, 2).GetString()); // the control character is gone
        Assert.True(sheet.AutoFilter.IsEnabled);
    }

    [Fact]
    public void FRSEC12_Pdf_holds_a_long_list_with_Bangla_names()
    {
        var rows = Enumerable.Range(1, 120).Select(i => (IReadOnlyList<object?>)
        [
            $"261010{i:000}", i % 2 == 0 ? "মো. আনোয়ার হোসেন চৌধুরী" : "Nusaiba Karim", "ক্ষুদ্র ঋণ ও কৃষ্ণচূড়া, CSE বিভাগ, শিক্ষার্থী বৃত্তি", new DateOnly(2026, 12, 21), 12500.5m * i
        ]).ToList();
        var table = new ExportTable("Students – শিক্ষার্থী তালিকা", "students", ["Department CSE, batch 2026.", "Exported on 30 Dec 2026, 2:30 PM"],
            [new("Student ID"), new("Name"), new("Remarks"), new("Admitted", ExportColumnKind.Date), new("Paid", ExportColumnKind.Money)], rows);

        var file = Writer().Write(table, ExportFormat.Pdf);

        Assert.Equal("application/pdf", file.ContentType);
        Assert.EndsWith(".pdf", file.FileName, StringComparison.Ordinal);
        Assert.True(file.Content.AsSpan().StartsWith("%PDF"u8));
    }
}
