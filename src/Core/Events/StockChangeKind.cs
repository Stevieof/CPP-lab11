namespace Core.Events;

/// <summary>Вид зміни стану товару, про яку сервіс повідомляє зовнішній код.</summary>
public enum StockChangeKind
{
    /// <summary>З'явилась нова картка товару; залишок 0.</summary>
    Registered,

    /// <summary>Надійшла партія; Delta > 0 — на скільки зріс залишок.</summary>
    Received,

    /// <summary>Товар зарезервовано під замовлення; Delta > 0 — на скільки зріс резерв.</summary>
    Reserved,

    /// <summary>Резерв знято; Delta &lt; 0 — на скільки зменшився резерв.</summary>
    Released,

    /// <summary>Товар відвантажено; Delta &lt; 0 — на скільки зменшився залишок.</summary>
    Shipped,

    /// <summary>Змінилась ціна; кількості не змінюються, Delta = 0.</summary>
    PriceChanged,

    /// <summary>Змінено картку товару (назва, категорія, одиниця, ціна, мінімум); кількості ті самі.</summary>
    CardUpdated,

    /// <summary>Картку видалено (дозволено лише з нульовим залишком).</summary>
    Removed
}
