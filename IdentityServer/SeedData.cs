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

            // Seed Users
            await SeedUsers(scope);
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

    private static async Task SeedUsers(IServiceScope scope)
    {
        var userMgr = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var alice = await userMgr.FindByNameAsync("alice");
        if (alice == null)
        {
            alice = new ApplicationUser
            {
                UserName = "alice",
                Email = "alice@email.com",
                EmailConfirmed = true,
            };
            var result = await userMgr.CreateAsync(alice, "Pass123$");
            if (!result.Succeeded)
            {
                throw new Exception(result.Errors.First().Description);
            }

            result = await userMgr.AddClaimsAsync(alice, new Claim[]{
                new Claim("name", "Alice Smith"),
                new Claim("given_name", "Alice"),
                new Claim("family_name", "Smith"),
            });
            if (!result.Succeeded)
            {
                throw new Exception(result.Errors.First().Description);
            }
        }
    }
}