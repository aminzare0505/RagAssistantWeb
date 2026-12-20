using System.Net;
using System.Text.Json;
using RagAssistant.Client.Generated;
using RagAssistant.Web.Localization;

namespace RagAssistant.Web.Account;

internal static class AccountApiResults
{
    public static AccountResult<T> MapFailure<T>(
        int? statusCode,
        string? message,
        IReadOnlyList<string>? errors,
        string fallbackMessage,
        LocalizationService loc,
        RagAssistant.Client.Generated.QuotaExceededDetail? quota = null)
    {
        var errorList = errors ?? [];

        return statusCode switch
        {
            (int)HttpStatusCode.BadRequest => AccountResult<T>.Failure(
                First(message, loc["Account.Msg.ValidationFailed"]),
                errorList,
                statusCode,
                quota),
            (int)HttpStatusCode.Unauthorized => AccountResult<T>.Failure(
                loc["Account.Msg.SessionExpired"],
                null,
                statusCode,
                quota),
            (int)HttpStatusCode.Forbidden => AccountResult<T>.Failure(
                loc["Account.Msg.Forbidden"],
                null,
                statusCode,
                quota),
            (int)HttpStatusCode.NotFound => AccountResult<T>.Failure(
                First(message, loc["Account.Msg.NotFound"]),
                errorList,
                statusCode,
                quota),
            (int)HttpStatusCode.Conflict => AccountResult<T>.Failure(
                First(message, loc["Account.Msg.Conflict"]),
                errorList,
                statusCode,
                quota),
            >= 500 => AccountResult<T>.Failure(
                loc["Account.Msg.ServerError"],
                null,
                statusCode,
                quota),
            _ => AccountResult<T>.Failure(
                First(message, fallbackMessage),
                errorList,
                statusCode,
                quota),
        };
    }

    public static (string? Message, IReadOnlyList<string> Errors) Extract(ApiException exception)
    {
        if (string.IsNullOrWhiteSpace(exception.Response))
        {
            return (null, []);
        }

        try
        {
            using var document = JsonDocument.Parse(exception.Response);
            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object)
            {
                return (null, []);
            }

            var message = GetString(root, "message")
                          ?? GetString(root, "detail")
                          ?? GetString(root, "title");
            var errors = GetErrors(root);

            return (message, errors);
        }
        catch (JsonException)
        {
            return (null, []);
        }
    }

    public static string First(string? message, string fallback)
        => string.IsNullOrWhiteSpace(message) ? fallback : message.Trim();

    public static IReadOnlyList<string> ToErrors(ICollection<string>? errors)
        => errors is { Count: > 0 }
            ? errors.Where(error => !string.IsNullOrWhiteSpace(error)).Select(error => error.Trim()).ToArray()
            : [];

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
        => TryGetProperty(element, name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static IReadOnlyList<string> GetErrors(JsonElement element)
    {
        if (!TryGetProperty(element, "errors", out var errors))
        {
            return [];
        }

        var result = new List<string>();

        if (errors.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in errors.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(item.GetString()))
                {
                    result.Add(item.GetString()!.Trim());
                }
            }
        }
        else if (errors.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in errors.EnumerateObject())
            {
                if (property.Value.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in property.Value.EnumerateArray())
                    {
                        if (item.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(item.GetString()))
                        {
                            result.Add(item.GetString()!.Trim());
                        }
                    }
                }
                else if (property.Value.ValueKind == JsonValueKind.String
                         && !string.IsNullOrWhiteSpace(property.Value.GetString()))
                {
                    result.Add(property.Value.GetString()!.Trim());
                }
            }
        }

        return result;
    }
}
