namespace Core.Reports;

/// <summary>Підсумок однієї групи: ключ групи, кількість позицій і сумарний залишок.</summary>
public sealed record GroupSummary(string Key, int Count, int TotalQuantity);
