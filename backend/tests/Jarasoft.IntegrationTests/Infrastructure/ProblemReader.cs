using System.Text.Json;

namespace Jarasoft.IntegrationTests.Infrastructure;

internal static class ProblemReader
{
    public static async Task<JsonElement> ReadJsonAsync(this HttpResponseMessage response)
        => JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;

    /// <summary>Códigos de error de negocio devueltos en ProblemDetails.extensions.errors.</summary>
    public static async Task<string[]> ReadErrorCodesAsync(this HttpResponseMessage response)
        => (await response.ReadJsonAsync()).GetProperty("errors").EnumerateArray()
            .Select(e => e.GetProperty("code").GetString()!).ToArray();
}
