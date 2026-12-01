using Api.Endpoints;
using Api.Errors;
using Core.Abstractions;
using Core.Services;
using Core.Storage;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();                       // формат помилок RFC 9457
builder.Services.AddExceptionHandler<DomainExceptionHandler>();

// Сховище в пам'яті — Singleton: один словник на весь час роботи Api (потокобезпечний, під lock).
// Сервіс — Scoped: свій екземпляр на кожен HTTP-запит; підписки на його події не живуть довше запиту.
builder.Services.AddSingleton<IProductStore>(_ => new InMemoryProductStore());
builder.Services.AddScoped(sp => new InventoryService(sp.GetRequiredService<IProductStore>()));

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();                 // /openapi/v1.json
    app.MapScalarApiReference();      // /scalar/v1
}

app.MapGet("/health", () => TypedResults.Ok(new { status = "ok" })).WithTags("Service");
app.MapProducts();

app.Run();

/// <summary>Потрібен WebApplicationFactory в інтеграційних тестах (tests/Api.Tests).</summary>
public partial class Program;
