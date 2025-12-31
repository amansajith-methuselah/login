using BffServer.Middleware;
using BffServer.Services;
using BffServer.Handlers;
using Duende.AccessTokenManagement.OpenIdConnect;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ✅ Load AppSettings from configuration
var appSettings = builder.Configuration.GetSection("AppSettings").Get<BffServer.Models.AppSettings>()
                  ?? new BffServer.Models.AppSettings();

// ✅ ADD DATABASE CONTEXT FOR TENANT LOOKUP
builder.Services.AddDbContext<BffServer.Data.BffDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ✅ Register as singleton
builder.Services.AddSingleton(appSettings);

builder.WebHost.ConfigureKestrel(serverOptions =>
{
    serverOptions.ListenAnyIP(5001, listenOptions =>
    {
        listenOptions.UseHttps();
    });
});

// Add MVC services
builder.Services.AddControllersWithViews();

// Add HttpContextAccessor and Tenant Service for multi-tenancy
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITenantService, TenantService>();

// ✅ Register the TenantAwareBackchannelHandler
builder.Services.AddTransient<TenantAwareBackchannelHandler>();

// Add session support
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});

// ✅ ADD THIS LINE - Server-side token management
builder.Services.AddOpenIdConnectAccessTokenManagement();

// Configure cookie authentication
builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = "Cookies";
    options.DefaultChallengeScheme = "oidc";
    options.DefaultSignOutScheme = "oidc";
})
.AddCookie("Cookies", options =>
{
    options.Cookie.Name = "__Host-bff";
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
})
.AddOpenIdConnect("oidc", options =>
{
    // These will be overridden dynamically per request
    // Set defaults that will work for non-tenant requests
    options.Authority = "https://localhost:7140";
    options.ClientId = "bff-client";
    options.ClientSecret = "secret";
    options.ResponseType = "code";
    options.ResponseMode = "query";

    options.GetClaimsFromUserInfoEndpoint = true;
    options.MapInboundClaims = false;
    options.SaveTokens = false;

    options.Scope.Clear();
    options.Scope.Add("openid");
    options.Scope.Add("profile");
    options.Scope.Add("email");
    options.Scope.Add("phone");
    options.Scope.Add("custom.profile");
    options.Scope.Add("roles");
    options.Scope.Add("api1");
    options.Scope.Add("offline_access");

    options.TokenValidationParameters.NameClaimType = "name";
    options.TokenValidationParameters.RoleClaimType = "role";
    options.ClaimActions.MapJsonKey("role", "role");
    options.RequireHttpsMetadata = true;

    // Set callback paths
    options.CallbackPath = "/signin-oidc";
    options.SignedOutCallbackPath = "/signout-callback-oidc";

    // ✅ CRITICAL: Use custom backchannel handler for tenant-aware requests
    options.BackchannelHttpHandler = builder.Services.BuildServiceProvider().GetRequiredService<TenantAwareBackchannelHandler>();

    // DYNAMIC TENANT CONFIGURATION
    options.Events.OnRedirectToIdentityProvider = context =>
    {
        var httpContext = context.HttpContext;
        var tenantService = httpContext.RequestServices.GetRequiredService<ITenantService>();
        var tenantId = tenantService.GetCurrentTenantId();

        if (!string.IsNullOrEmpty(tenantId))
        {
            // Override Authority and ClientId based on tenant
            var tenantAuthority = tenantService.GetTenantAuthority(tenantId);
            var tenantClientId = tenantService.GetTenantClientId(tenantId);

            // CRITICAL: Set both the IssuerAddress AND the ClientId in ProtocolMessage
            context.ProtocolMessage.IssuerAddress = $"{tenantAuthority}/connect/authorize";
            context.ProtocolMessage.ClientId = tenantClientId;

            // Also update options for token redemption
            context.Options.Authority = tenantAuthority;
            context.Options.ClientId = tenantClientId;

            var logger = httpContext.RequestServices.GetRequiredService<ILogger<Program>>();
            logger.LogInformation("BFF redirecting to IdentityServer - Tenant: {TenantId}, Authority: {Authority}, ClientId: {ClientId}",
                tenantId, tenantAuthority, tenantClientId);

            // ✅ FIXED: Set redirect URI using domain, not GUID
            if (string.IsNullOrEmpty(context.Properties.RedirectUri))
            {
                var domain = tenantService.GetCurrentDomain();
                if (!string.IsNullOrEmpty(domain))
                {
                    context.Properties.RedirectUri = $"https://{domain}:3000";
                }
            }
        }

        return Task.CompletedTask;
    };

    options.Events.OnTicketReceived = context =>
    {
        var httpContext = context.HttpContext;
        var tenantService = httpContext.RequestServices.GetRequiredService<ITenantService>();
        var tenantId = tenantService.GetCurrentTenantId();

        if (!string.IsNullOrEmpty(tenantId))
        {
            // ✅ FIXED: After successful authentication, redirect using domain, not GUID
            var domain = tenantService.GetCurrentDomain();
            if (!string.IsNullOrEmpty(domain))
            {
                context.Properties.RedirectUri = $"https://{domain}:3000";

                var logger = httpContext.RequestServices.GetRequiredService<ILogger<Program>>();
                logger.LogInformation("BFF authentication successful for tenant {TenantId}, redirecting to {RedirectUri}",
                    tenantId, context.Properties.RedirectUri);
            }
        }

        return Task.CompletedTask;
    };

    // ADD THIS NEW EVENT HANDLER - fires BEFORE token validation
    options.Events.OnMessageReceived = context =>
    {
        // Only process on callback (when we have a code)
        if (context.Request.Path == options.CallbackPath && context.Request.Query.ContainsKey("code"))
        {
            var httpContext = context.HttpContext;
            var tenantService = httpContext.RequestServices.GetRequiredService<ITenantService>();
            var tenantId = tenantService.GetCurrentTenantId();

            if (!string.IsNullOrEmpty(tenantId))
            {
                var tenantAuthority = tenantService.GetTenantAuthority(tenantId);
                var tenantClientId = tenantService.GetTenantClientId(tenantId);

                // Update options for token redemption
                context.Options.Authority = tenantAuthority;
                context.Options.ClientId = tenantClientId;
                context.Options.ClientSecret = "secret";

                // ✅ CRITICAL: Force configuration reload with new Authority
                context.Options.Configuration = null;

                // Update validation parameters
                context.Options.TokenValidationParameters.ValidAudience = tenantClientId;
                context.Options.TokenValidationParameters.ValidIssuer = tenantAuthority;

                var logger = httpContext.RequestServices.GetRequiredService<ILogger<Program>>();
                logger.LogInformation("BFF MessageReceived: Updated Authority to {Authority} and cleared Configuration for tenant {TenantId}",
                    tenantAuthority, tenantId);
            }
        }

        return Task.CompletedTask;
    };

    // ADD THIS - Handle logout redirects to use tenant-aware IdentityServer
    options.Events.OnRedirectToIdentityProviderForSignOut = context =>
    {
        var httpContext = context.HttpContext;
        var tenantService = httpContext.RequestServices.GetRequiredService<ITenantService>();
        var tenantId = tenantService.GetCurrentTenantId();

        if (!string.IsNullOrEmpty(tenantId))
        {
            var tenantAuthority = tenantService.GetTenantAuthority(tenantId);
            var tenantClientId = tenantService.GetTenantClientId(tenantId);

            context.ProtocolMessage.IssuerAddress = $"{tenantAuthority}/connect/endsession";
            context.ProtocolMessage.ClientId = tenantClientId;

            // ✅ FIXED: Use domain for logout callback, not GUID
            var protocol = appSettings.UseHttps ? "https" : "http";
            var domain = tenantService.GetCurrentDomain();
            var bffSignoutCallback = !string.IsNullOrEmpty(domain)
                ? $"{protocol}://{domain}:{appSettings.Port}/logout-complete"
                : $"{protocol}://localhost:{appSettings.Port}/logout-complete";

            context.ProtocolMessage.PostLogoutRedirectUri = bffSignoutCallback;

            context.Options.Authority = tenantAuthority;
            context.Options.ClientId = tenantClientId;

            var logger = httpContext.RequestServices.GetRequiredService<ILogger<Program>>();
            logger.LogInformation("BFF logout redirect to IdentityServer - Tenant: {TenantId}, Authority: {Authority}, ClientId: {ClientId}, PostLogoutRedirectUri: {PostLogoutRedirectUri}",
                tenantId, tenantAuthority, tenantClientId, bffSignoutCallback);

            logger.LogInformation("BFF logout - IdTokenHint present: {HasIdToken}",
                !string.IsNullOrEmpty(context.ProtocolMessage.IdTokenHint));
        }

        return Task.CompletedTask;
    };
});

