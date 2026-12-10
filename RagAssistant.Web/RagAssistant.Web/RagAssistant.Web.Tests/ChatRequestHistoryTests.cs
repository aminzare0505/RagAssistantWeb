using RagAssistant.Client.Generated;
using RagAssistant.Web.Chat;

namespace RagAssistant.Web.Tests;

/// <summary>
/// The chat request is still the list of <see cref="Conversation"/> the existing streaming endpoint
/// accepts. These tests pin the two modes: general chat never carries a document id, and a chosen
/// document is attached to the pending user message only.
/// </summary>
public sealed class ChatRequestHistoryTests
{
    [Fact]
    public void General_chat_sends_no_document_id_on_any_entry()
    {
        var messages = new[]
        {
            new ChatMessageView { Role = (MessageEnum)ChatRole.User, Content = "سلام" },
            new ChatMessageView { Role = (MessageEnum)ChatRole.Assistant, Content = "سلام، چطور کمک کنم؟" },
        };

        var history = ChatRequestHistory.Build(messages, "سؤال بعدی");

        Assert.Equal(3, history.Count);
        Assert.All(history, conversation => Assert.Null(conversation.DocumentId));
    }

    [Fact]
    public void The_selected_document_is_attached_to_the_new_user_message_only()
    {
        var messages = new[]
        {
            new ChatMessageView { Role = (MessageEnum)ChatRole.User, Content = "خلاصه بده" },
            new ChatMessageView { Role = (MessageEnum)ChatRole.Assistant, Content = "خلاصه …" },
        };

        var history = ChatRequestHistory.Build(messages, "بیشتر توضیح بده", documentId: 12);

        var last = Assert.Single(history, conversation => (int)conversation.MessageType == ChatRole.User
                                                          && conversation.Text == "بیشتر توضیح بده");

        Assert.Equal(12, last.DocumentId);
        Assert.Equal(3, history.Count);
        Assert.Equal(2, history.Count(conversation => conversation.DocumentId is null));
    }

    [Fact]
    public void A_missing_or_invalid_document_id_is_not_sent()
    {
        var history = ChatRequestHistory.Build([], "سؤال", documentId: 0);

        var only = Assert.Single(history);
        Assert.Null(only.DocumentId);
        Assert.Equal((int)ChatRole.User, (int)only.MessageType);
        Assert.Equal("سؤال", only.Text);
    }

    [Fact]
    public void Streaming_failed_and_empty_messages_are_not_part_of_the_request()
    {
        var messages = new[]
        {
            new ChatMessageView { Role = (MessageEnum)ChatRole.User, Content = "ثبت‌شده" },
            new ChatMessageView { Role = (MessageEnum)ChatRole.Assistant, Content = "در حال پخش", IsStreaming = true },
            new ChatMessageView { Role = (MessageEnum)ChatRole.Assistant, Content = "ذخیره نشد", IsPersisted = false },
            new ChatMessageView { Role = (MessageEnum)ChatRole.Assistant, Content = "   " },
            new ChatMessageView { Role = (MessageEnum)ChatRole.Manager, Content = "نقش پشتیبانی نمی‌شود" },
        };

        var history = ChatRequestHistory.Build(messages, "جدید");

        Assert.Equal(2, history.Count);
        Assert.Equal("ثبت‌شده", history[0].Text);
        Assert.Equal("جدید", history[1].Text);
    }

    [Fact]
    public void The_new_message_is_always_the_last_user_turn()
    {
        var messages = new[]
        {
            new ChatMessageView { Role = (MessageEnum)ChatRole.User, Content = "یک" },
            new ChatMessageView { Role = (MessageEnum)ChatRole.Assistant, Content = "دو" },
        };

        var history = ChatRequestHistory.Build(messages, "سه");

        Assert.Equal([1, 3, 1], history.Select(conversation => (int)conversation.MessageType));
        Assert.Equal("سه", history[^1].Text);
    }
}
