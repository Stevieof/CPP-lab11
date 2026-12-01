namespace Core.Configuration;

/// <summary>
/// Налаштування застосунку. Звичайні класи з init-властивостями: Core не знає, звідки вони
/// прийдуть (appsettings.json, змінні середовища, аргументи) — це вирішує точка входу.
/// Значення за замовчуванням діють, якщо ключа немає в жодному джерелі.
/// </summary>
public sealed class AppOptions
{
    public string EnvironmentName { get; init; } = "Development";
    public StorageOptions Storage { get; init; } = new();
    public LoggingOptions Logging { get; init; } = new();
    public WarehouseOptions Warehouse { get; init; } = new();
}

public sealed class StorageOptions
{
    /// <summary>Каталог даних: відносний (від базового каталогу) або абсолютний.</summary>
    public string DataPath { get; init; } = "data";

    public string FileName { get; init; } = "items.json";

    /// <summary>
    /// true — відносний DataPath відраховується від системного каталогу локальних даних
    /// користувача (LocalApplicationData/CrossApp), а не від каталогу програми (профіль Production).
    /// </summary>
    public bool UseLocalAppData { get; init; }

    /// <summary>
    /// Повний шлях до файлу даних. Будується лише через Path.Combine — роздільник каталогів
    /// підставляє сама ОС. Каталог створюється, якщо його ще немає.
    /// </summary>
    public string ResolveFullPath(string baseDir)
    {
        string root;
        if (Path.IsPathRooted(DataPath))
            root = DataPath;
        else if (UseLocalAppData)
            root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
                                                          Environment.SpecialFolderOption.Create), "CrossApp", DataPath);
        else
            root = Path.Combine(baseDir, DataPath);

        Directory.CreateDirectory(root);
        return Path.GetFullPath(Path.Combine(root, FileName));
    }
}

public sealed class LoggingOptions
{
    /// <summary>Trace, Debug, Information, Warning, Error.</summary>
    public string MinimumLevel { get; init; } = "Information";
}

/// <summary>Налаштування предметної області «Склад».</summary>
public sealed class WarehouseOptions
{
    /// <summary>Одиниця виміру, якщо у файлі імпорту її не вказано.</summary>
    public string DefaultUnit { get; init; } = "шт";

    /// <summary>Поріг для звіту дефіциту (report-low).</summary>
    public int LowStockThreshold { get; init; } = 10;
}
