namespace Core.Reports;

/// <summary>Рядок звіту про вартість залишку (додаткове завдання 2: другий звіт через TopBy).</summary>
public sealed record ValueLine(string Sku, string Name, int Quantity, decimal Price, decimal Value);
