using BffServer.Services;
using System.Net.Security;

namespace BffServer.Handlers;

public class TenantAwareBackchannelHandler : DelegatingHandler
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<TenantAwareBackchannelHandler> _logger;

    public TenantAwareBackchannelHandler(
        IHttpContextAccessor httpContextAccessor,
        ILogger<TenantAwareBackchannelHandler> logger)
    {
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;

        // ✅ Disable SSL validation for localhost subdomains (development only)
        var handler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = (message, cert, chain, errors) =>
            {
                // Accept all localhost certificates (development only)
                if (message.RequestUri?.Host.EndsWith(".localhost") == true ||
                    message.RequestUri?.Host == "localhost")
                {
                    return true;
                }

                return errors == SslPolicyErrors.None;
            }
        };

        InnerHandler = handler;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var httpContext = _httpContextAccessor.HttpContext;

        if (httpContext != null && request.RequestUri != null)
        {
            var tenantService = httpContext.RequestServices.GetService<ITenantService>();
            var tenantId = tenantService?.GetCurrentTenantId();

            if (!string.IsNullOrEmpty(tenantId) && request.RequestUri.Port == 7140)
            {
                var tenantAuthority = tenantService!.GetTenantAuthority(tenantId);
                var tenantUri = new Uri(tenantAuthority);

                // ✅ CRITICAL: Preserve tenant-specific subdomain in ALL requests to IdentityServer
                // Only replace if current host doesn't match the expected tenant host
                if (request.RequestUri.Host != tenantUri.Host)
                {
                    var newUri = new UriBuilder(request.RequestUri)
                    {
                        Host = tenantUri.Host,
                        Port = tenantUri.Port
                    }.Uri;

                    _logger.LogInformation("BFF Backchannel: Redirected {OriginalUri} to {NewUri}",
                        request.RequestUri, newUri);

                    request.RequestUri = newUri;
                }
            }
        }

        return await base.SendAsync(request, cancellationToken);
    }
}