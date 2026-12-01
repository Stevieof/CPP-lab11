using Core;
using Microsoft.AspNetCore.Diagnostics;

namespace Api.Errors;

/// <summary>
/// Додаткове завдання 3: доменні винятки перетворюються на керовані відповіді в форматі
/// ProblemDetails (RFC 9457), а не на 500 зі stack trace. DomainException — 409 Conflict
/// (запит коректний, але суперечить стану: резерв понад залишок, повторний артикул),
/// ArgumentException — 400 (значення, яке пропустила валідація запиту, не прийняв домен).
/// BadHttpRequestException (тіло не розібралося) — 400. Решта винятків іде далі до стандартного обробника — 500 без деталей.
/// </summary>
public sealed class DomainExceptionHandler(IProblemDetailsService problems) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        (int status, string title) = exception switch
        {
            // тіло не розібралося: порожнє, кривий JSON, "price":"abc" — це помилка клієнта, а не 500
            BadHttpRequestException bad => (bad.StatusCode, "Тіло запиту не вдалося прочитати."),
            DomainException => (StatusCodes.Status409Conflict, "Операцію відхилено правилами складу."),
            ArgumentException => (StatusCodes.Status400BadRequest, "Некоректне значення."),
            _ => (0, "")
        };
        if (status == 0)
            return false;

        context.Response.StatusCode = status;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            Exception = exception,
            ProblemDetails = { Status = status, Title = title, Detail = exception.Message.Split(" (Parameter")[0] }
        });
    }
}
