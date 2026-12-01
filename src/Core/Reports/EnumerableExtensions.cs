namespace Core.Reports;

/// <summary>Додаткове завдання 2: власний метод-розширення для топ-N.</summary>
public static class EnumerableExtensions
{
    /// <summary>
    /// Перші n елементів за спаданням ключа. Другий ключ (tieBreaker, за зростанням, Ordinal)
    /// робить порядок однаковим за кожного запуску, навіть якщо значення ключа збігаються.
    /// </summary>
    public static IEnumerable<T> TopBy<T, TKey>(this IEnumerable<T> source, Func<T, TKey> key, int n,
                                                Func<T, string> tieBreaker)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfNegative(n);
        return source.OrderByDescending(key).ThenBy(tieBreaker, StringComparer.Ordinal).Take(n);
    }
}
