using System.Text.Json;
using RagAssistant.Client.Generated;
using RagAssistant.Web.Localization;

namespace RagAssistant.Web.Demo;

internal static class DemoApiResults
{
    public static DemoResult<T> MapFailure<T>(
        int? statusCode,
        string? message,
        IReadOnlyList<string>? errors,
        string fallbackMessage,
        LocalizationService loc)
    {
        var errorList = errors ?? [];

        return statusCode switch
        {
            (int)System.Net.HttpStatusCode.BadRequest => DemoResult<T>.Failure(
                First(message, loc["Demo.Msg.ValidationFailed"]),
                errorList,
                statusCode),
            (int)System.Net.HttpStatusCode.Unauthorized => DemoResult<T>.Failure(
                loc["Demo.Msg.SessionExpired"],
                null,
                statusCode),
            (int)System.Net.HttpStatusCode.Forbidden => DemoResult<T>.Failure(
                loc["Demo.Msg.Forbidden"],
                null,
                statusCode),
            (int)System.Net.HttpStatusCode.NotFound => DemoResult<T>.Failure(
                First(message, loc["Demo.Msg.NotFound"]),
                errorList,
                statusCode),
            (int)System.Net.HttpStatusCode.Conflict => DemoResult<T>.Failure(
                First(message, loc["Demo.Msg.Conflict"]),
                errorList,
                statusCode),
            (int)System.Net.HttpStatusCode.TooManyRequests => DemoResult<T>.Failure(
                First(message, loc["Demo.Msg.TooManyRequests"]),
                errorList,
                statusCode),
            >= 500 => DemoResult<T>.Failure(
                loc["Demo.Msg.ServerError"],
                null,
                statusCode),
            _ => DemoResult<T>.Failure(
                First(message, fallbackMessage),
                errorList,
                statusCode),
        };
    }

    public static (string? Message, IReadOnlyList<string> Errors) Extract(Exception exception)
    {
        var typed = TryExtractTyped(exception);

        if (typed is { } typedResult
            && (!string.IsNullOrWhiteSpace(typedResult.Message) || typedResult.Errors.Count > 0))
        {
            return typedResult;
        }

        if (exception is not ApiException apiException
            || string.IsNullOrWhiteSpace(apiException.Response))
        {
            return (null, []);
        }

        try
        {
            using var document = JsonDocument.Parse(apiException.Response);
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

    private static (string? Message, IReadOnlyList<string> Errors)? TryExtractTyped(Exception exception)
        => exception switch
        {
            ApiException<DemoAvailabilityModelApiResponse> typed
                => (typed.Result?.Message, ToErrors(typed.Result?.Errors)),
            ApiException<DemoSessionIssuedModelApiResponse> typed
                => (typed.Result?.Message, ToErrors(typed.Result?.Errors)),
            ApiException<DemoSessionStatusModelApiResponse> typed
                => (typed.Result?.Message, ToErrors(typed.Result?.Errors)),
            ApiException<ObjectApiResponse> typed
                => (typed.Result?.Message, ToErrors(typed.Result?.Errors)),
            _ => null,
        };

    private static IReadOnlyList<string> ToErrors(ICollection<string>? errors)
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

    private static string First(string? message, string fallback)
        => string.IsNullOrWhiteSpace(message) ? fallback : message.Trim();
}
