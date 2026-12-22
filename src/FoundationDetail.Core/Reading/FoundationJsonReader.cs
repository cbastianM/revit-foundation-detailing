using System.Text.Json;

namespace FoundationDetail.Core;

/// <summary>Lee el JSON de FoundationAPP y lo convierte en <see cref="FoundationDocument"/>.</summary>
public static class FoundationJsonReader
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    /// <exception cref="FormatException">El archivo no es un JSON válido.</exception>
    /// <exception cref="IOException">No se puede leer el archivo.</exception>
    public static FoundationDocument Read(string path)
    {
        using var stream = File.OpenRead(path);
        try
        {
            return JsonSerializer.Deserialize<FoundationDocument>(stream, Options)
                   ?? throw new FormatException("El archivo JSON está vacío.");
        }
        catch (JsonException ex)
        {
            throw new FormatException($"JSON no válido: {ex.Message}", ex);
        }
    }
}
