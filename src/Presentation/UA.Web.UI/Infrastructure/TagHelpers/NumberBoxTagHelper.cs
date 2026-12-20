using Microsoft.AspNetCore.Razor.TagHelpers;

namespace UA.Web.UI.Infrastructure.TagHelpers;

/// <summary>
/// UI-26, UI-67: <c>&lt;number-box label="Active users" value="4,812" href="..." /&gt;</c>, a box with a small gray label and
/// a large bold number. With href the whole box is a link.
/// </summary>
[HtmlTargetElement("number-box", TagStructure = TagStructure.WithoutEndTag)]
public sealed class NumberBoxTagHelper : TagHelper
{
    public string Label { get; set; } = "";

    public string Value { get; set; } = "";

    public string? Href { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = Href is null ? "div" : "a";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", "uas-box uas-number-box h-100");
        if (Href is not null)
            output.Attributes.SetAttribute("href", Href);
        output.Content.AppendHtml("<div class=\"uas-stat-label\">").Append(Label).AppendHtml("</div>")
            .AppendHtml("<div class=\"uas-stat-value\">").Append(Value).AppendHtml("</div>");
    }
}
