namespace Core.Reports;

/// <summary>Рядок зведення «товар × рух» (додаткове завдання 1: Join).</summary>
public sealed record MovementLine(string Sku, string Name, string Kind, int Delta);

/// <summary>Підсумок руху по товару (GroupJoin): товар лишається навіть без жодного руху.</summary>
public sealed record MovementSummary(string Sku, string Name, int Movements, int NetDelta);
