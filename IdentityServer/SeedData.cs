using Duende.IdentityServer.EntityFramework.DbContexts;
using Duende.IdentityServer.EntityFramework.Mappers;
using IdentityServer.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace IdentityServer;

public class SeedData
{
    public static async Task EnsureSeedData(WebApplication app)
    {
        using (var scope = app.Services.GetRequiredService<IServiceScopeFactory>().CreateScope())
        {
            // Migrate ApplicationDbContext
            var context = scope.ServiceProvider.GetService<ApplicationDbContext>();
            await context.Database.MigrateAsync();

            // Migrate ConfigurationDbContext
            var configContext = scope.ServiceProvider.GetService<ConfigurationDbContext>();
            await configContext.Database.MigrateAsync();

            // Migrate PersistedGrantDbContext
            var persistedGrantContext = scope.ServiceProvider.GetService<PersistedGrantDbContext>();
            await persistedGrantContext.Database.MigrateAsync();

            // Seed IdentityServer Configuration
            await SeedIdentityServerConfiguration(configContext);

            // Seed Roles and Users
            await SeedRolesAndUsers(scope, context);
        }
    }

    private static async Task SeedIdentityServerConfiguration(ConfigurationDbContext context)
    {
        // Seed IdentityResources
        if (!await context.IdentityResources.AnyAsync())
        {
            foreach (var resource in Config.IdentityResources)
            {
                await context.IdentityResources.AddAsync(resource.ToEntity());
            }
            await context.SaveChangesAsync();
        }

        // Seed ApiScopes
        if (!await context.ApiScopes.AnyAsync())
        {
            foreach (var scope in Config.ApiScopes)
            {
                await context.ApiScopes.AddAsync(scope.ToEntity());
            }
            await context.SaveChangesAsync();
        }

        // Seed Clients
        if (!await context.Clients.AnyAsync())
        {
            foreach (var client in Config.Clients)
            {
                await context.Clients.AddAsync(client.ToEntity());
            }
            await context.SaveChangesAsync();
        }
    }

    private static async Task SeedRolesAndUsers(IServiceScope scope, ApplicationDbContext context)
    {
        var userMgr = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        //  Get existing tenants from database (ignore query filters for seeding)
        var tenants = await context.Tenants
            .IgnoreQueryFilters()
            .Select(t => new { t.Id, t.Name, t.Domain })
            .ToListAsync();

        if (tenants.Count == 0)
        {
            Console.WriteLine("⚠️ No tenants found in database. Skipping user/role seeding.");
            return;
        }

        // Define roles to create
        string[] roleNames = ["Admin", "Manager", "User"];

        foreach (var tenant in tenants)
        {
            string tenantId = tenant.Id.ToString();
            Console.WriteLine($"🔧 Seeding roles and users for tenant: {tenant.Name} (ID: {tenantId})");

            // Create roles for this tenant
            foreach (var roleName in roleNames)
            {
                var roleExists = await context.Roles
                    .IgnoreQueryFilters()
                    .AnyAsync(r => r.Name == roleName && r.TenantId == tenantId);

                if (!roleExists)
                {
                    var role = new ApplicationRole
                    {
                        Name = roleName,
                        NormalizedName = roleName.ToUpper(),  //  Set normalized name
                        TenantId = tenantId
                    };

                    await context.Roles.AddAsync(role);
                    await context.SaveChangesAsync();

                    Console.WriteLine($"   ✅ Created role: {roleName} for tenant {tenant.Name}");
                }
                else
                {
                    Console.WriteLine($"   ⏭️  Role {roleName} already exists for tenant {tenant.Name}");
                }
            }

            //  Create test users for this tenant
            await CreateUserWithRole(userMgr, context, $"admin-{tenantId}@example.com", "Admin User", "Pass123$", tenantId, "Admin");
            await CreateUserWithRole(userMgr, context, $"manager-{tenantId}@example.com", "Manager User", "Pass123$", tenantId, "Manager");
            await CreateUserWithRole(userMgr, context, $"user-{tenantId}@example.com", "Regular User", "Pass123$", tenantId, "User");
        }
    }

    private static async Task CreateUserWithRole(
        UserManager<ApplicationUser> userMgr,
        ApplicationDbContext context,  //  Added context parameter
        string email,
        string fullName,
        string password,
        string tenantId,
        string roleName)
    {
        var existingUser = await userMgr.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Email == email && u.TenantId == tenantId);

        if (existingUser == null)
        {
            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                TenantId = tenantId
            };

            var result = await userMgr.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                Console.WriteLine($"   ❌ Failed to create user {email}: {result.Errors.First().Description}");
                return;
            }

            // Add claims
            await userMgr.AddClaimsAsync(user, [
                new Claim("name", fullName),
            new Claim("email", email),
            new Claim("tenant_id", tenantId)
            ]);

            // FIX: Find the role for this specific tenant
            var role = await context.Roles
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(r => r.Name == roleName && r.TenantId == tenantId);

            if (role != null)
            {
                // Add role directly to AspNetUserRoles table
                var userRole = new IdentityUserRole<string>
                {
                    UserId = user.Id,
                    RoleId = role.Id
                };

                await context.UserRoles.AddAsync(userRole);
                await context.SaveChangesAsync();

                Console.WriteLine($"   ✅ Created user: {email} with role {roleName}");
            }
            else
            {
                Console.WriteLine($"   ❌ Role {roleName} not found for tenant {tenantId}");
            }
        }
        else
        {
            Console.WriteLine($"   ⏭️  User {email} already exists");
        }
    }
}