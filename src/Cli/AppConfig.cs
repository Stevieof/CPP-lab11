using System.Reflection;
using Core.Configuration;
using Microsoft.Extensions.Configuration;

/// <summary>
/// Збирання конфігурації (лабораторна 9). Пізніше джерело перекриває раніше:
/// appsettings.json → appsettings.{Env}.json → user-secrets → змінні CROSSAPP_* → аргументи.
/// Пакети конфігурації підключено лише до Cli: Core отримує готовий AppOptions.
/// </summary>
internal static class AppConfig
{
    public static IConfigurationRoot Root { get; private set; } = null!;
    public static AppOptions Options { get; private set; } = new();
    public static StorageOptions Storage { get; private set; } = new();
    public static string DataFile { get; private set; } = "";
    public static string EnvironmentName { get; private set; } = "Development";

    public static void Load(string[] args)
    {
        EnvironmentName = Environment.GetEnvironmentVariable("CROSSAPP_ENVIRONMENT") ?? "Development";
        Root = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)          // не поточний каталог: appsettings лежить поруч із dll
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .AddJsonFile($"appsettings.{EnvironmentName}.json", optional: true)
            .AddUserSecrets(Assembly.GetExecutingAssembly(), optional: true)
            .AddEnvironmentVariables(prefix: "CROSSAPP_")   // CROSSAPP_Storage__DataPath → Storage:DataPath
            .AddCommandLine(args)                           // --Storage:DataPath=tmp
            .Build();

        Options = Root.Get<AppOptions>() ?? new AppOptions();

        // Проста змінна CROSSAPP_DATA_PATH перекриває розділ Storage повністю.
        string? legacy = Environment.GetEnvironmentVariable("CROSSAPP_DATA_PATH");
        Storage = new StorageOptions
        {
            DataPath = string.IsNullOrWhiteSpace(legacy) ? Options.Storage.DataPath : legacy,
            FileName = Options.Storage.FileName,
            UseLocalAppData = Options.Storage.UseLocalAppData
        };
        DataFile = Storage.ResolveFullPath(AppContext.BaseDirectory);
    }

    /// <summary>Зразок вхідного файлу з data/ репозиторію, скопійований у samples/ поруч із програмою.</summary>
    public static string Sample(string fileName) => Path.Combine(AppContext.BaseDirectory, "samples", fileName);

    private static readonly string[] Levels = ["Trace", "Debug", "Information", "Warning", "Error"];

    /// <summary>Найпростіший логер: рядок друкується, якщо рівень не нижчий за Logging:MinimumLevel.</summary>
    public static void Log(string level, string message)
    {
        int min = Array.IndexOf(Levels, Options.Logging.MinimumLevel);
        if (Array.IndexOf(Levels, level) >= Math.Max(min, 0))
            Console.WriteLine($"[{level}] {message}");
    }
}
