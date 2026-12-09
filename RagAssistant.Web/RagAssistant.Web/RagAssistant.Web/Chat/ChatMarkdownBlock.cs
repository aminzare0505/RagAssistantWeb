namespace RagAssistant.Web.Chat;

public enum ChatMarkdownBlockKind
{
    Html,
    Code,
}

/// <summary>
/// One rendered Markdown block. <see cref="Html"/> is already HTML-encoded and contains only the
/// tags produced by <see cref="ChatMarkdown"/>; <see cref="Code"/> is raw text rendered by Razor.
/// </summary>
public sealed record ChatMarkdownBlock(
    ChatMarkdownBlockKind Kind,
    string Html,
    string? Code = null,
    string? Language = null);
