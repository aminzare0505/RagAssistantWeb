using System.Globalization;
using System.Text.Json;
using RagAssistant.Client.Generated;

namespace RagAssistant.Web.Account;

/// <summary>
/// Reads the optional structured <c>quota</c> object that the Backend adds to quota refusals.
/// </summary>
public static class QuotaExceededParser
{
    public static QuotaExceededDetail? FromApiException(ApiException exception)
        => exception is null ? null : ParseJson(exception.Response);

    public static QuotaExceededDetail? ParseJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            return ParseElement(document.RootElement);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static QuotaExceededDetail? ParseElement(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object
            || !TryGetProperty(root, "quota", out var quota)
            || quota.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        return new QuotaExceededDetail
        {
            Dimension = GetString(quota, "dimension"),
            CurrentUsage = GetLong(quota, "currentUsage") ?? 0,
            Limit = GetLong(quota, "limit") ?? 0,
            Remaining = GetLong(quota, "remaining") ?? 0,
            PeriodType = GetString(quota, "periodType"),
            PeriodStartUtc = GetDate(quota, "periodStartUtc"),
            PeriodEndUtc = GetDate(quota, "periodEndUtc"),
            NextResetUtc = GetDate(quota, "nextResetUtc"),
            IsExhausted = GetBool(quota, "isExhausted") ?? false,
            RecommendedAction = GetString(quota, "recommendedAction"),
        };
    }

    private static bool TryGetProperty(JsonElement element, string name, out JsonElement value)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    value = property.Value;
                    return true;
                }
            }
        }

        value = default;
        return false;
    }

    private static string? GetString(JsonElement element, string name)
    {
        if (!TryGetProperty(element, name, out var value) || value.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var text = value.GetString();
        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }

    private static long? GetLong(JsonElement element, string name)
    {
        if (!TryGetProperty(element, name, out var value) || value.ValueKind != JsonValueKind.Number)
        {
            return null;
        }

        if (value.TryGetInt64(out var number))
        {
            return number;
        }

        return value.TryGetDouble(out var doubleValue)
            ? (long)Math.Round(doubleValue)
            : null;
    }

    private static bool? GetBool(JsonElement element, string name)
    {
        if (!TryGetProperty(element, name, out var value))
        {
            return null;
        }

        return value.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => null,
        };
    }

    private static DateTimeOffset? GetDate(JsonElement element, string name)
    {
        var text = GetString(element, name);

        return text is not null
               && DateTimeOffset.TryParse(
                   text,
                   CultureInfo.InvariantCulture,
                   DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                   out var parsed)
            ? parsed
            : null;
    }
}
