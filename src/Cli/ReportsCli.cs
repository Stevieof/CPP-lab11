using System.Diagnostics;
using Core.Abstractions;
using Core.Domain;
using Core.Events;
using Core.Reports;
using Core.Services;

/// <summary>
/// Підкоманди звітів (лабораторна 7). Тут лише вибір звіту і вивід: жодного Where чи GroupBy —
/// усі запити живуть у Core.ReportService.
/// </summary>
internal static class ReportsCli
{
    public static int Run(string[] args)
    {
        // Прапорці (--file, --cache, --empty) не повинні сприйматися як назва звіту.
        string command = args.FirstOrDefault(a => !a.StartsWith("--")) ?? "report-top";
        IProductStore store = StoreFactory.Create(args);
        var service = new InventoryService(store);
        IReadOnlyList<Product> items = args.Contains("--empty") ? [] : service.All();

        switch (command)
        {
            case "report-top":
                Console.WriteLine("Топ-5 позицій за залишком:");
                Print(ReportService.TopByQuantity(items, 5));
                break;
            case "report-low":
                int threshold = AppConfig.Options.Warehouse.LowStockThreshold;
                Console.WriteLine($"Дефіцит (залишок < {threshold}):");
                Print(ReportService.LowStock(items, threshold));
                break;
            case "report-groups":
                Console.WriteLine("За одиницею виміру:");
                PrintGroups(ReportService.ByUnit(items));
                Console.WriteLine("За категорією (синтаксис запитів):");
                PrintGroups(ReportService.ByCategory(items));
                break;
            case "report-sum":
                var t = ReportService.Totals(items);
                Console.WriteLine($"  позицій {t.Items}, всього {t.Total}, середнє {t.Average:F2}, макс {t.Max}");
                break;
            case "report-value":
                Console.WriteLine("Топ-5 за вартістю залишку:");
                foreach (ValueLine v in ReportService.TopByValue(items, 5))
                    Console.WriteLine($"  {v.Sku,-8} {v.Name,-26} {v.Quantity,5} × {v.Price,7:F2} = {v.Value,10:F2} грн");
                break;
            case "report-demo":
                DeferredDemo(service);
                break;
            case "report-join":
                JoinDemo(service);
                break;
            case "report-bench":
                Benchmark(args.Contains("--small") ? 10_000 : 100_000);
                break;
            default:
                Console.WriteLine("report-top | report-low | report-groups | report-sum | report-value | " +
                                  "report-demo | report-join | report-bench");
                return 1;
        }
        return 0;
    }

    private static void Print(IReadOnlyList<StockLine> lines)
    {
        if (lines.Count == 0)
            Console.WriteLine("  (порожньо)");
        foreach (StockLine l in lines)
            Console.WriteLine($"  {l.Sku,-8} {l.Name,-26} {l.Quantity,6} {l.Unit}");
    }

    private static void PrintGroups(IReadOnlyList<GroupSummary> groups)
    {
        foreach (GroupSummary g in groups)
            Console.WriteLine($"  {g.Key,-11} позицій: {g.Count,3}   сумарно: {g.TotalQuantity,6}");
    }

    /// <summary>
    /// Відкладене виконання. service.All() щоразу дає новий знімок, тому джерелом беремо
    /// локальний список: його можна змінити між оголошенням запиту і його виконанням.
    /// </summary>
    private static void DeferredDemo(InventoryService service)
    {
        List<Product> source = [.. service.All()];
        IEnumerable<Product> query = source.Where(p => p.Stock < 10);   // запит побудовано, не виконано
        Console.WriteLine($"Дефіцитних до змін: {query.Count()}");

        Product clip = Product.Create("SKU-999", "Скоба", "бакалія", "шт", 2.50m);
        clip.Receive("П-DEMO", 3, null, DateOnly.FromDateTime(DateTime.Today));
        source.Add(clip);
        Console.WriteLine($"Дефіцитних після змін: {query.Count()}   ← той самий query, але джерело змінилось");

        List<Product> snapshot = query.ToList();                         // результат зафіксовано
        source.Clear();
        Console.WriteLine($"Після source.Clear(): query.Count() = {query.Count()}, snapshot.Count = {snapshot.Count}");
    }

