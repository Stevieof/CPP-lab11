using Core.Events;

namespace Core.Abstractions;

/// <summary>
/// Одержувач сповіщень про зміни (додаткове завдання 1). Контракт лежить у Core,
/// реалізації (консоль, файл) — у Cli, тож Core так само не знає, куди йдуть повідомлення.
/// </summary>
public interface INotificationSink
{
    void Notify(StockChangedEventArgs change);
}
