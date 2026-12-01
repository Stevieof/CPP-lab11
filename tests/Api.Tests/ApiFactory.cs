using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace Api.Tests;

/// <summary>
/// Api з окремою тимчасовою БД SQLite на кожен тест: рядок підключення перевизначається тим самим
/// ключем ConnectionStrings:AppDb, який читає Program.cs. Схему створює Database.Migrate() при старті.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public string DatabasePath { get; } = Path.Combine(Path.GetTempPath(), $"crossapp-api-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("ConnectionStrings:AppDb", $"Data Source={DatabasePath}");

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        SqliteConnection.ClearAllPools();   // пул з'єднань тримає файл відкритим
        File.Delete(DatabasePath);
    }
}
