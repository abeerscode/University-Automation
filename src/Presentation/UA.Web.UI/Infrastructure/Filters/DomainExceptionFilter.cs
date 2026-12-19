using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using UA.Framework.Exceptions;
using UA.Web.UI.Models;

namespace UA.Web.UI.Infrastructure.Filters;

/// <summary>
/// Turns Facade exceptions into pages, so controllers do not catch them. A broken rule or a concurrent edit on a
/// posted form shows the form again with what the user typed and the message as a model error; the form's view must
/// carry the action's name. Anything else gets a message page.
/// </summary>
internal sealed class DomainExceptionFilter(IModelMetadataProvider metadataProvider) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var executed = await next();
        if (executed.Exception is null || executed.ExceptionHandled)
            return;

        IActionResult? result = executed.Exception switch
        {
            BusinessRuleException e => FormOrMessage(
                context, "This action is not allowed", e.Message, StatusCodes.Status422UnprocessableEntity),
            ConcurrencyException e => FormOrMessage(
                context, "The record has changed", e.Message, StatusCodes.Status409Conflict),
            NotFoundException e => Message(context, "Not found", e.Message, StatusCodes.Status404NotFound),
            AccessDeniedException => new ForbidResult(),
            _ => null
        };

        if (result is null)
            return;

        executed.Result = result;
        executed.ExceptionHandled = true;
    }

    private ViewResult FormOrMessage(ActionExecutingContext context, string title, string message, int statusCode)
    {
        var form = HttpMethods.IsPost(context.HttpContext.Request.Method)
            ? context.ActionArguments.Values.FirstOrDefault(IsViewModel)
            : null;
        if (form is null)
            return Message(context, title, message, statusCode);

        context.ModelState.AddModelError(string.Empty, message);
        return new ViewResult { ViewData = ViewData(context, form) };
    }

    private ViewResult Message(ActionExecutingContext context, string title, string message, int statusCode) => new()
    {
        ViewName = "Message",
        ViewData = ViewData(context, new MessageViewModel(title, message)),
        StatusCode = statusCode
    };

    private ViewDataDictionary ViewData(ActionExecutingContext context, object model) =>
        new(metadataProvider, context.ModelState) { Model = model };

    private static bool IsViewModel(object? argument) =>
        argument?.GetType().Namespace?.StartsWith("UA.Web.UI.", StringComparison.Ordinal) == true;
}
