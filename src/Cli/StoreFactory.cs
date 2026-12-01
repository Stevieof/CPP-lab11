using Core.Abstractions;
using Core.Storage;

/// <summary>
/// Вибір сховища за аргументами. Частина composition root, тому лежить у Cli: лише тут дозволено
/// знати конкретні класи сховищ. Шлях до файлу даних приходить з конфігурації (лабораторна 9).
/// </summary>
internal static class StoreFactory
{
    public static string DataPath => AppConfig.DataFile;

    public static IProductStore Create(IReadOnlyCollection<string> options)
    {
        IProductStore store = options.Contains("--file")
            ? new JsonFileProductStore(DataPath)
            : new InMemoryProductStore(SampleData.Products());

        return options.Contains("--cache") ? new CachingProductStore(store) : store;
    }
}
