using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.RateLimiting;
using UA.Web.UI.Models;

namespace UA.Web.UI.Infrastructure.RateLimiting;

/// <summary>The limits of NFR-SEC-05, as ADR-0012 applies them.</summary>
public static class RateLimits
{
    /// <summary>10 a minute per address. For the new password, the code at sign-in, the result search and the document verification.</summary>
    public const string PerAddress = "PerAddress";

    /// <summary>
    /// 10 a minute per address and user name together, and 300 a minute per address, so that a computer lab behind one
    /// address can sign in. For POST actions with a "UserName" field.
    /// </summary>
    public const string PerUserName = "PerUserName";

    /// <summary>300 a minute per address, for the messages of a payment gateway: they all come from the few addresses of the gateway.</summary>
    public const string PerGateway = "PerGateway";

    /// <summary>The form is read before the limit is checked, so a large one must not cost anything.</summary>
    private const int MaxFormBytes = 16 * 1024;

    private const int RequestsPerMinute = 10;
    private const int RequestsPerMinuteForAllUserNames = 300;

    private static readonly object UserNameKey = new();

    public static IServiceCollection AddUasRateLimiting(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context => IsPerUserName(context)
                ? PerMinute(Address(context), RequestsPerMinuteForAllUserNames)
                : RateLimitPartition.GetNoLimiter(""));
            options.AddPolicy(PerAddress, context => PerMinute(Address(context), RequestsPerMinute));
            options.AddPolicy(PerGateway, context => PerMinute(Address(context), RequestsPerMinuteForAllUserNames));
            options.AddPolicy(PerUserName, context =>
                PerMinute($"{Address(context)} {context.Items[UserNameKey]}", RequestsPerMinute));
            options.OnRejected = (context, _) => new ValueTask(ShowMessageAsync(context.HttpContext));
        });

    /// <summary>Use it in place of UseRateLimiter: the limiter cannot read a form by itself.</summary>
    public static IApplicationBuilder UseUasRateLimiting(this IApplicationBuilder app) => app
        .Use(async (context, next) =>
        {
            if (IsPerUserName(context))
                context.Items[UserNameKey] = await ReadUserNameAsync(context.Request);
            await next(context);
        })
        .UseRateLimiter();

    private static bool IsPerUserName(HttpContext context) =>
        context.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName == PerUserName;

    private static string Address(HttpContext context) => context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    private static async Task<string> ReadUserNameAsync(HttpRequest request)
    {
        if (!request.HasFormContentType)
            return "";
        if (request.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } bodySize)
            bodySize.MaxRequestBodySize = MaxFormBytes;
        try
        {
            var form = await request.ReadFormAsync(request.HttpContext.RequestAborted);
            return form["UserName"].ToString().Trim().ToUpperInvariant();
        }
        catch (InvalidDataException)
        {
            return ""; // a broken form; the action refuses it
        }
    }

    private static RateLimitPartition<string> PerMinute(string key, int requests) =>
        RateLimitPartition.GetSlidingWindowLimiter(key, _ => new SlidingWindowRateLimiterOptions
        {
            PermitLimit = requests,
            Window = TimeSpan.FromMinutes(1),
            SegmentsPerWindow = 6
        });

    private static Task ShowMessageAsync(HttpContext context) => new ViewResult
    {
        ViewName = "Message",
        StatusCode = StatusCodes.Status429TooManyRequests,
        ViewData = new ViewDataDictionary(
            context.RequestServices.GetRequiredService<IModelMetadataProvider>(), new ModelStateDictionary())
        {
            Model = new MessageViewModel("Too many attempts",
                "Too many requests came from your network address in a short time. Wait one minute and try again.")
        }
    }.ExecuteResultAsync(new ActionContext(context, context.GetRouteData(), new ActionDescriptor()));
}
