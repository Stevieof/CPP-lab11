using System.Runtime.CompilerServices;
using Core.Abstractions;
using Core.Domain;
using Core.Import;
using Core.Services;
using Core.Storage;

namespace Core.Tests;

/// <summary>Асинхронний імпорт і скасування. Диск — лише тимчасові файли, які видаляються у finally.</summary>
public class ImportTests
{
    private const string Valid = """
        [ { "sku": "SKU-11", "name": "Олія", "category": "бакалія", "unit": "л", "price": 68.5 },
          { "sku": "SKU-12", "name": "Сіль", "category": "бакалія", "unit": "кг", "price": 14.2 } ]
        """;

    [Fact]
    public async Task ImportAsync_WhenAlreadyCancelled_Throws()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var service = new InventoryService(new InMemoryProductStore());

        // файл навіть не відкривається: токен перевіряється до першого вводу-виводу
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.ImportAsync(new JsonProductImporter(), "any.json", cts.Token));
    }

    [Fact]
    public async Task LoadAsync_WithBadRecord_ThrowsDomainException_WithRecordNumber()
    {
        string path = TempFile(Valid.Replace("68.5", "0"));
        try
        {
            var ex = await Assert.ThrowsAsync<DomainException>(() => new JsonProductImporter().LoadAsync(path));

            Assert.StartsWith("Запис 1", ex.Message);
            Assert.IsType<ArgumentOutOfRangeException>(ex.InnerException);   // причина збережена
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task LoadAsync_WithBrokenJson_KeepsJsonExceptionInside()
    {
        string path = TempFile("[{\"sku\":");
        try
        {
            var ex = await Assert.ThrowsAsync<DomainException>(() => new JsonProductImporter().LoadAsync(path));
            Assert.IsType<System.Text.Json.JsonException>(ex.InnerException);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task ImportAsync_AddsRecords_AndSecondRunAddsNothing()
    {
        string path = TempFile(Valid);
        try
        {
            var service = new InventoryService(new InMemoryProductStore());

            int first = await service.ImportAsync(new JsonProductImporter(), path);
            int second = await service.ImportAsync(new JsonProductImporter(), path);

            Assert.Equal(2, first);
            Assert.Equal(0, second);
            Assert.Equal(2, service.All().Count);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task ImportStreamAsync_ReadsSameRecords()
    {
        string path = TempFile(Valid);
        try
        {
            var service = new InventoryService(new InMemoryProductStore());
            Assert.Equal(2, await service.ImportStreamAsync(new JsonProductImporter(), path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task LinkedTokens_TimeoutCancelsSlowImport()
    {
        using var user = new CancellationTokenSource();
        using var timeout = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(user.Token, timeout.Token);
        var service = new InventoryService(new InMemoryProductStore());

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.ImportAsync(new SlowImporter(), "slow.json", linked.Token));

        Assert.True(timeout.IsCancellationRequested);   // спрацював саме таймаут…
        Assert.False(user.IsCancellationRequested);     // …а не «користувач»
    }

    private static string TempFile(string content)
    {
        string path = Path.Combine(Path.GetTempPath(), $"crossapp-test-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, content);
        return path;
    }

    /// <summary>Імпортер, що «читає» вічно, доки не скасують токен.</summary>
    private sealed class SlowImporter : IProductImporter
    {
        public async Task<IReadOnlyList<Product>> LoadAsync(string path, CancellationToken ct = default,
                                                            IProgress<int>? progress = null)
        {
            await Task.Delay(Timeout.Infinite, ct);
            return [];
        }

        public async IAsyncEnumerable<Product> StreamAsync(string path,
                                                           [EnumeratorCancellation] CancellationToken ct = default)
        {
            await Task.Delay(Timeout.Infinite, ct);
            yield break;
        }
    }
}
