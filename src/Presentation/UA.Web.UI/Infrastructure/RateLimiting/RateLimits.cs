using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using UA.Web.UI.Models;

namespace UA.Web.UI.Infrastructure.RateLimiting;

/// <summary>NFR-SEC-05: 10 requests per minute per address on the actions that can be used to guess or to flood.</summary>
public static class RateLimits
{
    /// <summary>Put it on the POST actions of sign-in and password reset, the result search and the document verification.</summary>
    public const string PerAddress = "PerAddress";

    private const int RequestsPerMinute = 10;

    public static IServiceCollection AddUasRateLimiting(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(PerAddress, context => RateLimitPartition.GetSlidingWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new SlidingWindowRateLimiterOptions
                {
                    PermitLimit = RequestsPerMinute,
                    Window = TimeSpan.FromMinutes(1),
                    SegmentsPerWindow = 6
                }));
            options.OnRejected = (context, _) => new ValueTask(ShowMessageAsync(context.HttpContext));
        });

    private static Task ShowMessageAsync(HttpContext context) => new ViewResult
    {
        ViewName = "Message",
        StatusCode = StatusCodes.Status429TooManyRequests,
        ViewData = new ViewDataDictionary(
            context.RequestServices.GetRequiredService<IModelMetadataProvider>(), new ModelStateDictionary())
        {
            Model = new MessageViewModel("Too many attempts",
                "Too many requests came from your network address. Wait one minute and try again.")
        }
    }.ExecuteResultAsync(new ActionContext(context, context.GetRouteData(), new ActionDescriptor()));
}
