using System.Globalization;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.AspNetCore.Routing;
using UA.Web.UI.Infrastructure.TagHelpers;

namespace UA.Web.UI.Tests;

/// <summary>The shared parts that write their own HTML (UI-67). They need no site and no database.</summary>
public class SharedPartTests
{
    [Theory]
    [InlineData("?Text=a&page=3", true, "aria-sort=\"ascending\"", "/list?Text=a&amp;sort=name&amp;dir=desc")] // the usual order of the list
    [InlineData("?sort=name&dir=desc", true, "aria-sort=\"descending\"", "/list?sort=name")]
    [InlineData("?sort=status&Text=a", true, null, "/list?Text=a&amp;sort=name")] // another column sorts now
    [InlineData("?dir=desc", true, "aria-sort=\"ascending\"", "/list?sort=name&amp;dir=desc")] // no column is chosen
    [InlineData("", false, null, "/list?sort=name")]
    public void UI40_A_heading_sorts_and_turns_the_direction_round(string query, bool isDefault, string? state, string link)
    {
        var context = NewContext();
        (context.HttpContext.Request.Path, context.HttpContext.Request.QueryString) = ("/list", new QueryString(query));

        var html = Render("th", new SortHeadingTagHelper { ViewContext = context, Column = "name", IsDefault = isDefault }, "Name");

        Assert.Contains($"href=\"{link}\">Name</a>", html, StringComparison.Ordinal);
        if (state is null)
            Assert.DoesNotContain("aria-sort", html, StringComparison.Ordinal);
        else
            Assert.Contains(state, html, StringComparison.Ordinal);
    }

    [Fact]
    public void UI45_An_entry_field_carries_its_limits_and_the_stored_mark()
    {
        var html = Render("entry-cell", NewCell(NewContext()));

        Assert.All(["name=\"Rows[0].Marks\"", "id=\"Rows_0__Marks\"", "value=\"9.50\"", "data-uas-max=\"10\"", "data-uas-decimals=\"2\"", "aria-label=\"Attendance of Rahim\""],
            part => Assert.Contains(part, html, StringComparison.Ordinal));
        Assert.DoesNotContain("input-validation-error", html, StringComparison.Ordinal);
    }

    [Fact]
    public void UI45_A_refused_value_stays_in_the_field_with_its_message()
    {
        var context = NewContext();
        context.ViewData.ModelState.SetModelValue("Rows[0].Marks", new ValueProviderResult("11", CultureInfo.InvariantCulture));
        context.ViewData.ModelState.AddModelError("Rows[0].Marks", "At most 10 <marks>.");

        var html = Render("entry-cell", NewCell(context));

        Assert.All(["value=\"11\"", "input-validation-error", "aria-invalid=\"true\"", "At most 10 &lt;marks&gt;."], part => Assert.Contains(part, html, StringComparison.Ordinal));
    }

    private static EntryCellTagHelper NewCell(ViewContext context) =>
        new() { ViewContext = context, Name = "Rows[0].Marks", Value = 9.5m, Max = 10, Decimals = 2, Label = "Attendance of Rahim" };

    private static ViewContext NewContext() => new()
    {
        HttpContext = new DefaultHttpContext(), RouteData = new RouteData(), ActionDescriptor = new ActionDescriptor(),
        ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary())
    };

    private static string Render(string tag, TagHelper helper, string content = "")
    {
        var output = new TagHelperOutput(tag, [], (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));
        output.Content.SetContent(content);
        helper.Process(new TagHelperContext([], new Dictionary<object, object>(), "test"), output);
        using var writer = new StringWriter();
        output.WriteTo(writer, HtmlEncoder.Default);
        return writer.ToString();
    }
}
