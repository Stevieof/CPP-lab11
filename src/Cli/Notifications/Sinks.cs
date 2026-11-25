using Core.Abstractions;
using Core.Events;

/// <summary>Пише кожне сповіщення в консоль.</summary>
internal sealed class ConsoleSink : INotificationSink
{
    public void Notify(StockChangedEventArgs change) => Console.WriteLine($"  [sink] {change}");
}

/// <summary>Дописує кожне сповіщення в текстовий файл; каталог створює сам.</summary>
internal sealed class FileSink : INotificationSink
{
    private readonly string _path;

    public FileSink(string path)
    {
        _path = path;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
    }

    public void Notify(StockChangedEventArgs change)
    {
        try
        {
            File.AppendAllText(_path, change + Environment.NewLine);
        }
        catch (IOException ex)
        {
            Console.WriteLine($"  [файл {_path} недоступний: {ex.Message}]");
        }
    }
}

/// <summary>Компонувальник: сервіс бачить одного одержувача, а повідомлення йде в кілька.</summary>
internal sealed class CompositeSink(params INotificationSink[] sinks) : INotificationSink
{
    public void Notify(StockChangedEventArgs change)
    {
        foreach (INotificationSink sink in sinks)
            sink.Notify(change);
    }

    public override string ToString() =>
        $"CompositeSink({string.Join(", ", sinks.Select(s => s.GetType().Name))})";
}
