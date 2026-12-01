using Core;
using Core.Abstractions;
using Core.Domain;
using Core.Dto;
using Core.Events;
using Core.Services;

/// <summary>
/// Сценарій лабораторної 6: підписники на подію сервісу живуть лише в Cli.
/// Core не знає ні про консоль, ні про файл журналу.
/// </summary>
internal static class EventsDemo
{
    private const string Sku = "SKU-901";
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.Today);

    public static int Run(IProductStore store, InventoryService service)
    {
        string logPath = Path.Combine("logs", "app.log");
        Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);
        Console.WriteLine($"Сховище: {store.GetType().Name}");
        Console.WriteLine($"Журнал:  {logPath}");

        // Підписник 1 — локальна функція: рядок у консоль і в журнал. Захоплює logPath,
        // тому не static.
        void OnStockChanged(object? sender, StockChangedEventArgs e)
        {
            string line = e.ToString();
            Console.WriteLine($"  {line}");
            try
            {
                File.AppendAllText(logPath, line + Environment.NewLine);
            }
            catch (IOException ex)
            {
                Console.WriteLine($"  [журнал недоступний: {ex.Message}]");
            }
        }

        // Підписник 2 — лямбда-замикання над змінною changes (захоплюється сама змінна, не копія).
        int changes = 0;
        EventHandler<StockChangedEventArgs> counter = (_, _) =>
        {
            changes++;
            Console.WriteLine($"           └ лічильник: changes = {changes}");
        };

        service.StockChanged += OnStockChanged;   // викликається першим
        service.StockChanged += counter;          // другим — у порядку підписки
        service.BelowMinimum += p =>
            Console.WriteLine($"  ! {p.Sku} нижче мінімуму: залишок {p.Stock} < {p.MinStock}");

        Title("Крок 1: операції з двома підписниками");
        var yogurt = new ProductDto(Sku, "Йогурт питний 1,5% 400 г", "молочне", "шт", 34.50m, 20);
        if (service.Find(Sku) is null)
            service.Register(yogurt);
        service.Receive(Sku, $"П-{DateTime.Now:HHmmss}", 40, Today.AddDays(10));
        service.Reserve(Sku, 30);
        service.Ship(Sku, 30);
        service.ChangePrice(Sku, 36.90m);
        Console.WriteLine($"Подій отримано: {changes}");

        Title("Крок 2: після service.StockChanged -= OnStockChanged");
        service.StockChanged -= OnStockChanged;
        Product p = service.Receive(Sku, $"П-{DateTime.Now:HHmmss}-2", 15, Today.AddDays(12));
        Console.WriteLine($"Подій отримано: {changes}; залишок {p.Stock} (дані змінились, рядка журналу немає)");

        Title("Крок 3: невдалі операції — винятки є, подій немає");
        int before = changes;
        Try("Receive(-5)", () => service.Receive(Sku, "П-X", -5, null));
        Try("Reserve(1000)", () => service.Reserve(Sku, 1000));
        Try("Receive для SKU-999", () => service.Receive("SKU-999", "П-1", 5, null));
        Try($"Remove {Sku} із залишком", () => service.Remove(Sku));
        Console.WriteLine($"Подій отримано: {changes} (було {before}) — невдалі операції не дали повідомлень");

        Title("Крок 4: відписка новою лямбдою не працює");
        service.StockChanged -= (_, _) => changes++;   // інший екземпляр делегата — нічого не знімає
        service.Reserve(Sku, 5);
        Console.WriteLine($"Подій отримано: {changes} — лічильник досі підписаний");
        service.StockChanged -= counter;               // той самий екземпляр — знімає
        service.Release(Sku, 5);
        Console.WriteLine($"Подій отримано: {changes} — після -= counter підписників немає, StockChanged == null");

        Title("Крок 5: Func замість події, коли потрібна відповідь");
        IReadOnlyList<Product> dairy = service.Search(x => x.Category == "молочне");
        Console.WriteLine($"Search(x => x.Category == \"молочне\"): {dairy.Count} шт.");
        foreach (Product x in dairy)
            Console.WriteLine($"  {x.Sku,-8} {x.Name,-26} залишок {x.Stock,4}  ціна {x.Price,6:F2}");
        return 0;
    }

    /// <summary>Сповіщення через INotificationSink, переданий у конструктор сервісу.</summary>
    public static int RunSinks(IProductStore store, InventoryService service, INotificationSink sink)
    {
        Console.WriteLine($"Сховище: {store.GetType().Name}; одержувач: {sink}");
        Title("Повний цикл товару: картка → партія → резерв → відвантаження → видалення");
        const string sku = "SKU-902";
        if (service.Find(sku) is null)
            service.Register(new ProductDto(sku, "Ряжанка 4% 400 г", "молочне", "шт", 31.20m, 10));
        service.Receive(sku, $"П-{DateTime.Now:HHmmss}", 20, Today.AddDays(8));
        service.Reserve(sku, 20);
        service.Ship(sku, 20);
        service.Remove(sku);
        Try($"Reserve для видаленого {sku}", () => service.Reserve(sku, 1));
        return 0;
    }

    private static void Title(string text)
    {
        Console.WriteLine();
        Console.WriteLine($"=== {text} ===");
    }

    private static void Try(string action, Action body)
    {
        try
        {
            body();
            Console.WriteLine($"  {action}: виконано");
        }
        catch (Exception ex) when (ex is ArgumentException or DomainException)
        {
            Console.WriteLine($"  {action}: {ex.GetType().Name} — {ex.Message.Split(" (Parameter")[0]}");
        }
    }
}
