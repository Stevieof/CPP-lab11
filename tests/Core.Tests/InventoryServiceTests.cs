using Core.Dto;
using Core.Events;
using Core.Services;
using Core.Storage;

namespace Core.Tests;

/// <summary>Сервіс над сховищем у пам'яті: ні диска, ні консолі — лише логіка Core.</summary>
public class InventoryServiceTests
{
    private static (InMemoryProductStore Store, InventoryService Service) Create()
    {
        var store = new InMemoryProductStore();
        return (store, new InventoryService(store));
    }

    private static ProductDto Dto(string sku = "SKU-1", int? min = null) => new(sku, "Кабель", "бакалія", "м", 12.5m, min);

    [Fact]
    public void Receive_WithNegativeQuantity_Throws_AndKeepsState()
    {
        // Arrange
        var (store, service) = Create();
        service.Register(Dto());
        service.Receive("SKU-1", "П-1", 10, null);

        // Act + Assert: некоректний аргумент — ArgumentException, а не доменна помилка
        Assert.Throws<ArgumentOutOfRangeException>(() => service.Receive("SKU-1", "П-2", -5, null));
        Assert.Equal(10, store.GetBySku("SKU-1")!.Stock);
    }

    [Fact]
    public void Reserve_MoreThanAvailable_ThrowsDomainException_AndKeepsState()
    {
        var (store, service) = Create();
        service.Register(Dto());
        service.Receive("SKU-1", "П-1", 10, null);

        var ex = Assert.Throws<DomainException>(() => service.Reserve("SKU-1", 11));

        Assert.Contains("вільно 10", ex.Message);
        Assert.Equal(0, store.GetBySku("SKU-1")!.Reserved);
    }

    [Fact]
    public void Register_RaisesStockChangedExactlyOnce()
    {
        var (_, service) = Create();
        List<StockChangedEventArgs> events = [];
        service.StockChanged += (_, e) => events.Add(e);

        service.Register(Dto("SKU-2"));

        StockChangedEventArgs single = Assert.Single(events);
        Assert.Equal(StockChangeKind.Registered, single.Kind);
        Assert.Equal("SKU-2", single.Sku);
    }

    [Fact]
    public void FailedOperation_RaisesNoEvent()
    {
        var (_, service) = Create();
        service.Register(Dto());
        int raised = 0;
        service.StockChanged += (_, _) => raised++;

        Assert.Throws<DomainException>(() => service.Ship("SKU-1", 1));   // нічого не зарезервовано

        Assert.Equal(0, raised);
    }

    [Fact]
    public void Remove_WithStock_ThrowsDomainException()
    {
        var (store, service) = Create();
        service.Register(Dto());
        service.Receive("SKU-1", "П-1", 3, null);

        Assert.Throws<DomainException>(() => service.Remove("SKU-1"));
        Assert.NotNull(store.GetBySku("SKU-1"));
    }

    [Fact]
    public void Ship_BelowMinimum_RaisesBelowMinimum()
    {
        var (_, service) = Create();
        service.Register(Dto(min: 5));
        service.Receive("SKU-1", "П-1", 6, null);
        service.Reserve("SKU-1", 2);
        string? alarm = null;
        service.BelowMinimum += p => alarm = p.Sku;

        service.Ship("SKU-1", 2);

        Assert.Equal("SKU-1", alarm);
    }

    [Fact]
    public void Register_DuplicateSku_ThrowsDomainException()
    {
        var (_, service) = Create();
        service.Register(Dto());

        Assert.Throws<DomainException>(() => service.Register(Dto()));
    }
}
