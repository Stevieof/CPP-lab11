namespace Infrastructure.Persistence;

/// <summary>
/// Модель зберігання товару — рядок таблиці Products. Не доменна сутність: публічні сетери і
/// навігація Batches потрібні EF, а правила складу живуть у Core.Domain.Product.
/// </summary>
public sealed class ProductRow
{
    public string Sku { get; set; } = "";
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public string Unit { get; set; } = "";
    public decimal Price { get; set; }
    public int? MinStock { get; set; }
    public int Reserved { get; set; }
    public List<BatchRow> Batches { get; set; } = [];
}

/// <summary>
/// Партія товару — рядок таблиці Batches (зв'язок 1:N). Remaining — скільки ще лишилось на складі,
/// Quantity і ReceivedAt — що і коли надійшло (не змінюються після надходження).
/// </summary>
public sealed class BatchRow
{
    public int Id { get; set; }
    public string ProductSku { get; set; } = "";
    public string BatchNo { get; set; } = "";
    public int Quantity { get; set; }
    public int Remaining { get; set; }
    public DateOnly? ExpiryDate { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
    public ProductRow Product { get; set; } = null!;
}
