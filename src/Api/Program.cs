using Api.Endpoints;
using Api.Errors;
using Core.Abstractions;
using Core.Services;
using Infrastructure;
using Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();                       // формат помилок RFC 9457
builder.Services.AddExceptionHandler<DomainExceptionHandler>();

// Рядок підключення — з конфігурації (ConnectionStrings:AppDb). Відносний шлях до файлу БД
// рахується від каталогу застосунку (ContentRootPath), а не від поточного каталогу процесу.
string raw = builder.Configuration.GetConnectionString("AppDb") ?? "Data Source=data/app.db";
var csb = new SqliteConnectionStringBuilder(raw);
if (!Path.IsPathRooted(csb.DataSource))
    csb.DataSource = Path.Combine(builder.Environment.ContentRootPath, csb.DataSource);
Directory.CreateDirectory(Path.GetDirectoryName(csb.DataSource)!);

// DbContext і сховище — Scoped: свій контекст на кожен HTTP-запит (DbContext не потокобезпечний).
// Маршрути тижня 10 не змінились — змінилась лише ця реєстрація.
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(csb.ConnectionString));
builder.Services.AddScoped<IProductStore, EfProductStore>();
builder.Services.AddScoped(sp => new InventoryService(sp.GetRequiredService<IProductStore>()));

var app = builder.Build();

// Міграції при старті — лише в Development; у Production схему оновлюють командою dotnet ef.
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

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
