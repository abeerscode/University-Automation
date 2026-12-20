using System.Net;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;
using UA.Framework.Options;

namespace UA.Web.UI.Infrastructure.Middleware;

internal static class TrustedProxies
{
    /// <summary>
    /// Behind a proxy every visitor seems to come from its address, and TLS seems to be missing. This takes both from
    /// the headers of the proxies in Site:TrustedProxies, and from no one else (NFR-SEC-01, NFR-SEC-05, Q-08).
    /// </summary>
    public static IApplicationBuilder UseTrustedProxies(this WebApplication app)
    {
        var proxies = app.Services.GetRequiredService<IOptions<SiteOptions>>().Value.TrustedProxies;
        if (proxies.Count == 0)
            return app;

        var options = new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
            ForwardLimit = null // every hop must still be a trusted proxy
        };
        options.KnownProxies.Clear();
        options.KnownIPNetworks.Clear();
        foreach (var proxy in proxies)
        {
            if (IPAddress.TryParse(proxy, out var address))
                options.KnownProxies.Add(address);
            else if (System.Net.IPNetwork.TryParse(proxy, out var network))
                options.KnownIPNetworks.Add(network);
            else
                throw new InvalidOperationException(
                    $"Site:TrustedProxies has the value '{proxy}'. Use an address such as 10.0.0.5 or a network such as 10.0.0.0/24.");
        }

        return app.UseForwardedHeaders(options);
    }
}
