using Core.Domain;

namespace Core.Abstractions;

/// <summary>
/// Асинхронний імпорт каталогу. Межа async проходить саме тут, бо читання файлу (а з тижня 13 —
/// HTTP) — це очікування введення-виведення, під час якого потік не повинен блокуватися.
/// </summary>
public interface IProductImporter
{
    /// <summary>Увесь файл одним списком. Скасування перевіряється між записами.</summary>
    Task<IReadOnlyList<Product>> LoadAsync(string path, CancellationToken ct = default,
                                           IProgress<int>? progress = null);

    /// <summary>Потоковий варіант: товари віддаються по одному, ще до кінця читання файлу.</summary>
    IAsyncEnumerable<Product> StreamAsync(string path, CancellationToken ct = default);
}
