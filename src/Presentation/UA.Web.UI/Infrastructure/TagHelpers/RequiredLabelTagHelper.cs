using System.ComponentModel.DataAnnotations;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc.TagHelpers;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace UA.Web.UI.Infrastructure.TagHelpers;

/// <summary>
/// UI-53: a label for a field with [Required] gets the black star. Runs after the label tag helper of ASP.NET Core.
/// </summary>
[HtmlTargetElement("label", Attributes = "asp-for")]
public sealed class RequiredLabelTagHelper : TagHelper
{
    public override int Order => 10;

    [HtmlAttributeName("asp-for")]
    public ModelExpression For { get; set; } = null!;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        if (For.Metadata.ValidatorMetadata.Any(validator => validator is RequiredAttribute))
            output.AddClass("uas-required", HtmlEncoder.Default);
    }
}
