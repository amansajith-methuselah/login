using IdentityServer.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace IdentityServer.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, string>
{
    // ✅ Keep constructor parameters for compatibility but don't use them
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options,
        IHttpContextAccessor? httpContextAccessor = null,
        ITenantConnectionResolver? connectionResolver = null,
        IConfiguration? configuration = null,
        ILogger<ApplicationDbContext>? logger = null)
        : base(options)
    {
        // Don't store these - factory handles everything
    }

    public DbSet<Tenant> Tenants => Set<Tenant>();

    // ✅ DELETE OnConfiguring - factory handles connection resolution!
    // DO NOT ADD OnConfiguring METHOD HERE!

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Configure Tenant entity
        builder.Entity<Tenant>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.TenantId).IsUnique();
            entity.HasIndex(e => e.Domain).IsUnique();
            entity.Property(e => e.TenantId).IsRequired().HasMaxLength(450);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Domain).IsRequired().HasMaxLength(450);
            entity.Property(e => e.DatabaseMode).IsRequired().HasMaxLength(50);
        });

        // Add TenantId to ApplicationUser
        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(e => e.TenantId).HasMaxLength(450);
            entity.HasIndex(e => e.TenantId);
        });

        // Add TenantId to ApplicationRole
        builder.Entity<ApplicationRole>(entity =>
        {
            entity.Property(e => e.TenantId).HasMaxLength(450);
            entity.HasIndex(e => e.TenantId);
        });

        // Configure Identity tables
        builder.Entity<ApplicationUser>().ToTable("AspNetUsers");
        builder.Entity<ApplicationRole>().ToTable("AspNetRoles");
        builder.Entity<IdentityUserRole<string>>().ToTable("AspNetUserRoles");
        builder.Entity<IdentityUserClaim<string>>().ToTable("AspNetUserClaims");
        builder.Entity<IdentityUserLogin<string>>().ToTable("AspNetUserLogins");
        builder.Entity<IdentityUserToken<string>>().ToTable("AspNetUserTokens");
        builder.Entity<IdentityRoleClaim<string>>().ToTable("AspNetRoleClaims");
    }
}