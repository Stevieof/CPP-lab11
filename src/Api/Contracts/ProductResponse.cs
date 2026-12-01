using Core.Domain;

namespace Api.Contracts;

/// <summary>
/// Вихідний контракт товару. Окремо від сутності: Product має партії, методи зміни стану й
/// інваріанти, а клієнту потрібні лише ці поля. Перейменування всередині Product не змінить JSON.
/// </summary>
public sealed record ProductResponse(
    string Sku,
    string Name,
    string Category,
    string Unit,
    decimal Price,
    int? MinStock,
    int Stock,
    int Reserved,
    int Available,
    bool BelowMinimum);

public static class ProductMapping
{
    public static ProductResponse ToResponse(this Product p) =>
        new(p.Sku, p.Name, p.Category, p.Unit, p.Price, p.MinStock, p.Stock, p.Reserved, p.Available, p.IsBelowMinimum);
}
