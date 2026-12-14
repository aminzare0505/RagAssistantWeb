using RagAssistant.Client.Generated;
using RagAssistant.Web.Chat;

namespace RagAssistant.Web.Tests;

/// <summary>
/// The composer's operation choice must map one to one onto the generated <see cref="ChatOperation"/>
/// contract, and Auto must mean "send no operation" so the backend detects the intent.
/// </summary>
public sealed class ChatOperationsTests
{
    [Fact]
    public void Auto_omits_the_operation_so_the_backend_detects_the_intent()
    {
        Assert.Null(ChatOperations.ToApiOperation(ChatOperationChoice.Auto));
        Assert.Null(ChatOperations.ToApiValue(ChatOperationChoice.Auto));
    }

    [Theory]
    [InlineData(ChatOperationChoice.QuestionAnswering, 1)]
    [InlineData(ChatOperationChoice.Summarization, 2)]
    [InlineData(ChatOperationChoice.DocumentAnalysis, 3)]
    [InlineData(ChatOperationChoice.KeyPointsExtraction, 4)]
    public void Explicit_choices_use_the_exact_contract_values(
        ChatOperationChoice choice,
        int expectedValue)
    {
        var operation = ChatOperations.ToApiOperation(choice);

        Assert.NotNull(operation);
        Assert.Equal(expectedValue, (int)operation!.Value);
        Assert.Equal(expectedValue, ChatOperations.ToApiValue(choice));
    }

    [Fact]
    public void The_selector_offers_auto_first_and_every_supported_operation()
    {
        Assert.Equal(
            [
                ChatOperationChoice.Auto,
                ChatOperationChoice.QuestionAnswering,
                ChatOperationChoice.Summarization,
                ChatOperationChoice.DocumentAnalysis,
                ChatOperationChoice.KeyPointsExtraction,
            ],
            ChatOperations.All);

        Assert.Equal(ChatOperationChoice.Auto, default);
    }

    [Theory]
    [InlineData(1, ChatOperationChoice.QuestionAnswering)]
    [InlineData(2, ChatOperationChoice.Summarization)]
    [InlineData(3, ChatOperationChoice.DocumentAnalysis)]
    [InlineData(4, ChatOperationChoice.KeyPointsExtraction)]
    [InlineData(null, ChatOperationChoice.Auto)]
    [InlineData(99, ChatOperationChoice.Auto)]
    public void A_contract_value_round_trips_to_the_same_choice(
        int? value,
        ChatOperationChoice expected)
    {
        Assert.Equal(expected, ChatOperations.FromApiValue(value));
    }

    [Fact]
    public void Labels_and_descriptions_exist_in_persian_and_english()
    {
        foreach (var choice in ChatOperations.All)
        {
            var persian = ChatOperationText.Label(choice, ChatOperationText.Persian);
            var english = ChatOperationText.Label(choice, ChatOperationText.English);

            Assert.False(string.IsNullOrWhiteSpace(persian));
            Assert.False(string.IsNullOrWhiteSpace(english));
            Assert.NotEqual(persian, english);

            Assert.False(string.IsNullOrWhiteSpace(
                ChatOperationText.Description(choice, ChatOperationText.Persian)));
            Assert.False(string.IsNullOrWhiteSpace(
                ChatOperationText.Description(choice, ChatOperationText.English)));
        }

        Assert.Equal("خودکار", ChatOperationText.Label(ChatOperationChoice.Auto, "fa-IR"));
        Assert.Equal("Auto", ChatOperationText.Label(ChatOperationChoice.Auto, "en-US"));
        Assert.Equal("عملیات", ChatOperationText.SectionLabel("fa"));
        Assert.Equal("Operation", ChatOperationText.SectionLabel("en"));
    }

    [Theory]
    [InlineData("fa", "rtl")]
    [InlineData("fa-IR", "rtl")]
    [InlineData(null, "rtl")]
    [InlineData("en", "ltr")]
    [InlineData("en-US", "ltr")]
    public void The_direction_follows_the_page_language(string? language, string expected)
    {
        Assert.Equal(expected, ChatOperationText.Direction(language));
    }
}
