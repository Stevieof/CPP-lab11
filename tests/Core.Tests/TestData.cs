using Core.Domain;

namespace Core.Tests;

/// <summary>
/// Маленький фіксований набір для тестів — свій, а не SampleData з Cli: тести не залежать від
/// стартових даних застосунку і бачать усі залишки одразу. SKU-MID і SKU-MID2 мають однаковий
/// залишок 50 — на них перевіряється стабільність топ-N.
/// </summary>
internal static class TestData
{
    public static readonly DateOnly Today = new(2026, 12, 1);

    public static List<Product> Items() =>
    [
        Make("SKU-MID2", "Рис", "уп", 50),
        Make("SKU-BIG", "Цукор", "кг", 100),
        Make("SKU-LOW", "Сир", "КГ", 5),
        Make("SKU-MID", "Гречка", "уп", 50),
        Make("SKU-TINY", "Квас", "л", 2),
    ];

    public static Product Make(string sku, string name, string unit, int stock, int? minStock = null)
    {
        Product product = Product.Create(sku, name, "бакалія", unit, 10m, minStock);
        if (stock > 0)
            product.Receive("П-1", stock, null, Today);
        return product;
    }
}
