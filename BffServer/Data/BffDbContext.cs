using Microsoft.EntityFrameworkCore;
using BffServer.Models;

namespace BffServer.Data;

public class BffDbContext : DbContext
{
    public BffDbContext(DbContextOptions<BffDbContext> options) : base(options)
    {
    }

    public DbSet<Tenant> Tenants { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Tenant>(entity =>
        {
            entity.ToTable("Tenants");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.TenantId).HasMaxLength(450).IsRequired();
            entity.Property(e => e.Domain).HasMaxLength(450).IsRequired();
        });
    }
}