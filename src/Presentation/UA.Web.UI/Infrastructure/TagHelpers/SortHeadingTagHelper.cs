using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using UA.Framework.Common;

namespace UA.Web.UI.Infrastructure.TagHelpers;

/// <summary>
/// UI-40, UI-67: <c>&lt;th scope="col" uas-sort="name"&gt;Name&lt;/th&gt;</c>, a heading that sorts the list. A second click turns the
/// direction round. The filters stay, and the list starts again on its first page.
/// </summary>
[HtmlTargetElement("th", Attributes = ColumnAttribute)]
public sealed class SortHeadingTagHelper : TagHelper
{
    public const string ColumnParameter = "sort";
    public const string DirectionParameter = "dir";

    private const string ColumnAttribute = "uas-sort";

    /// <summary>The name of the column for the service of the list.</summary>
    [HtmlAttributeName(ColumnAttribute)]
    public string Column { get; set; } = "";

    /// <summary>Set on the column that sorts the list when nothing is chosen.</summary>
    [HtmlAttributeName("uas-sort-default")]
    public bool IsDefault { get; set; }

    [HtmlAttributeNotBound]
    [ViewContext]
    public ViewContext ViewContext { get; set; } = null!;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        var request = ViewContext.HttpContext.Request;
        var chosen = request.Query[ColumnParameter].ToString();
        var isCurrent = chosen.Length == 0 ? IsDefault : chosen == Column;
        var isDescending = isCurrent && chosen.Length > 0 && request.Query[DirectionParameter] == SortOrder.Down;
        if (isCurrent)
            output.Attributes.SetAttribute("aria-sort", isDescending ? "descending" : "ascending");

        var query = new QueryBuilder(request.Query.Where(q => !IsReplaced(q.Key))) { { ColumnParameter, Column } };
        if (isCurrent && !isDescending)
            query.Add(DirectionParameter, SortOrder.Down);
        var link = new TagBuilder("a");
        link.AddCssClass("uas-sort");
        link.Attributes["href"] = request.PathBase + request.Path + query.ToQueryString();
        using var start = new StringWriter();
        link.RenderStartTag().WriteTo(start, HtmlEncoder.Default);
        output.PreContent.SetHtmlContent(start.ToString());
        output.PostContent.SetHtmlContent("</a>");
    }

    private static bool IsReplaced(string key) => new[] { ColumnParameter, DirectionParameter, "page" }.Contains(key, StringComparer.OrdinalIgnoreCase);
}
