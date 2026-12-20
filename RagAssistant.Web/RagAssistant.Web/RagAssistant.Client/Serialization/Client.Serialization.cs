using System.Text.Json;
using System.Text.Json.Serialization;
using RagAssistant.Client.Generated;

namespace RagAssistant.Client.Generated;

/// <summary>
/// Non-generated serializer compatibility settings for the generated API client.
/// </summary>
/// <remarks>
/// The live backend returns <c>latestPurchaseStatus: null</c> from the current-subscription
/// endpoint when the workspace has no latest purchase, while the generated contract declares
/// <see cref="PurchaseStatus"/> as a non-nullable enum. This converter keeps the generated client
/// usable without editing generated files or inventing a purchase status: null maps to the
/// default enum value and consumers already guard display using <c>latestPurchasePublicId</c>.
/// </remarks>
public partial class Client
{
    static partial void UpdateJsonSerializerSettings(JsonSerializerOptions settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        settings.Converters.Add(new NullablePurchaseStatusConverter());
    }

    private sealed class NullablePurchaseStatusConverter : JsonConverter<PurchaseStatus>
    {
        public override PurchaseStatus Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                return default;
            }

            if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out var numeric))
            {
                return (PurchaseStatus)numeric;
            }

            if (reader.TokenType == JsonTokenType.String)
            {
                var text = reader.GetString();

                if (int.TryParse(text, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var parsed))
                {
                    return (PurchaseStatus)parsed;
                }

                if (Enum.TryParse<PurchaseStatus>(text, ignoreCase: true, out var named))
                {
                    return named;
                }
            }

            return default;
        }

        public override void Write(Utf8JsonWriter writer, PurchaseStatus value, JsonSerializerOptions options)
        {
            if ((int)value == 0)
            {
                writer.WriteNullValue();
                return;
            }

            writer.WriteNumberValue((int)value);
        }
    }
}