    /// <summary>Додаткове завдання 1: Join і GroupJoin товарів з журналом руху, зібраним з подій.</summary>
    private static void JoinDemo(InventoryService service)
    {
        List<StockChangedEventArgs> journal = [];
        service.StockChanged += (_, e) => journal.Add(e);

        service.Receive("SKU-101", $"П-J{DateTime.Now:HHmmss}", 30, DateOnly.FromDateTime(DateTime.Today.AddDays(7)));
        service.Reserve("SKU-101", 20);
        service.Ship("SKU-101", 20);
        service.Reserve("SKU-301", 10);
        service.Ship("SKU-301", 10);
        service.ChangePrice("SKU-401", 23.90m);

        Console.WriteLine($"Подій у журналі: {journal.Count}");
        Console.WriteLine("Join (лише товари з рухом):");
        foreach (MovementLine m in ReportService.Movements(service.All(), journal))
            Console.WriteLine($"  {m.Sku,-8} {m.Name,-26} {m.Kind,-12} {m.Delta,5:+0;-0;0}");
        Console.WriteLine("GroupJoin (перші 5 товарів, разом із тими, що не мали руху):");
        foreach (MovementSummary s in ReportService.MovementSummary(service.All(), journal).Take(5))
            Console.WriteLine($"  {s.Sku,-8} {s.Name,-26} рухів: {s.Movements}  сумарно: {s.NetDelta,4:+0;-0;0}");
    }

    /// <summary>Додаткове завдання 4: час звітів на великій кількості записів.</summary>
    private static void Benchmark(int count)
    {
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        string[] units = ["шт", "кг", "уп", "л"];
        List<Product> data = new(count);
        for (int i = 0; i < count; i++)
        {
            Product p = Product.Create($"SKU-{i:D6}", $"Товар {i}", "бакалія", units[i % 4], 10m + i % 90);
            p.Receive("П-1", 1 + i * 7919 % 500, null, today);
            data.Add(p);
        }
        Console.WriteLine($"Записів: {data.Count:N0}");

        Measure("LowStock (один ланцюжок, ToList у кінці)", () => ReportService.LowStock(data, 10).Count);
        Measure("ToList у середині ланцюжка", () =>
            data.Where(p => p.Stock < 10).ToList()
                .OrderBy(p => p.Stock).ThenBy(p => p.Sku, StringComparer.Ordinal).ToList()
                .Select(p => new StockLine(p.Sku, p.Name, p.Stock, p.Unit)).ToList().Count);
        Measure("TopByQuantity(10)", () => ReportService.TopByQuantity(data, 10).Count);
        Measure("ByUnit (GroupBy)", () => ReportService.ByUnit(data).Count);
        Measure("Totals", () => ReportService.Totals(data).Items);

        IEnumerable<Product> lazy = data.Where(p => p.Stock < 10);
        Measure("query.Count() тричі (3 проходи)", () => lazy.Count() + lazy.Count() + lazy.Count());
        Measure("ToList один раз + Count тричі", () => { var l = lazy.ToList(); return l.Count + l.Count + l.Count; });
    }

    private static void Measure(string name, Func<int> action)
    {
        action();                                   // прогрів (JIT)
        double best = double.MaxValue;
        int result = 0;
        for (int i = 0; i < 5; i++)                 // найкращий з 5 запусків — менше шуму від GC
        {
            var sw = Stopwatch.StartNew();
            result = action();
            best = Math.Min(best, sw.Elapsed.TotalMilliseconds);
        }
        Console.WriteLine($"  {name,-44} {best,8:F2} мс   (результат {result})");
    }
}
