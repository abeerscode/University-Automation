using UA.Facade.DTO.Common;
using UA.Facade.Rules.Administration;
using UA.Framework.Exceptions;

namespace UA.Facade.Tests.Rules.Administration;

public class ImportTableTests
{
    private static readonly ImportColumn[] Columns = [new("Program", "", ""), new("Seats", "", ""), new("Credits", "", ""), new("Remark", "", "", IsRequired: false)];

    private static IReadOnlyList<ImportRow> Read(params string[][] rows) =>
        ImportTable.Read([.. rows.Select((cells, index) => new ImportFileRow(index + 1, cells))], Columns, maxRows: 5);

    [Fact]
    public void SR15_The_limit_counts_the_rows_below_the_headings()
    {
        string[][] full = [["Batches"], ["Program", "Seats", "Credits"], .. Enumerable.Repeat<string[]>(["CSE", "1", "2"], 5)];

        Assert.Equal(5, Read(full).Count);
        Assert.Contains("more than 5 rows", Assert.Throws<BusinessRuleException>(() => Read([.. full, ["CSE", "1", "2"]])).Message);
    }

    [Fact]
    public void SR18_The_headings_stand_in_any_order_below_the_title_of_the_template()
    {
        var row = Assert.Single(Read(["Batches"], ["Enter the rows"], ["seats", " Credits ", "PROGRAM"], ["120", "1.5", "CSE"]));

        Assert.Equal((4, "CSE", 120, 1.5m, null), (row.RowNo, row.Text("Program"), row.Whole("Seats", 1, 999), row.Number("Credits"), row.Text("Remark")));
        Assert.Empty(row.Problems);
    }

    [Theory]
    [InlineData("no row with the headings", "a,b,c")]
    [InlineData("no column Credits", "Program,Seats")]
    [InlineData("does not know the column Remarks", "Program,Seats,Credits,Remarks")]
    [InlineData("Seats is there twice", "Program,Seats,Credits,seats")]
    [InlineData("no rows", "Program,Seats,Credits")]
    public void SR18_A_file_with_other_columns_is_refused(string expected, string headings) =>
        Assert.Contains(expected, Assert.Throws<BusinessRuleException>(() => Read(headings.Split(','))).Message);

    [Fact]
    public void SR18_A_value_without_a_heading_is_not_lost_silently() =>
        Assert.Contains("Row 2", Assert.Throws<BusinessRuleException>(() => Read(["Program", "Seats", "Credits"], ["CSE", "1", "2", "x"])).Message);

    [Theory]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("1000")]
    [InlineData("-5")]
    [InlineData("12.5")]
    [InlineData("১২০")]
    public void SR18_A_wrong_number_is_reported_with_its_row_and_column(string seats)
    {
        var row = Read(["Program", "Seats", "Credits"], ["CSE", seats, "x"])[0];

        Assert.Null(row.Whole("Seats", 1, 999));
        Assert.Null(row.Number("Credits"));
        Assert.Equal([(2, "Seats", seats), (2, "Credits", "x")], row.Problems.Select(p => (p.RowNo, p.Column, p.Value)));
    }
}