// Add BFF services
builder.Services.AddBff();

// Add authorization
builder.Services.AddAuthorization();

// Add HttpClient factory
builder.Services.AddHttpClient();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReactApp", policy =>
    {
        policy.SetIsOriginAllowed(origin =>
        {
            // Allow localhost and any tenant subdomain on port 3000
            if (string.IsNullOrEmpty(origin))
                return false;

            var uri = new Uri(origin);

            // Allow localhost:3000
            if (uri.Host == "localhost" && uri.Port == 3000)
                return true;

            // Allow any *.localhost:3000 subdomain
            if (uri.Host.EndsWith(".localhost") && uri.Port == 3000)
                return true;

            return false;
        })
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials();
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseMiddleware<TenantMiddleware>();

// Enable CORS
app.UseCors("AllowReactApp");

// Add session before authentication
app.UseSession();

// Important: Order matters!
app.UseAuthentication();
app.UseBff();
app.UseAuthorization();

// Map MVC controllers
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// BFF management endpoints (login, logout, user info, etc.)
app.MapBffManagementEndpoints();

// Add endpoint to handle post-logout callback from IdentityServer
app.MapGet("/logout-complete", async (HttpContext context) =>
{
    var tenantService = context.RequestServices.GetRequiredService<ITenantService>();
    var dbContext = context.RequestServices.GetRequiredService<BffServer.Data.BffDbContext>();
    var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();

    // Clear any remaining authentication state
    await context.SignOutAsync("Cookies");

    var tenantId = tenantService.GetCurrentTenantId();
    var domain = tenantService.GetCurrentDomain();

    logger.LogInformation("BFF logout-complete - TenantId: {TenantId}, Domain: {Domain}, Host: {Host}",
        tenantId ?? "null", domain ?? "null", context.Request.Host.ToString());

    // Fallback: Extract from request host
    if (string.IsNullOrEmpty(domain))
    {
        var host = context.Request.Host.Host;
        var parts = host.Split('.');

        if (parts.Length > 1)
        {
            var subdomain = parts[0];

            if (!new[] { "www", "api", "localhost" }.Contains(subdomain.ToLowerInvariant()))
            {
                // Check if it's a GUID
                if (Guid.TryParse(subdomain, out _))
                {
                    logger.LogInformation("Detected GUID in host, looking up by TenantId: {TenantId}", subdomain);

                    var tenant = await dbContext.Tenants
                        .Where(t => t.TenantId == subdomain && t.IsActive)
                        .FirstOrDefaultAsync();

                    if (tenant != null)
                    {
                        domain = tenant.Domain;
                        logger.LogInformation("Found domain: {Domain} for GUID: {TenantId}", domain, subdomain);
                    }
                }
                else
                {
                    domain = $"{subdomain}.localhost";
                    logger.LogInformation("Extracted domain: {Domain}", domain);
                }
            }
        }
    }

    if (!string.IsNullOrEmpty(domain))
    {
        var reactUri = $"https://{domain}:3000";
        logger.LogInformation("Redirecting to: {ReactUri}", reactUri);
        return Results.Redirect(reactUri);
    }

    logger.LogWarning("No tenant context, redirecting to localhost:3000");
    return Results.Redirect("https://localhost:3000");
}).AllowAnonymous();

// Fallback for SPA
app.MapFallbackToFile("index.html");

app.Run();