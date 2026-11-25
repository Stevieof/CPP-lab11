using System.Text.Json;
using Core.Dto;

namespace Core.Import;

public static class ProductJsonImporter
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    public static ImportResult<ProductDto> Load(string path, Action<string>? onSkipped = null)
    {
        string json = File.ReadAllText(path);
        try
        {
            List<ProductDto> items = JsonSerializer.Deserialize<List<ProductDto>>(json, Options) ?? [];
            return new ImportResult<ProductDto>(items, []);
        }
        catch (JsonException ex)
        {
            string message = $"некоректний JSON: {ex.Message}";
            onSkipped?.Invoke(message);
            return new ImportResult<ProductDto>([], [message]);
        }
    }
}
