using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Core.Infrastructure;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using UA.Web.UI.Models;

namespace UA.Web.UI.Infrastructure.Filters;

/// <summary>
/// Explains a refused antiforgery token, which otherwise is an empty page (NFR-USA-04). It happens when a form stays
/// open while the session ends, or when the user signs in or out in another tab.
/// </summary>
internal sealed class ExpiredFormFilter(IModelMetadataProvider metadataProvider) : IAlwaysRunResultFilter
{
    public void OnResultExecuting(ResultExecutingContext context)
    {
        if (context.Result is not IAntiforgeryValidationFailedResult)
            return;

        context.Result = new ViewResult
        {
            ViewName = "Message",
            StatusCode = StatusCodes.Status400BadRequest,
            ViewData = new ViewDataDictionary(metadataProvider, new ModelStateDictionary())
            {
                Model = new MessageViewModel("This page is out of date",
                    "Nothing was saved, because you signed in or out, or your session ended, after the page was opened. Sign in if needed, open the page again and repeat the step.")
            }
        };
    }

    public void OnResultExecuted(ResultExecutedContext context)
    {
    }
}
