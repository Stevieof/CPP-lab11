using Core.Domain;
using Core.Storage;

/// <summary>Команди лабораторної 9: config, export, import-json.</summary>
internal static class ConfigCli
{
    public static int Run(string[] args)
    {
        string command = args[0];
        PrintHeader();
        try
        {
            switch (command)
            {
                case "config":
                    PrintKeys();
                    return 0;
                case "export":
                {
                    IReadOnlyList<Product> products = SampleData.Products();
                    new JsonFileProductStore(AppConfig.DataFile).ReplaceAll(products);
                    Console.WriteLine($"Експортовано {products.Count} записів.");
                    return 0;
                }
                case "import-json":
                {
                    if (!File.Exists(AppConfig.DataFile))
                    {
                        Console.WriteLine("Файлу даних ще немає — спершу виконайте export.");
                        return 1;
                    }
                    IReadOnlyList<Product> products = new JsonFileProductStore(AppConfig.DataFile).GetAll();
                    Console.WriteLine($"Імпортовано {products.Count} записів. Перші 3:");
                    foreach (Product p in products.Take(3))
                        Console.WriteLine($"  {p}");
                    return 0;
                }
            }
        }
        catch (StorageException ex)
        {
            Console.WriteLine($"Помилка сховища: {ex.Message}");
            AppConfig.Log("Debug", $"причина: {ex.InnerException?.GetType().Name}");
            return 3;
        }
        return 1;
    }

    private static void PrintHeader()
    {
        string? apiKey = AppConfig.Root["Integration:ApiKey"];
        Console.WriteLine($"Середовище: {AppConfig.EnvironmentName}");
        Console.WriteLine($"Файл даних : {AppConfig.DataFile}");
        // Сам ключ не друкується ніколи — лише факт наявності.
        Console.WriteLine(apiKey is null ? "ApiKey: не заданий" : $"ApiKey: присутній, довжина {apiKey.Length}");
        AppConfig.Log("Debug", $"поточний каталог: {Environment.CurrentDirectory}");
        AppConfig.Log("Debug", $"базовий каталог : {AppContext.BaseDirectory}");
    }

    private static void PrintKeys()
    {
        Console.WriteLine("Ключ                          | Значення");
        Console.WriteLine(new string('-', 64));
        foreach (string key in new[]
                 {
                     "EnvironmentName", "Logging:MinimumLevel", "Storage:DataPath", "Storage:FileName",
                     "Storage:UseLocalAppData", "Warehouse:DefaultUnit", "Warehouse:LowStockThreshold"
                 })
            Console.WriteLine($"{key,-30}| {AppConfig.Root[key] ?? "(за замовчуванням)"}");
        string? legacy = Environment.GetEnvironmentVariable("CROSSAPP_DATA_PATH");
        Console.WriteLine($"{"CROSSAPP_DATA_PATH",-30}| {legacy ?? "(не задано)"}");
    }
}
