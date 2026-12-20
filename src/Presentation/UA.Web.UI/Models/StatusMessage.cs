using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace UA.Web.UI.Models;

/// <summary>The line that confirms a saved change on the page after the redirect.</summary>
public static class StatusMessage
{
    public const string Key = "StatusMessage";

    public static void SetMessage(this ITempDataDictionary tempData, string message) => tempData[Key] = message;
}
