using Core.Abstractions;
using Core.Domain;
using Core.Dto;
using Core.Events;

namespace Core.Services;

/// <summary>
/// Сервіс складського обліку. Залежить лише від абстракції IProductStore, яку отримує через
/// конструктор (ручний DI). Правила товару перевіряє сам Product — сервіс їх не дублює,
/// а лише знаходить товар, викликає метод сутності, зберігає результат і повідомляє про зміну.
/// Необов'язковий INotificationSink — другий спосіб сповіщення: через конструктор, а не подію.
/// </summary>
public sealed class InventoryService(IProductStore store, INotificationSink? sink = null, TimeProvider? clock = null)
{
    private readonly IProductStore _store = store ?? throw new ArgumentNullException(nameof(store));
    private readonly INotificationSink? _sink = sink;
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;

    /// <summary>
    /// Кожна успішна і збережена зміна стану товару. Ззовні доступні лише += і -=:
    /// Cli не може підняти подію від імені сервісу або стерти чужі підписки присвоєнням.
    /// </summary>
    public event EventHandler<StockChangedEventArgs>? StockChanged;

    /// <summary>Після відвантаження залишок упав нижче мінімуму. Тип — простий делегат Action.</summary>
    public event Action<Product>? BelowMinimum;

    private DateOnly Today => DateOnly.FromDateTime(_clock.GetLocalNow().DateTime);

    /// <summary>Нова картка товару: інваріанти перевіряє Product.Create, унікальність — сховище.</summary>
    public Product Register(ProductDto dto)
    {
        Product product = Product.FromDto(dto);
        _store.Add(product);
        OnChanged(product, StockChangeKind.Registered, 0);
        return product;
    }

    /// <summary>
    /// Заміна картки товару (PUT у Api). Партії і резерв лишаються, а нова картка проходить ті самі
    /// перевірки, що й Create: стан відновлюється через Product.FromState, а не присвоєнням полів.
    /// </summary>
    public Product UpdateCard(ProductDto card)
    {
        ArgumentNullException.ThrowIfNull(card);
        Product current = Get(card.Sku);
        ProductStateDto state = current.ToState() with
        {
            Name = card.Name,
            Category = card.Category,
            Unit = card.Unit,
            Price = card.Price,
            MinStock = card.MinStock
        };
        Product updated = Product.FromState(state);
        _store.Update(updated);
        OnChanged(updated, StockChangeKind.CardUpdated, 0);
        return updated;
    }

    public Product Receive(string sku, string batchNo, int quantity, DateOnly? expiryDate)
    {
        Product product = Get(sku);
        product.Receive(batchNo, quantity, expiryDate, Today);   // виняток — і до OnChanged не дійде
        _store.Update(product);                                    // збій запису — теж без події
        OnChanged(product, StockChangeKind.Received, quantity);
        return product;
    }

    public Product Reserve(string sku, int quantity)
    {
        Product product = Get(sku);
        product.Reserve(quantity);
        _store.Update(product);
        OnChanged(product, StockChangeKind.Reserved, quantity);
        return product;
    }

    public Product Release(string sku, int quantity)
    {
        Product product = Get(sku);
        product.Release(quantity);
        _store.Update(product);
        OnChanged(product, StockChangeKind.Released, -quantity);
        return product;
    }

    public Product Ship(string sku, int quantity)
    {
        Product product = Get(sku);
        product.Ship(quantity);
        _store.Update(product);
        OnChanged(product, StockChangeKind.Shipped, -quantity);
        if (product.IsBelowMinimum)
            BelowMinimum?.Invoke(product);
        return product;
    }

    public Product ChangePrice(string sku, decimal price)
    {
        Product product = Get(sku);
        product.ChangePrice(price);
        _store.Update(product);
        OnChanged(product, StockChangeKind.PriceChanged, 0);
        return product;
    }

    /// <summary>Правило сервісу: картку можна видалити лише тоді, коли товару на складі немає.</summary>
    public void Remove(string sku)
    {
        Product product = Get(sku);
        if (product.Stock > 0)
            throw new DomainException(
                $"Не можна видалити {product.Sku}: на складі ще {product.Stock} {product.Unit}");
        _store.Remove(product.Sku);
        OnChanged(product, StockChangeKind.Removed, 0);
    }

    /// <summary>
    /// Асинхронний імпорт: імпортер приходить параметром (ручний DI), токен передається далі
    /// в LoadAsync і перевіряється між записами. Уже наявні артикули пропускаються, тому
    /// повторний імпорт того самого файлу нічого не дублює (ідемпотентність).
    /// </summary>
    public async Task<int> ImportAsync(IProductImporter importer, string path, CancellationToken ct = default,
                                       IProgress<int>? progress = null)
    {
        ArgumentNullException.ThrowIfNull(importer);
        IReadOnlyList<Product> items = await importer.LoadAsync(path, ct, progress);
        int added = 0;
        foreach (Product item in items)
        {
            ct.ThrowIfCancellationRequested();
            if (_store.GetBySku(item.Sku) is not null)
                continue;
            _store.Add(item);
            OnChanged(item, StockChangeKind.Registered, 0);
            added++;
        }
        return added;
    }

    /// <summary>Потоковий імпорт (додаткове завдання 1): товар додається, щойно його прочитано.</summary>
    public async Task<int> ImportStreamAsync(IProductImporter importer, string path, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(importer);
        int added = 0;
        await foreach (Product item in importer.StreamAsync(path, ct).WithCancellation(ct))
        {
            if (_store.GetBySku(item.Sku) is not null)
                continue;
            _store.Add(item);
            OnChanged(item, StockChangeKind.Registered, 0);
            added++;
        }
        return added;
    }

    public IReadOnlyList<Product> All() => _store.GetAll();

    public Product? Find(string sku) => _store.GetBySku(sku);

    /// <summary>
    /// Пошук за умовою, яку передає той, хто викликає. Тут потрібен саме Func: від умови
    /// чекаємо відповіді true/false для кожного товару, а подія нічого не повертає.
    /// </summary>
    public IReadOnlyList<Product> Search(Func<Product, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        return [.. _store.GetAll().Where(predicate)];
    }

    private Product Get(string sku) =>
        _store.GetBySku(sku) ?? throw new DomainException($"Немає товару з артикулом {sku}");

    /// <summary>Єдине місце, де піднімається подія. Викликається останнім рядком операції.</summary>
    private void OnChanged(Product product, StockChangeKind kind, int delta)
    {
        var change = new StockChangedEventArgs(
            product.Sku, kind, delta, product.Stock, product.Reserved, _clock.GetLocalNow());
        StockChanged?.Invoke(this, change);   // ?. — підписників може не бути, тоді StockChanged == null
        _sink?.Notify(change);                 // додаткове завдання 1
    }
}
