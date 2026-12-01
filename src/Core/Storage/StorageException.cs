namespace Core.Storage;

/// <summary>
/// Технічна помилка сховища: файл даних пошкоджено або недоступний. Не DomainException — правило
/// складу тут не порушено; вихідний виняток (JsonException, IOException) лишається в InnerException.
/// </summary>
public sealed class StorageException(string message, Exception inner) : Exception(message, inner);
