using System.Text.Json;
using Core;
using Core.Abstractions;
using Core.Import;
using Core.Services;

/// <summary>
/// Асинхронний імпорт (лабораторна 8). Ланцюжок токена: Cli (CancellationTokenSource) →
/// InventoryService.ImportAsync → JsonProductImporter.LoadAsync → DeserializeAsync.
/// </summary>
internal static class ImportCli
{
    public static async Task<int> RunAsync(string[] args)
    {
        string? path = args.Skip(1).FirstOrDefault(a => !a.StartsWith("--"));
        bool big = args[0] == "--import-big";
        string dataPath = big ? CreateBigFile(int.TryParse(path, out int n) ? n : 300_000)
                              : path ?? AppConfig.Sample("import.json");

        IProductStore store = StoreFactory.Create(args);
        var service = new InventoryService(store);
        var importer = new JsonProductImporter(AppConfig.Options.Warehouse.DefaultUnit);

        // Додаткове завдання 2: зв'язані токени — Ctrl+C користувача і таймаут.
        using var userCts = new CancellationTokenSource();
        using var timeoutCts = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) => { e.Cancel = true; userCts.Cancel(); };
        if (Option(args, "--timeout") is int ms)
            timeoutCts.CancelAfter(TimeSpan.FromMilliseconds(ms));
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(userCts.Token, timeoutCts.Token);

        // Додаткове завдання 3: IProgress<int>. Власна реалізація друкує одразу, у тому самому
        // потоці (Progress<T> у консолі перекидає виклик у пул потоків, і рядки можуть запізнитись).
        IProgress<int>? progress = args.Contains("--progress") ? new ConsoleProgress() : null;

        Console.WriteLine($"Файл: {Path.GetFileName(dataPath)}; товарів у сховищі до імпорту: {service.All().Count}");
        try
        {
            int added = args.Contains("--stream")
                ? await service.ImportStreamAsync(importer, dataPath, linked.Token)
                : await service.ImportAsync(importer, dataPath, linked.Token, progress);
            Console.WriteLine($"Імпортовано записів: {added}; у сховищі тепер: {service.All().Count}");
            return 0;
        }
        catch (OperationCanceledException)   // має стояти перед загальнішими catch
        {
            string why = timeoutCts.IsCancellationRequested ? "таймаут" : "Ctrl+C";
            Console.WriteLine($"Імпорт скасовано ({why}). У сховищі: {service.All().Count}");
            return 2;
        }
        catch (DomainException ex)
        {
            Console.WriteLine($"Дані відхилено: {ex.Message}");
            if (ex.InnerException is JsonException json)
                Console.WriteLine($"  причина: {json.GetType().Name} — {json.Message.Split('.')[0]}");
            return 3;
        }
        catch (FileNotFoundException)
        {
            Console.WriteLine($"Файл не знайдено: {dataPath}");
            return 1;
        }
        finally
        {
            if (big)
                File.Delete(dataPath);
        }
    }

    private static int? Option(string[] args, string name) =>
        args.FirstOrDefault(a => a.StartsWith(name + "=")) is { } arg && int.TryParse(arg[(name.Length + 1)..], out int v)
            ? v : null;

    /// <summary>Великий файл для демонстрації скасування: створюється в тимчасовому каталозі ОС.</summary>
    private static string CreateBigFile(int count)
    {
        string path = Path.Combine(Path.GetTempPath(), $"crossapp-big-{Guid.NewGuid():N}.json");
        using var writer = new StreamWriter(path);
        writer.Write('[');
        for (int i = 0; i < count; i++)
        {
            if (i > 0)
                writer.Write(',');
            writer.Write($"{{\"sku\":\"SKU-B{i:D6}\",\"name\":\"Товар {i}\",\"category\":\"бакалія\",\"unit\":\"шт\",\"price\":{10 + i % 90}}}");
        }
        writer.Write(']');
        Console.WriteLine($"Згенеровано {count:N0} записів у {Path.GetFileName(path)}");
        return path;
    }

    /// <summary>Друкує відсотки щоразу, коли імпорт перетинає наступні 10 %.</summary>
    private sealed class ConsoleProgress : IProgress<int>
    {
        private int _shown = -1;

        public void Report(int value)
        {
            if (value / 10 == _shown)
                return;
            _shown = value / 10;
            Console.WriteLine($"  прочитано {value}%");
        }
    }
}
