using UA.Facade.Rules.Common;

namespace UA.Facade.Tests.Rules.Common;

public class FileContentTests
{
    [Theory]
    [InlineData("255044462D312E37", "application/pdf")]
    [InlineData("FFD8FFE000104A46", "image/jpeg")]
    [InlineData("89504E470D0A1A0A", "image/png")]
    [InlineData("3C68746D6C3E", null)] // <html>
    [InlineData("4D5A9000", null)] // a Windows program
    [InlineData("89504E47", null)]
    [InlineData("", null)]
    public void SR20_The_type_comes_from_the_content(string hex, string? contentType) =>
        Assert.Equal(contentType, FileContent.DetectType(Convert.FromHexString(hex)));

    [Theory]
    [InlineData("a,b\n1,2", "text/csv")]
    [InlineData("\uFEFFনাম,b\r\nরহিম,2\r\n", "text/csv")]
    [InlineData("a,b", null)] // one line is no table
    [InlineData("a;b\n1;2", null)]
    [InlineData("a,b\n1,\0", null)]
    public void SR18_A_text_with_commas_and_lines_is_a_csv_file(string text, string? contentType) =>
        Assert.Equal(contentType, FileContent.DetectType(System.Text.Encoding.UTF8.GetBytes(text)));

    [Fact]
    public void SR18_A_text_that_is_not_utf8_is_no_csv_file() =>
        Assert.Null(FileContent.DetectType([(byte)'a', (byte)',', 0xE9, (byte)'\n']));

    [Theory]
    [InlineData("xl/workbook.xml", FileContent.Excel)]
    [InlineData("word/document.xml", null)]
    public void SR18_An_excel_file_is_an_archive_with_a_workbook(string entry, string? contentType)
    {
        using var stream = new MemoryStream();
        using (var archive = new System.IO.Compression.ZipArchive(stream, System.IO.Compression.ZipArchiveMode.Create, leaveOpen: true))
            archive.CreateEntry(entry);

        Assert.Equal(contentType, FileContent.DetectType(stream.ToArray()));
        Assert.Null(FileContent.DetectType(stream.ToArray().AsSpan(0, 10)));
    }
}
