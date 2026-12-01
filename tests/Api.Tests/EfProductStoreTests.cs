using Core;
using Core.Domain;
using Infrastructure;
using Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Api.Tests;

/// <summary>
/// EfProductStore над SQLite у пам'яті (Data Source=:memory:). З'єднання тримається відкритим:
/// поки воно живе, живе й база. Схему створюють ті самі міграції, що й для файлу app.db.
/// </summary>
public sealed class EfProductStoreTests : IDisposable
{
    private static readonly DateOnly Today = new(2026, 12, 1);
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    public EfProductStoreTests()
    {
        _connection.Open();
        using AppDbContext db = NewContext();
        db.Database.Migrate();
    }

    private AppDbContext NewContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);

    private static Product Cement()
    {
        Product p = Product.Create("SKU-100", "Цемент", "будматеріали", "мішок", 215.5m, 10);
        p.Receive("П-1", 40, null, Today);
        p.Receive("П-2", 20, Today.AddDays(30), Today);
        return p;
    }

    [Fact]
    public void Add_ThenRead_InNewContext_RestoresBatchesAndStock()
    {
        using (AppDbContext db = NewContext())
            new EfProductStore(db).Add(Cement());

        using AppDbContext fresh = NewContext();       // нічого не закешовано — читаємо з БД
        Product restored = new EfProductStore(fresh).GetBySku("sku-100")!;

        Assert.Equal(60, restored.Stock);
        Assert.Equal(["П-1", "П-2"], restored.Batches.Select(b => b.BatchNo));
        Assert.Equal(215.5m, restored.Price);
    }

    [Fact]
    public void Update_AfterShipment_KeepsEmptyBatchAsJournal()
    {
        using (AppDbContext db = NewContext())
            new EfProductStore(db).Add(Cement());
        using (AppDbContext db = NewContext())
        {
            var store = new EfProductStore(db);
            Product p = store.GetBySku("SKU-100")!;
            p.Reserve(45);
            p.Ship(45);                                 // FEFO: спершу П-2 (є термін), потім 25 з П-1
            store.Update(p);
        }

        using AppDbContext check = NewContext();
        Assert.Equal(15, new EfProductStore(check).GetBySku("SKU-100")!.Stock);
        Assert.Equal([(40, 15), (20, 0)], check.Batches.OrderBy(b => b.Id).Select(b => new ValueTuple<int, int>(b.Quantity, b.Remaining)));
    }

    [Fact]
    public void Add_DuplicateSku_ThrowsDomainException()
    {
        using AppDbContext db = NewContext();
        var store = new EfProductStore(db);
        store.Add(Cement());

        Assert.Throws<DomainException>(() => store.Add(Product.Create("SKU-100", "Дубль", "а", "шт", 1m)));
    }

    [Fact]
    public void Remove_CascadesToBatches()
    {
        using AppDbContext db = NewContext();
        var store = new EfProductStore(db);
        store.Add(Cement());

        Assert.True(store.Remove("SKU-100"));
        Assert.Empty(db.Batches);
        Assert.False(store.Remove("SKU-100"));
    }

    public void Dispose() => _connection.Dispose();
}
