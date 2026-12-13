using System.Text.Json;
using System.Text.RegularExpressions;

namespace Aynesil.Application.Features.Notifications;

/// <summary>
/// Şablon metnindeki <c>{{değişken}}</c> yer tutucularını bildirimin payload'ındaki (JSON nesnesi) değerlerle
/// doldurur. Payload'da olmayan değişken olduğu gibi kalır; payload nesne değilse metin değişmez.
/// </summary>
public static partial class NotificationTemplateRenderer
{
    [GeneratedRegex(@"\{\{\s*([A-Za-z0-9_]+)\s*\}\}")]
    private static partial Regex Placeholder();

    public static string? Render(string? text, string payload)
    {
        if (string.IsNullOrEmpty(text) || !text.Contains("{{")) return text;

        Dictionary<string, string> values;
        try
        {
            using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(payload) ? "{}" : payload);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return text;
            values = doc.RootElement.EnumerateObject().ToDictionary(
                p => p.Name,
                p => p.Value.ValueKind == JsonValueKind.String ? p.Value.GetString() ?? "" : p.Value.GetRawText(),
                StringComparer.Ordinal);
        }
        catch (JsonException)
        {
            return text;
        }

        return Placeholder().Replace(text, m => values.TryGetValue(m.Groups[1].Value, out var v) ? v : m.Value);
    }
}
