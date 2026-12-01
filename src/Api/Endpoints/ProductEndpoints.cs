using Api.Contracts;
using Core.Abstractions;
using Core.Reports;
using Core.Services;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints;

/// <summary>
/// Маршрути /api/products. Обробники лише перекладають HTTP на виклики InventoryService і назад:
/// правила складу живуть у Core. Сервіс і сховище приходять параметрами з DI.
/// </summary>
public static class ProductEndpoints
{
    public static void MapProducts(this WebApplication app)
    {
        RouteGroupBuilder group = app.MapGroup("/api/products").WithTags("Products");

        group.MapGet("/", (InventoryService service) =>
                TypedResults.Ok(service.All().OrderBy(p => p.Sku, StringComparer.Ordinal)
                                       .Select(p => p.ToResponse()).ToList()))
             .WithSummary("Усі товари");

        group.MapGet("/low-stock", (InventoryService service, int threshold = 10) =>
                TypedResults.Ok(ReportService.LowStock(service.All(), threshold)))
             .WithSummary("Дефіцит: товари із залишком менше threshold");

        group.MapGet("/search", Results<Ok<PageResponse<ProductResponse>>, ValidationProblem>
                (InventoryService service, string? search, int page = 1, int pageSize = 20) =>
            {
                if (page < 1 || pageSize is < 1 or > 100)
                    return TypedResults.ValidationProblem(new Dictionary<string, string[]>
                    {
                        ["page"] = ["page ≥ 1, pageSize від 1 до 100."]
                    });
                var found = service.All()
                    .Where(p => string.IsNullOrWhiteSpace(search)
                                || p.Name.Contains(search, StringComparison.OrdinalIgnoreCase)
                                || p.Sku.Contains(search, StringComparison.OrdinalIgnoreCase))
                    .OrderBy(p => p.Sku, StringComparer.Ordinal)
                    .ToList();
                var items = found.Skip((page - 1) * pageSize).Take(pageSize).Select(p => p.ToResponse()).ToList();
                return TypedResults.Ok(new PageResponse<ProductResponse>(items, found.Count, page, pageSize));
            })
             .WithSummary("Пошук і пагінація (додатково)");

        group.MapGet("/{sku}", Results<Ok<ProductResponse>, ProblemHttpResult> (string sku, InventoryService service) =>
                service.Find(sku) is { } found ? TypedResults.Ok(found.ToResponse()) : NotFound(sku))
             .WithSummary("Товар за артикулом");

        group.MapPost("/", Results<Created<ProductResponse>, ValidationProblem>
                (SaveProductRequest request, InventoryService service) =>
            {
                if (!request.TryValidate(out var errors))
                    return TypedResults.ValidationProblem(errors);
                var created = service.Register(request.ToDto());   // повторний артикул → DomainException → 409
                return TypedResults.Created($"/api/products/{created.Sku}", created.ToResponse());
            })
             .WithSummary("Нова картка товару");

        group.MapPut("/{sku}", Results<Ok<ProductResponse>, ProblemHttpResult, ValidationProblem>
                (string sku, SaveProductRequest request, InventoryService service) =>
            {
                if (!request.TryValidate(out var errors))
                    return TypedResults.ValidationProblem(errors);
                if (!string.Equals(request.Sku!.Trim(), sku, StringComparison.OrdinalIgnoreCase))
                    return TypedResults.ValidationProblem(new Dictionary<string, string[]>
                    {
                        ["Sku"] = ["Артикул у тілі має збігатися з артикулом у маршруті."]
                    });
                if (service.Find(sku) is null)
                    return NotFound(sku);
                // PUT замінює картку повністю; партії й резерв — стан складу, вони лишаються.
                return TypedResults.Ok(service.UpdateCard(request.ToDto()).ToResponse());
            })
             .WithSummary("Заміна картки товару");

        group.MapDelete("/{sku}", Results<NoContent, ProblemHttpResult> (string sku, InventoryService service) =>
            {
                if (service.Find(sku) is null)
                    return NotFound(sku);
                service.Remove(sku);   // товар із залишком → DomainException → 409
                return TypedResults.NoContent();
            })
             .WithSummary("Видалення картки (лише з нульовим залишком)");

        group.MapPost("/{sku}/receipts", Results<Ok<ProductResponse>, ProblemHttpResult, ValidationProblem>
                (string sku, ReceiveRequest request, InventoryService service) =>
            {
                if (!request.TryValidate(out var errors))
                    return TypedResults.ValidationProblem(errors);
                if (service.Find(sku) is null)
                    return NotFound(sku);
                return TypedResults.Ok(service.Receive(sku, request.BatchNo!, request.Quantity, request.ExpiryDate)
                                              .ToResponse());
            })
             .WithSummary("Надходження партії");
    }

    /// <summary>404 у тому самому форматі ProblemDetails, що й інші помилки.</summary>
    private static ProblemHttpResult NotFound(string sku) =>
        TypedResults.Problem(statusCode: StatusCodes.Status404NotFound, title: "Товар не знайдено",
                             detail: $"Немає товару з артикулом {sku}.");
}
