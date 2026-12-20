using Microsoft.AspNetCore.Razor.TagHelpers;

namespace UA.Web.UI.Infrastructure.TagHelpers;

/// <summary>
/// UI-43, UI-67: <c>&lt;empty-list&gt;No account matches. Change the filters.&lt;/empty-list&gt;</c>, the gray sentence of an
/// empty list, which says why it is empty and what to do.
/// </summary>
[HtmlTargetElement("empty-list")]
public sealed class EmptyListTagHelper : TagHelper
{
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "p";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", "uas-empty");
    }
}
