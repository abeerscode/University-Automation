using Microsoft.AspNetCore.Razor.TagHelpers;

namespace UA.Web.UI.Infrastructure.TagHelpers;

/// <summary>
/// UI-51, UI-67: the confirmation of a dangerous action, on a page of its own and inside the page's form:
/// <code>
/// &lt;form method="post"&gt;
///     &lt;confirmation effect="Rahim can no longer sign in." button="Deactivate the account" cancel-url="..."&gt;
///         hidden fields and the reason field
///     &lt;/confirmation&gt;
/// &lt;/form&gt;
/// </code>
/// It shows what will happen, then the fields, then the filled red button and Cancel.
/// </summary>
[HtmlTargetElement("confirmation")]
public sealed class ConfirmationTagHelper : TagHelper
{
    /// <summary>What will happen, in a sentence or two.</summary>
    public string Effect { get; set; } = "";

    /// <summary>The text of the red button, which names what really happens (UI-47).</summary>
    public string Button { get; set; } = "";

    public string CancelUrl { get; set; } = "";

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        var fields = await output.GetChildContentAsync();
        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", "uas-confirmation uas-form");
        output.Content.AppendHtml("<div class=\"uas-message\">").Append(Effect).AppendHtml("</div>")
            .AppendHtml(fields)
            .AppendHtml("<div class=\"d-flex flex-wrap gap-2 mt-3 uas-form-buttons\">")
            .AppendHtml("<button type=\"submit\" class=\"btn btn-danger\">").Append(Button).AppendHtml("</button>")
            .AppendHtml("<a class=\"btn btn-link\" href=\"").Append(CancelUrl).AppendHtml("\">Cancel</a>")
            .AppendHtml("</div>");
    }
}
