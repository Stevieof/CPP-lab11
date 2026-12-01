using Core.Dto;

namespace Api.Contracts;

/// <summary>Вхідний контракт картки товару для POST і PUT.</summary>
public sealed record SaveProductRequest(string? Sku, string? Name, string? Category, string? Unit, decimal Price,
                                        int? MinStock)
{
    /// <summary>
    /// Перевірка форми запиту: обов'язкові рядки, межі довжини, додатні числа. Порушення — 400 з
    /// переліком полів. Глибші правила (наприклад, формат SKU-…) ще раз перевірить Product.Create.
    /// </summary>
    public bool TryValidate(out Dictionary<string, string[]> errors)
    {
        var found = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(Sku) || Sku.Length > 32)
            found[nameof(Sku)] = ["Артикул обов'язковий, до 32 символів."];
        else if (!Sku.Trim().StartsWith("SKU-", StringComparison.OrdinalIgnoreCase))
            found[nameof(Sku)] = ["Артикул має бути у форматі SKU-…"];
        if (string.IsNullOrWhiteSpace(Name) || Name.Length > 200)
            found[nameof(Name)] = ["Назва обов'язкова, до 200 символів."];
        if (string.IsNullOrWhiteSpace(Category) || Category.Length > 50)
            found[nameof(Category)] = ["Категорія обов'язкова, до 50 символів."];
        if (string.IsNullOrWhiteSpace(Unit) || Unit.Length > 20)
            found[nameof(Unit)] = ["Одиниця виміру обов'язкова, до 20 символів."];
        if (Price <= 0)
            found[nameof(Price)] = ["Ціна має бути більшою за нуль."];
        if (MinStock < 0)
            found[nameof(MinStock)] = ["Мінімальний залишок не може бути від'ємним."];
        errors = found;
        return found.Count == 0;
    }

    public ProductDto ToDto() => new(Sku!.Trim(), Name!.Trim(), Category!.Trim(), Unit!.Trim(), Price, MinStock);
}

/// <summary>Надходження партії: POST /api/products/{sku}/receipts.</summary>
public sealed record ReceiveRequest(string? BatchNo, int Quantity, DateOnly? ExpiryDate)
{
    public bool TryValidate(out Dictionary<string, string[]> errors)
    {
        var found = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(BatchNo) || BatchNo.Length > 32)
            found[nameof(BatchNo)] = ["Номер партії обов'язковий, до 32 символів."];
        if (Quantity <= 0)
            found[nameof(Quantity)] = ["Кількість має бути більшою за нуль."];
        errors = found;
        return found.Count == 0;
    }
}

/// <summary>Сторінка результатів (додаткове завдання 1).</summary>
public sealed record PageResponse<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);
