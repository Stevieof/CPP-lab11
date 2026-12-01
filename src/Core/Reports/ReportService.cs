using Core.Domain;
using Core.Events;

namespace Core.Reports;

/// <summary>
/// Звіти складу засобами LINQ to Objects. Методи — чисті функції: приймають IEnumerable&lt;Product&gt;
/// (а не сховище), нічого не друкують і не змінюють, а повертають готові списки DTO.
/// ToList у кінці кожного звіту матеріалізує результат: Cli може перебирати його скільки
/// завгодно разів, і запит при цьому не виконується повторно.
/// </summary>
public static class ReportService
{
    /// <summary>1) Дефіцит: фільтр + сортування + проєкція в DTO. Where стоїть перед OrderBy,
    /// щоб сортувати лише відібрані товари.</summary>
    public static IReadOnlyList<StockLine> LowStock(IEnumerable<Product> source, int threshold) =>
        source.Where(p => p.Stock < threshold)
              .OrderBy(p => p.Stock).ThenBy(p => p.Sku, StringComparer.Ordinal)
              .Select(ToLine)
              .ToList();

    /// <summary>2) Топ-N за залишком зі стабільним порядком (другий ключ — артикул).</summary>
    public static IReadOnlyList<StockLine> TopByQuantity(IEnumerable<Product> source, int n) =>
        source.TopBy(p => p.Stock, n, p => p.Sku)
              .Select(ToLine)
              .ToList();

    /// <summary>3) Групування за одиницею виміру: кількість позицій і сумарний залишок у групі.</summary>
    public static IReadOnlyList<GroupSummary> ByUnit(IEnumerable<Product> source) =>
        source.GroupBy(p => p.Unit, StringComparer.OrdinalIgnoreCase)
              .Select(g => new GroupSummary(g.Key, g.Count(), g.Sum(p => p.Stock)))
              .OrderByDescending(s => s.TotalQuantity).ThenBy(s => s.Key, StringComparer.Ordinal)
              .ToList();

    /// <summary>3a) Те саме групування за категорією, записане синтаксисом запитів
    /// (додаткове завдання 3). Компілятор перекладає його на GroupBy/OrderByDescending/Select.</summary>
    public static IReadOnlyList<GroupSummary> ByCategory(IEnumerable<Product> source) =>
        (from product in source
         group product by product.Category into g
         let total = g.Sum(p => p.Stock)
         orderby total descending, g.Key
         select new GroupSummary(g.Key, g.Count(), total))
        .ToList();

    /// <summary>4) Агрегати. Порожнє джерело не падає: Average і Max для int на порожній
    /// послідовності кидають InvalidOperationException, тому порожнечу перевіряємо раніше.</summary>
    public static (int Items, int Total, double Average, int Max) Totals(IEnumerable<Product> source)
    {
        List<Product> list = source.ToList();   // одне перебирання джерела замість чотирьох
        return list.Count == 0
            ? (0, 0, 0d, 0)
            : (list.Count, list.Sum(p => p.Stock), list.Average(p => p.Stock), list.Max(p => p.Stock));
    }

    /// <summary>5) Топ-N за вартістю залишку (Stock × Price) — другий звіт через TopBy.</summary>
    public static IReadOnlyList<ValueLine> TopByValue(IEnumerable<Product> source, int n) =>
        source.TopBy(p => p.Stock * p.Price, n, p => p.Sku)
              .Select(p => new ValueLine(p.Sku, p.Name, p.Stock, p.Price, p.Stock * p.Price))
              .ToList();

    /// <summary>6) Join товарів з журналом руху (події StockChanged): лише товари, що мали рух.</summary>
    public static IReadOnlyList<MovementLine> Movements(IEnumerable<Product> products,
                                                        IEnumerable<StockChangedEventArgs> movements) =>
        products.Join(movements,
                      product => product.Sku,
                      movement => movement.Sku,
                      (product, movement) => new MovementLine(product.Sku, product.Name,
                                                              movement.Kind.ToString(), movement.Delta),
                      StringComparer.OrdinalIgnoreCase)
                .ToList();

    /// <summary>7) GroupJoin: кожен товар з кількістю рухів, навіть якщо їх не було (0).</summary>
    public static IReadOnlyList<MovementSummary> MovementSummary(IEnumerable<Product> products,
                                                                 IEnumerable<StockChangedEventArgs> movements) =>
        products.GroupJoin(movements,
                           product => product.Sku,
                           movement => movement.Sku,
                           (product, group) => new MovementSummary(product.Sku, product.Name,
                                                                   group.Count(), group.Sum(m => m.Delta)),
                           StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(s => s.Movements).ThenBy(s => s.Sku, StringComparer.Ordinal)
                .ToList();

    private static StockLine ToLine(Product p) => new(p.Sku, p.Name, p.Stock, p.Unit);
}
