using UA.Framework.Security;
using UA.Web.UI.Infrastructure.Navigation;

namespace UA.Web.UI.Infrastructure.Middleware;

/// <summary>Tells the audit log from where and in which module a request acts (FR-SEC-07). It needs the route.</summary>
internal sealed class AuditContextMiddleware(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext context, AuditContext auditContext)
    {
        auditContext.SourceAddress = context.Connection.RemoteIpAddress?.ToString();
        auditContext.ModuleCode = AreaNavigation.Links
            .FirstOrDefault(link => link.Area == context.GetRouteValue("area") as string)?.ModuleCode;
        return next(context);
    }
}
