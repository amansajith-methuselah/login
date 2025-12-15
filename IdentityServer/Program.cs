using IdentityServer;
using IdentityServer.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Duende.IdentityServer.EntityFramework.DbContexts;
using Duende.IdentityServer.EntityFramework.Mappers;
using IdentityServer.Services;
using IdentityServer.Middleware;

var builder = WebApplication.CreateBuilder(args);

// ✅ Load AppSettings from configuration
var appSettings = builder.Configuration.GetSection("AppSettings").Get<IdentityServer.Models.AppSettings>()
                  ?? new IdentityServer.Models.AppSettings();

// ✅ Register as singleton so it can be injected anywhere
builder.Services.AddSingleton(appSettings);

// Add detailed IdentityServer logging
builder.Logging.AddFilter("Duende.IdentityServer.Validation.EndSessionRequestValidator", LogLevel.Debug);
builder.Logging.AddFilter("Duende.IdentityServer.Endpoints.EndSessionEndpoint", LogLevel.Debug);

// ============ ADD THIS BLOCK ============
// Configure Kestrel to listen on all interfaces for multi-tenant subdomain support
builder.WebHost.ConfigureKestrel(serverOptions =>
{
    //serverOptions.ListenAnyIP(7140); // HTTP - listens on all interfaces
    // If you need HTTPS, add:
    serverOptions.ListenAnyIP(7140, listenOptions =>
    {
         listenOptions.UseHttps();
    });
});
// ============ END BLOCK ============

// Add MVC services (instead of just RazorPages)
builder.Services.AddControllersWithViews()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;  // ✅ Added
        options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
    });

// Add CORS to allow React apps to call IdentityServer APIs
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReactApps", policy =>
    {
        policy.SetIsOriginAllowed(origin =>
        {
            if (string.IsNullOrEmpty(origin)) return false;

            try
            {
                var uri = new Uri(origin);

                // ✅ Allow exact React client URL
                if (origin == appSettings.ReactClientUrl) return true;

                // ✅ Allow any tenant subdomain with React port
                var reactPort = new Uri(appSettings.ReactClientUrl).Port;
                if (uri.Host.EndsWith($".{appSettings.BaseDomain}") && uri.Port == reactPort)
                {
                    return true;
                }

                return false;
            }
            catch
            {
                return false;
            }
        })
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials();
    });
});
// ✅ Add this - Enable API explorer for controllers
builder.Services.AddEndpointsApiExplorer();
//Add HTTPContextAccessor for tenant resolution
builder.Services.AddHttpContextAccessor();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

// Add DbContext
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// Configure cookie settings
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "IdentityServer.Cookie";
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.ExpireTimeSpan = TimeSpan.FromHours(2);
    options.SlidingExpiration = true;
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

// Add ASP.NET Core Identity
builder.Services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
{
    // Password settings
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 6;

    // Lockout settings
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers = true;

    // User settings
    options.User.RequireUniqueEmail = true;
})
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// Add IdentityServer
// Add IdentityServer
builder.Services.AddIdentityServer(options =>
{
    options.IssuerUri = null;
    options.Events.RaiseErrorEvents = true;
    options.Events.RaiseInformationEvents = true;
    options.Events.RaiseFailureEvents = true;
    options.Events.RaiseSuccessEvents = true;

    options.Authentication.CookieLifetime = TimeSpan.FromHours(2);
    options.Authentication.CookieSlidingExpiration = true;
})
    .AddConfigurationStore(options =>
    {
        options.ConfigureDbContext = b => b.UseSqlServer(connectionString,
            sql => sql.MigrationsAssembly(typeof(Program).Assembly.FullName));
    })
    .AddOperationalStore(options =>
    {
        options.ConfigureDbContext = b => b.UseSqlServer(connectionString,
            sql => sql.MigrationsAssembly(typeof(Program).Assembly.FullName));
    })
    .AddAspNetIdentity<ApplicationUser>()
    .AddProfileService<CustomProfileService>();  
//Register services
builder.Services.AddScoped<ITenantService, TenantService>();
builder.Services.AddScoped<IDatabaseProvisioningService, DatabaseProvisioningService>();
builder.Services.AddScoped<ITenantManagementService, TenantManagementService>();
builder.Services.AddScoped<IUserManagementService, UserManagementService>();


var app = builder.Build();

// Seed data
await SeedData.EnsureSeedData(app);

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
app.UseCors("AllowReactApps");
app.UseIdentityServer();
app.UseAuthorization();
app.MapControllers();
app.MapDefaultControllerRoute();

// Map MVC controllers
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();