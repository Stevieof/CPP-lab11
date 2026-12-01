namespace Core;

/// <summary>
/// Порушення бізнес-правила складу: резерв понад вільний залишок, прострочена партія, повторний
/// артикул, видалення товару із залишком. На відміну від ArgumentException (некоректний аргумент
/// методу) і IOException/JsonException (збій інфраструктури), це очікувана відмова, яку можна
/// пояснити користувачеві його ж мовою.
/// </summary>
public sealed class DomainException : Exception
{
    public DomainException(string message) : base(message) { }

    public DomainException(string message, Exception inner) : base(message, inner) { }
}
