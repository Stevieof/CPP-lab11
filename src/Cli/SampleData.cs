using Core.Domain;
using Core.Dto;
using Core.Import;

/// <summary>
/// Стартові дані для сховища в пам'яті: 18 карток з data/catalog.csv (у збірці — samples/catalog.csv) (імпорт тижнів 3–4)
/// і по одній партії на кожен товар. Залишки підібрано так, щоб звіти лабораторної 7 мали що
/// показати: 4 одиниці виміру і 5 категорій для GroupBy, три позиції з залишком менше 10
/// для report-low і однакові кількості (90 і 40) для перевірки стабільного топ-N.
/// </summary>
internal static class SampleData
{
    private static readonly int[] Quantities =
        [120, 64, 8, 25, 40, 18, 6, 90, 40, 52, 90, 110, 33, 3, 140, 48, 61, 29];

    public static IReadOnlyList<Product> Products(string? path = null)
    {
        path ??= AppConfig.Sample("catalog.csv");
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        ImportResult<Product> imported = ProductDomainImporter.Convert(ProductCsvImporter.Load(path));

        int n = 0;
        foreach (Product product in imported.Items)
        {
            int quantity = Quantities[n % Quantities.Length];
            n++;
            DateOnly? expiry = product.Category is "молочне" or "заморожене" ? today.AddDays(5 + n) : null;
            product.Receive($"П-START-{n:D2}", quantity, expiry, today);
        }
        return imported.Items;
    }
}
