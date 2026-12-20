using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc.TagHelpers;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace UA.Web.UI.Infrastructure.TagHelpers;

/// <summary>The four kinds of status label (UI-06). The label always says the state in words.</summary>
public enum LabelState
{
    /// <summary>Active or done: black filled.</summary>
    On,

    /// <summary>Waiting: black outline.</summary>
    Wait,

    /// <summary>Not active: gray.</summary>
    Off,

    /// <summary>Refused, ended, locked or overdue: red outline.</summary>
    Bad
}

/// <summary>
/// UI-06, UI-39, UI-67: <c>&lt;status-label state="Bad"&gt;Locked&lt;/status-label&gt;</c>, the one status label of every module.
/// </summary>
[HtmlTargetElement("status-label")]
public sealed class StatusLabelTagHelper : TagHelper
{
    public LabelState State { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "span";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.AddClass("uas-label", HtmlEncoder.Default);
        output.AddClass($"uas-label-{State.ToString().ToLowerInvariant()}", HtmlEncoder.Default);
    }
}
