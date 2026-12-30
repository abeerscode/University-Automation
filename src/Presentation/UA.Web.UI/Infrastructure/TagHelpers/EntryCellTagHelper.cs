using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace UA.Web.UI.Infrastructure.TagHelpers;

/// <summary>
/// UI-45, UI-67: <c>&lt;entry-cell name="Rows[0].Marks" value="@row.Marks" max="40" decimals="2" label="Attendance of Rahim Uddin" /&gt;</c>,
/// one number field of a large entry table (<c>uas-entry-table</c>). <c>entry-table.js</c> moves with the keys and marks a wrong value at
/// once. The service checks every value again; what it refuses is in the model state and shows here.
/// </summary>
[HtmlTargetElement("entry-cell", TagStructure = TagStructure.WithoutEndTag)]
public sealed class EntryCellTagHelper : TagHelper
{
    public string Name { get; set; } = "";

    public decimal? Value { get; set; }

    public decimal Min { get; set; }

    public decimal Max { get; set; }

    /// <summary>The most digits after the point; 0 for whole numbers.</summary>
    public int Decimals { get; set; }

    /// <summary>What the field is, for a screen reader: the column and the student.</summary>
    public string Label { get; set; } = "";

    [HtmlAttributeNotBound]
    [ViewContext]
    public ViewContext ViewContext { get; set; } = null!;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ViewContext.ViewData.ModelState.TryGetValue(Name, out var state);
        var error = state?.Errors.FirstOrDefault()?.ErrorMessage;
        var id = TagBuilder.CreateSanitizedId(Name, "_");

        var input = new TagBuilder("input") { TagRenderMode = TagRenderMode.SelfClosing };
        input.AddCssClass("form-control form-control-sm text-end");
        if (error is not null)
            input.AddCssClass("input-validation-error");
        input.MergeAttributes(new Dictionary<string, string?>
        {
            ["type"] = "text", ["inputmode"] = Decimals > 0 ? "decimal" : "numeric", ["autocomplete"] = "off", ["id"] = id, ["name"] = Name,
            ["value"] = state?.AttemptedValue ?? Value?.ToString(Decimals > 0 ? "0." + new string('0', Decimals) : "0", CultureInfo.InvariantCulture),
            ["aria-label"] = Label, ["aria-describedby"] = id + "_error", ["aria-invalid"] = error is null ? "false" : "true",
            ["data-uas-min"] = Text(Min), ["data-uas-max"] = Text(Max), ["data-uas-decimals"] = Text(Decimals)
        });
        var message = new TagBuilder("span");
        message.AddCssClass("field-validation-error");
        message.Attributes["id"] = id + "_error";
        message.InnerHtml.Append(error ?? "");

        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", "uas-entry-cell");
        output.Content.AppendHtml(input).AppendHtml(message);
    }

    private static string Text(decimal number) => number.ToString("0.##", CultureInfo.InvariantCulture);
}
