using Core;
using Core.Abstractions;
using Core.Domain;
using Core.Dto;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

/// <summary>
/// Сховище на EF Core + SQLite за тим самим інтерфейсом IProductStore з тижня 5. Рядки БД
/// перетворюються на Product лише через Product.FromState — тобто через ті самі перевірки
/// інваріантів, що й під час створення, а не присвоєнням полів в обхід домену.
/// Синхронні виклики — свідоме спрощення: контракт IProductStore синхронний з тижня 5.
/// </summary>
public sealed class EfProductStore(AppDbContext db, TimeProvider? clock = null) : IProductStore
{
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;

    public IReadOnlyList<Product> GetAll() =>
        db.Products.AsNoTracking()
                   .Include(p => p.Batches)
                   .OrderBy(p => p.Sku)                  // це ще SQL: ORDER BY "p"."Sku"
                   .AsEnumerable()                       // далі — LINQ to Objects у пам'яті
                   .Select(ToDomain)
                   .ToList();

    public Product? GetBySku(string sku) =>
        db.Products.AsNoTracking()
                   .Include(p => p.Batches)
                   .SingleOrDefault(p => p.Sku == Normalize(sku)) is { } row
            ? ToDomain(row)
            : null;

    public void Add(Product product)
    {
        ArgumentNullException.ThrowIfNull(product);
        if (db.Products.Any(p => p.Sku == product.Sku))
            throw new DomainException($"Товар {product.Sku} уже є у сховищі");

        ProductRow row = new() { Sku = product.Sku };
        CopyCard(product, row);
        SyncBatches(product, row);
        db.Products.Add(row);
        Save(product.Sku);
    }

    public void Update(Product product)
    {
        ArgumentNullException.ThrowIfNull(product);
        ProductRow row = db.Products.Include(p => p.Batches).SingleOrDefault(p => p.Sku == product.Sku)
                         ?? throw new DomainException($"Товару {product.Sku} немає у сховищі");
        CopyCard(product, row);
        SyncBatches(product, row);
        Save(product.Sku);
    }

    public bool Remove(string sku)
    {
        ProductRow? row = db.Products.SingleOrDefault(p => p.Sku == Normalize(sku));
        if (row is null)
            return false;
        db.Products.Remove(row);
        db.SaveChanges();
        return true;
    }

    private static Product ToDomain(ProductRow row) =>
        Product.FromState(new ProductStateDto(
            row.Sku, row.Name, row.Category, row.Unit, row.Price, row.MinStock, row.Reserved,
            [.. row.Batches.Where(b => b.Remaining > 0).OrderBy(b => b.Id)
                           .Select(b => new BatchStateDto(b.BatchNo, b.Remaining, b.ExpiryDate))]));

    private static void CopyCard(Product product, ProductRow row)
    {
        row.Name = product.Name;
        row.Category = product.Category;
        row.Unit = product.Unit;
        row.Price = product.Price;
        row.MinStock = product.MinStock;
        row.Reserved = product.Reserved;
    }

    /// <summary>
    /// Партії домену → рядки Batches: нові додаються з датою надходження, у наявних оновлюється
    /// Remaining, а повністю відвантажені лишаються з Remaining = 0 — це журнал надходжень.
    /// </summary>
    private void SyncBatches(Product product, ProductRow row)
    {
        var current = product.Batches.ToDictionary(b => b.BatchNo);
        foreach (BatchRow batch in row.Batches)
            batch.Remaining = current.TryGetValue(batch.BatchNo, out StockBatch? b) ? b.Remaining : 0;

        foreach (StockBatch batch in product.Batches.Where(b => row.Batches.All(r => r.BatchNo != b.BatchNo)))
            row.Batches.Add(new BatchRow
            {
                BatchNo = batch.BatchNo,
                Quantity = batch.Remaining,
                Remaining = batch.Remaining,
                ExpiryDate = batch.ExpiryDate,
                ReceivedAt = _clock.GetUtcNow()
            });
    }

    /// <summary>Порушення UNIQUE (два запити одночасно додали той самий артикул) — теж доменна відмова.</summary>
    private void Save(string sku)
    {
        try
        {
            db.SaveChanges();
        }
        catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("UNIQUE") == true)
        {
            throw new DomainException($"Товар або партія {sku} уже є у сховищі", ex);
        }
    }

    private static string Normalize(string sku) => sku.Trim().ToUpperInvariant();
}
