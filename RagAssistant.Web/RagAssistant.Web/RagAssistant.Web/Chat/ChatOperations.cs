using RagAssistant.Client.Generated;

namespace RagAssistant.Web.Chat;

/// <summary>
/// The operation the user can pick in the chat composer.
/// </summary>
/// <remarks>
/// <see cref="Auto"/> is not an API value: it means "send no operation and let the backend detect
/// the intent". The other members mirror the numeric values of the generated
/// <see cref="ChatOperation"/> contract one to one, so no second contract is introduced.
/// </remarks>
public enum ChatOperationChoice
{
    /// <summary>Backend detects the operation from the message (no operation is sent).</summary>
    Auto = 0,

    /// <summary>The existing RAG pipeline answers the question.</summary>
    QuestionAnswering = 1,

    /// <summary>Summarize the selected documents.</summary>
    Summarization = 2,

    /// <summary>Analyse the selected documents.</summary>
    DocumentAnalysis = 3,

    /// <summary>Extract the key points of the selected documents.</summary>
    KeyPointsExtraction = 4,
}

/// <summary>
/// Maps the composer's operation choice onto the generated <see cref="ChatOperation"/> contract.
/// </summary>
/// <remarks>
/// NSwag generated unnamed enum members (<c>_1</c>..<c>_4</c>) because the backend OpenAPI document
/// carries the numeric values only, so the mapping is by those exact values. <see cref="ChatOperationChoice.Auto"/>
/// maps to <c>null</c>: an omitted <c>operation</c> query parameter is what makes the backend detect
/// the intent, which is also how a request sent by an older client is treated.
/// </remarks>
public static class ChatOperations
{
    /// <summary>Every choice offered by the selector, in display order.</summary>
    public static IReadOnlyList<ChatOperationChoice> All { get; } =
    [
        ChatOperationChoice.Auto,
        ChatOperationChoice.QuestionAnswering,
        ChatOperationChoice.Summarization,
        ChatOperationChoice.DocumentAnalysis,
        ChatOperationChoice.KeyPointsExtraction,
    ];

    /// <summary>
    /// The value to send on the existing <c>operation</c> query parameter, or <c>null</c> for
    /// <see cref="ChatOperationChoice.Auto"/> (the parameter is omitted and the backend decides).
    /// </summary>
    public static ChatOperation? ToApiOperation(ChatOperationChoice choice) => choice switch
    {
        ChatOperationChoice.QuestionAnswering => ChatOperation._1,
        ChatOperationChoice.Summarization => ChatOperation._2,
        ChatOperationChoice.DocumentAnalysis => ChatOperation._3,
        ChatOperationChoice.KeyPointsExtraction => ChatOperation._4,
        _ => null,
    };

    /// <summary>The numeric contract value of a choice, or <c>null</c> when the parameter is omitted.</summary>
    public static int? ToApiValue(ChatOperationChoice choice) => (int?)ToApiOperation(choice);

    /// <summary>Reads a choice from the numeric contract value (used when echoing the API back).</summary>
    public static ChatOperationChoice FromApiValue(int? value) => value switch
    {
        1 => ChatOperationChoice.QuestionAnswering,
        2 => ChatOperationChoice.Summarization,
        3 => ChatOperationChoice.DocumentAnalysis,
        4 => ChatOperationChoice.KeyPointsExtraction,
        _ => ChatOperationChoice.Auto,
    };
}
