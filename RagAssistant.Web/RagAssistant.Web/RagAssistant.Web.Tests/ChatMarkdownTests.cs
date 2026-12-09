using RagAssistant.Web.Chat;

namespace RagAssistant.Web.Tests;

public sealed class ChatMarkdownTests
{
    [Fact]
    public void Empty_input_produces_no_blocks()
    {
        Assert.Empty(ChatMarkdown.Parse(null));
        Assert.Empty(ChatMarkdown.Parse("   "));
    }

    [Fact]
    public void A_paragraph_is_wrapped_and_emphasis_is_rendered()
    {
        var html = Flatten(ChatMarkdown.Parse("Hello **bold** and *italic* and _also_."));

        Assert.Contains("<p>", html, StringComparison.Ordinal);
        Assert.Contains("<strong>bold</strong>", html, StringComparison.Ordinal);
        Assert.Contains("<em>italic</em>", html, StringComparison.Ordinal);
        Assert.Contains("<em>also</em>", html, StringComparison.Ordinal);
    }

    [Fact]
    public void Inline_code_is_escaped_and_wrapped()
    {
        var html = Flatten(ChatMarkdown.Parse("Use `a < b && c` here."));

        Assert.Contains("<code>a &lt; b &amp;&amp; c</code>", html, StringComparison.Ordinal);
    }

    [Fact]
    public void Raw_html_is_escaped_and_never_passed_through()
    {
        var html = Flatten(ChatMarkdown.Parse("<script>alert('x')</script>"));

        Assert.DoesNotContain("<script>", html, StringComparison.Ordinal);
        Assert.Contains("&lt;script&gt;", html, StringComparison.Ordinal);
    }

    [Fact]
    public void A_fenced_code_block_becomes_a_code_block_with_its_language()
    {
        var blocks = ChatMarkdown.Parse("```csharp\nvar x = 1;\n```");

        var code = Assert.Single(blocks);
        Assert.Equal(ChatMarkdownBlockKind.Code, code.Kind);
        Assert.Equal("csharp", code.Language);
        Assert.Equal("var x = 1;", code.Code);
    }

    [Fact]
    public void An_unterminated_fence_is_still_rendered_as_code()
    {
        var blocks = ChatMarkdown.Parse("```\npartial line");

        var code = Assert.Single(blocks);
        Assert.Equal(ChatMarkdownBlockKind.Code, code.Kind);
        Assert.Equal("partial line", code.Code);
    }

    [Fact]
    public void A_safe_link_is_rendered_as_an_anchor()
    {
        var html = Flatten(ChatMarkdown.Parse("See [docs](https://example.com/page)."));

        Assert.Contains(
            "<a href=\"https://example.com/page\" target=\"_blank\" rel=\"noopener noreferrer\">docs</a>",
            html,
            StringComparison.Ordinal);
    }

    [Fact]
    public void An_unsafe_link_scheme_is_reduced_to_its_label()
    {
        var html = Flatten(ChatMarkdown.Parse("[click](javascript:alert(1))"));

        Assert.DoesNotContain("javascript:", html, StringComparison.Ordinal);
        Assert.Contains("click", html, StringComparison.Ordinal);
    }

    [Fact]
    public void A_table_becomes_an_html_table()
    {
        var html = Flatten(ChatMarkdown.Parse("| a | b |\n| --- | --- |\n| 1 | 2 |"));

        Assert.Contains("<table", html, StringComparison.Ordinal);
        Assert.Contains("<th>a</th>", html, StringComparison.Ordinal);
        Assert.Contains("<td>1</td>", html, StringComparison.Ordinal);
    }

    [Fact]
    public void Unordered_and_ordered_lists_are_rendered()
    {
        var unordered = Flatten(ChatMarkdown.Parse("- one\n- two"));
        Assert.Contains("<ul><li>one</li><li>two</li></ul>", unordered, StringComparison.Ordinal);

        var ordered = Flatten(ChatMarkdown.Parse("1. first\n2. second"));
        Assert.Contains("<ol><li>first</li><li>second</li></ol>", ordered, StringComparison.Ordinal);
    }

    [Fact]
    public void A_heading_becomes_a_heading_element()
    {
        var html = Flatten(ChatMarkdown.Parse("## Title"));

        Assert.Contains("<h2>Title</h2>", html, StringComparison.Ordinal);
    }

    private static string Flatten(IReadOnlyList<ChatMarkdownBlock> blocks)
        => string.Concat(blocks.Select(block => block.Html));
}
