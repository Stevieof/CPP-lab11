using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

/// <summary>Одиниця роботи EF Core: відстежує зміни рядків і перетворює SaveChanges на SQL.</summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<ProductRow> Products => Set<ProductRow>();
    public DbSet<BatchRow> Batches => Set<BatchRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var product = modelBuilder.Entity<ProductRow>();
        product.ToTable("Products");
        product.HasKey(p => p.Sku);                                  // string-ключ: артикул
        product.Property(p => p.Sku).HasMaxLength(32);
        product.Property(p => p.Name).IsRequired().HasMaxLength(200);
        product.Property(p => p.Category).IsRequired().HasMaxLength(50);
        product.Property(p => p.Unit).IsRequired().HasMaxLength(20);
        product.Property(p => p.Price).HasPrecision(12, 2);
        product.HasIndex(p => p.Category);
        product.HasMany(p => p.Batches).WithOne(b => b.Product)
               .HasForeignKey(b => b.ProductSku)
               .OnDelete(DeleteBehavior.Cascade);                    // видалили товар — зникли і його партії

        var batch = modelBuilder.Entity<BatchRow>();
        batch.ToTable("Batches");
        batch.HasKey(b => b.Id);
        batch.Property(b => b.BatchNo).IsRequired().HasMaxLength(32);
        batch.Property(b => b.Quantity).IsRequired();
        batch.Property(b => b.Remaining).IsRequired();
        batch.Property(b => b.ReceivedAt).IsRequired();
        batch.HasIndex(b => new { b.ProductSku, b.BatchNo }).IsUnique();   // номер партії унікальний у межах товару
    }
}
