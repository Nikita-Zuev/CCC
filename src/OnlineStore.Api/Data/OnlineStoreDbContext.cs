using Microsoft.EntityFrameworkCore;

namespace OnlineStore.Api.Data;

public sealed class OnlineStoreDbContext(DbContextOptions<OnlineStoreDbContext> options) : DbContext(options)
{
    public DbSet<OrderRow> Orders => Set<OrderRow>();
    public DbSet<OrderLineRow> OrderLines => Set<OrderLineRow>();
    public DbSet<ReturnRequestRow> ReturnRequests => Set<ReturnRequestRow>();
    public DbSet<ReturnItemRow> ReturnItems => Set<ReturnItemRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OrderRow>(entity =>
        {
            entity.ToTable("Orders");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Status).IsRequired().HasMaxLength(32);
            entity.HasMany(x => x.Lines)
                .WithOne(x => x.Order)
                .HasForeignKey(x => x.OrderRowId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OrderLineRow>(entity =>
        {
            entity.ToTable("OrderLines");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ProductName).IsRequired().HasMaxLength(200);
            entity.Property(x => x.UnitPrice).HasPrecision(18, 2);
        });

        modelBuilder.Entity<ReturnRequestRow>(entity =>
        {
            entity.ToTable("ReturnRequests");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Reason).IsRequired().HasMaxLength(500);
            entity.Property(x => x.Status).IsRequired().HasMaxLength(32);
            entity.Property(x => x.DecisionNote).HasMaxLength(500);
            entity.HasOne(x => x.Order)
                .WithMany()
                .HasForeignKey(x => x.OrderId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(x => x.Items)
                .WithOne(x => x.ReturnRequest)
                .HasForeignKey(x => x.ReturnRequestRowId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ReturnItemRow>(entity =>
        {
            entity.ToTable("ReturnItems");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ProductName).IsRequired().HasMaxLength(200);
            entity.Property(x => x.UnitPrice).HasPrecision(18, 2);
        });
    }
}
