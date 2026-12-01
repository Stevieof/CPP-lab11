using Core.Abstractions;
using Core.Domain;

namespace Core.Storage;

/// <summary>
/// Сховище в пам'яті: словник «артикул → товар». Дані живуть, поки працює процес.
/// GetBySku повертає той самий об'єкт, тому Update тут лише перевіряє, що товар існує.
/// Усі операції під lock: у Api (лабораторна 10) сховище — Singleton, і HTTP-запити
/// звертаються до нього одночасно з різних потоків.
/// </summary>
public sealed class InMemoryProductStore : IProductStore
{
    private readonly Dictionary<string, Product> _items = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _gate = new();

    public InMemoryProductStore(IEnumerable<Product>? seed = null)
    {
        foreach (Product product in seed ?? [])
            Add(product);
    }

    public IReadOnlyList<Product> GetAll()
    {
        lock (_gate)
            return [.. _items.Values];
    }

    public Product? GetBySku(string sku)
    {
        lock (_gate)
            return _items.GetValueOrDefault(sku.Trim());
    }

    public void Add(Product product)
    {
        ArgumentNullException.ThrowIfNull(product);
        lock (_gate)
        {
            if (!_items.TryAdd(product.Sku, product))
                throw new DomainException($"Товар {product.Sku} уже є у сховищі");
        }
    }

    public void Update(Product product)
    {
        ArgumentNullException.ThrowIfNull(product);
        lock (_gate)
        {
            if (!_items.ContainsKey(product.Sku))
                throw new DomainException($"Товару {product.Sku} немає у сховищі");
            _items[product.Sku] = product;
        }
    }

    public bool Remove(string sku)
    {
        lock (_gate)
            return _items.Remove(sku.Trim());
    }
}
