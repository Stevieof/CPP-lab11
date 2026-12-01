namespace Core.Reports;

/// <summary>
/// Рядок звіту про залишок. Незмінний record: звіт віддає лише ці чотири поля, а не сутність
/// Product з партіями, резервом і методами, які змінюють стан.
/// </summary>
public sealed record StockLine(string Sku, string Name, int Quantity, string Unit);
