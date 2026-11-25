namespace Core.Events;

/// <summary>
/// Дані події StockChanged. Успадковує EventArgs за угодою .NET; усі властивості лише для
/// читання, бо той самий екземпляр отримують усі підписники і жоден не повинен змінити його
/// для наступних.
/// </summary>
public sealed class StockChangedEventArgs(
    string sku,
    StockChangeKind kind,
    int delta,
    int stockAfter,
    int reservedAfter,
    DateTimeOffset at) : EventArgs
{
    public string Sku { get; } = sku;
    public StockChangeKind Kind { get; } = kind;

    /// <summary>На скільки змінилась кількість (залишок або резерв — залежно від Kind).</summary>
    public int Delta { get; } = delta;

    public int StockAfter { get; } = stockAfter;
    public int ReservedAfter { get; } = reservedAfter;
    public DateTimeOffset At { get; } = at;

    public override string ToString() =>
        $"{At:HH:mm:ss} {Kind,-12} {Sku} {Delta,4:+0;-0;0} → залишок {StockAfter}, резерв {ReservedAfter}";
}
