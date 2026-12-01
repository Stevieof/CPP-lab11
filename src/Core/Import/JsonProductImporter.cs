using System.Runtime.CompilerServices;
using System.Text.Json;
using Core.Abstractions;
using Core.Domain;
using Core.Dto;

namespace Core.Import;

/// <summary>
/// Асинхронний JSON-імпортер: справжнє async-читання через FileStream(useAsync: true) і
/// JsonSerializer.DeserializeAsync, без Task.Run. Поганий запис — DomainException з номером запису;
/// зіпсований JSON — теж DomainException, але з JsonException усередині (InnerException).
/// </summary>
public sealed class JsonProductImporter(string? defaultUnit = null) : IProductImporter
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    /// <summary>Одиниця для записів без unit (ключ Warehouse:DefaultUnit, лабораторна 9).</summary>
    private readonly string? _defaultUnit = defaultUnit;

    public async Task<IReadOnlyList<Product>> LoadAsync(string path, CancellationToken ct = default,
                                                        IProgress<int>? progress = null)
    {
        ct.ThrowIfCancellationRequested();   // уже скасований токен — навіть файл не відкриваємо
        await using FileStream stream = Open(path);

        List<ProductDto> dtos;
        try
        {
            dtos = await JsonSerializer.DeserializeAsync<List<ProductDto>>(stream, Options, ct)
                   ?? throw new DomainException($"Файл {Path.GetFileName(path)} не містить списку товарів.");
        }
        catch (JsonException ex)
        {
            throw new DomainException($"Файл {Path.GetFileName(path)}: некоректний JSON ({ex.Path}).", ex);
        }

        var result = new List<Product>(dtos.Count);
        int lastPercent = -1;
        for (int i = 0; i < dtos.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            result.Add(Convert(dtos[i], i));

            int percent = (i + 1) * 100 / dtos.Count;
            if (percent != lastPercent)
            {
                progress?.Report(percent);
                lastPercent = percent;
            }
        }
        return result;
    }

    /// <summary>
    /// Додаткове завдання 1. [EnumeratorCancellation] з'єднує токен параметра з токеном, який
    /// передають через WithCancellation(...) у await foreach.
    /// </summary>
    public async IAsyncEnumerable<Product> StreamAsync(string path,
                                                       [EnumeratorCancellation] CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        await using FileStream stream = Open(path);
        int i = 0;
        await foreach (ProductDto? dto in JsonSerializer.DeserializeAsyncEnumerable<ProductDto>(stream, Options, ct))
        {
            ct.ThrowIfCancellationRequested();
            yield return Convert(dto ?? throw new DomainException($"Запис {i + 1}: порожній об'єкт."), i);
            i++;
        }
    }

    private static FileStream Open(string path) =>
        new(path, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 4096, useAsync: true);

    private Product Convert(ProductDto dto, int index)
    {
        if (string.IsNullOrWhiteSpace(dto.Unit) && !string.IsNullOrWhiteSpace(_defaultUnit))
            dto = dto with { Unit = _defaultUnit };
        try
        {
            return Product.FromDto(dto);
        }
        catch (ArgumentException ex)   // аргумент Create некоректний → для імпорту це погані дані
        {
            throw new DomainException($"Запис {index + 1} ({dto.Sku}): {ex.Message.Split(" (Parameter")[0]}", ex);
        }
    }
}
