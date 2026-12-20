using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace UA.Web.UI.Models;

/// <summary>
/// The message after an action, on the page after the redirect (UI-59): success and warnings with a black edge,
/// a warning starting with "Warning:", errors with a red edge.
/// </summary>
public static class StatusMessage
{
    public const string Key = "StatusMessage";

    public const string KindKey = "StatusMessageKind";

    public const string Warning = "Warning";

    public const string Error = "Error";

    public static void SetMessage(this ITempDataDictionary tempData, string message) => tempData[Key] = message;

    public static void SetWarning(this ITempDataDictionary tempData, string message)
    {
        tempData[Key] = message;
        tempData[KindKey] = Warning;
    }

    public static void SetError(this ITempDataDictionary tempData, string message)
    {
        tempData[Key] = message;
        tempData[KindKey] = Error;
    }
}
