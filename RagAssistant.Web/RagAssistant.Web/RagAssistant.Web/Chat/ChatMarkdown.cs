using System.Text;
using System.Text.RegularExpressions;

namespace RagAssistant.Web.Chat;

/// <summary>
/// Small, safe Markdown renderer for chat messages.
/// </summary>
/// <remarks>
/// No Markdown library is part of the approved stack, so this renderer covers the common subset the
/// assistant produces: headings, paragraphs, emphasis, inline code, fenced code, lists,
/// blockquotes, horizontal rules, links and simple tables. Every text run is HTML-encoded; raw HTML
/// is never passed through, and only http/https/mailto links are emitted. Incomplete Markdown during
/// streaming degrades to literal text instead of throwing.
/// </remarks>
public static partial class ChatMarkdown
{
    public static IReadOnlyList<ChatMarkdownBlock> Parse(string? markdown)
    {
        var blocks = new List<ChatMarkdownBlock>();

        if (string.IsNullOrWhiteSpace(markdown))
        {
            return blocks;
        }

        var lines = markdown
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Split('\n');

        var index = 0;

        while (index < lines.Length)
        {
            var line = lines[index];

            if (string.IsNullOrWhiteSpace(line))
            {
                index++;
                continue;
            }

            if (TryGetFenceLanguage(line, out var language))
            {
                index++;
                var code = new List<string>();

                while (index < lines.Length && !IsFence(lines[index]))
                {
                    code.Add(lines[index]);
                    index++;
                }

                if (index < lines.Length)
                {
                    index++;
                }

                blocks.Add(new ChatMarkdownBlock(
                    ChatMarkdownBlockKind.Code,
                    string.Empty,
                    string.Join('\n', code),
                    language));
                continue;
            }

            if (TryGetHeading(line, out var level, out var heading))
            {
                blocks.Add(Html($"<h{level}>{Inline(heading)}</h{level}>"));
                index++;
                continue;
            }

            if (IsHorizontalRule(line))
            {
                blocks.Add(Html("<hr />"));
                index++;
                continue;
            }

            if (IsTableStart(lines, index))
            {
                index = ParseTable(lines, index, blocks);
                continue;
            }

            if (IsQuote(line))
            {
                index = ParseQuote(lines, index, blocks);
                continue;
            }

            if (TryGetListItem(line, ordered: false, out _))
            {
                index = ParseList(lines, index, ordered: false, blocks);
                continue;
            }

            if (TryGetListItem(line, ordered: true, out _))
            {
                index = ParseList(lines, index, ordered: true, blocks);
                continue;
            }

            index = ParseParagraph(lines, index, blocks);
        }

        return blocks;
    }

    /// <summary>Renders inline Markdown (emphasis, code spans, links) into safe HTML.</summary>
    public static string Inline(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(text.Length + 16);
        var parts = text.Split('`');

        for (var index = 0; index < parts.Length; index++)
        {
            if (index % 2 == 1)
            {
                builder.Append("<code>").Append(Escape(parts[index])).Append("</code>");
            }
            else
            {
                builder.Append(FormatText(parts[index]));
            }
        }

        return builder.ToString();
    }

    private static string FormatText(string text)
    {
        var escaped = Escape(text);

        escaped = BoldRegex().Replace(escaped, "<strong>$1</strong>");
        escaped = ItalicStarRegex().Replace(escaped, "<em>$1</em>");
        escaped = ItalicUnderscoreRegex().Replace(escaped, "<em>$1</em>");
        escaped = LinkRegex().Replace(escaped, match =>
        {
            var label = match.Groups[1].Value;
            var url = match.Groups[2].Value;

            return IsSafeUrl(url)
                ? $"<a href=\"{url}\" target=\"_blank\" rel=\"noopener noreferrer\">{label}</a>"
                : label;
        });

        return escaped;
    }

    private static int ParseParagraph(string[] lines, int index, List<ChatMarkdownBlock> blocks)
    {
        var paragraph = new List<string>();

        while (index < lines.Length
               && !string.IsNullOrWhiteSpace(lines[index])
               && !IsBlockStart(lines, index))
        {
            paragraph.Add(lines[index].Trim());
            index++;
        }

        if (paragraph.Count == 0)
        {
            // Defensive: never loop forever on an unexpected line.
            index++;
            return index;
        }

        blocks.Add(Html($"<p>{Inline(string.Join(' ', paragraph))}</p>"));
        return index;
    }

    private static int ParseQuote(string[] lines, int index, List<ChatMarkdownBlock> blocks)
    {
        var parts = new List<string>();

        while (index < lines.Length && IsQuote(lines[index]))
        {
            var text = lines[index].TrimStart();
            text = text.Length > 1 ? text[1..].TrimStart() : string.Empty;
            parts.Add(Inline(text));
            index++;
        }

        blocks.Add(Html($"<blockquote>{string.Join("<br />", parts)}</blockquote>"));
        return index;
    }

    private static int ParseList(string[] lines, int index, bool ordered, List<ChatMarkdownBlock> blocks)
    {
        var items = new List<string>();

        while (index < lines.Length
               && TryGetListItem(lines[index], ordered, out var item))
        {
            items.Add(Inline(item));
            index++;
        }

        var tag = ordered ? "ol" : "ul";
        var html = new StringBuilder();
        html.Append('<').Append(tag).Append('>');

        foreach (var item in items)
        {
            html.Append("<li>").Append(item).Append("</li>");
        }

        html.Append("</").Append(tag).Append('>');
        blocks.Add(Html(html.ToString()));

        return index;
    }

    private static int ParseTable(string[] lines, int index, List<ChatMarkdownBlock> blocks)
    {
        var headers = SplitTableRow(lines[index]);
        index += 2; // header + separator

        var html = new StringBuilder();
        html.Append("<div class=\"chat-table-wrap\"><table class=\"table table-sm align-middle mb-0\"><thead><tr>");

        foreach (var header in headers)
        {
            html.Append("<th>").Append(Inline(header)).Append("</th>");
        }

        html.Append("</tr></thead><tbody>");

        while (index < lines.Length
               && !string.IsNullOrWhiteSpace(lines[index])
               && lines[index].Contains('|', StringComparison.Ordinal)
               && !IsTableSeparator(lines[index]))
        {
            html.Append("<tr>");

            foreach (var cell in SplitTableRow(lines[index]))
            {
                html.Append("<td>").Append(Inline(cell)).Append("</td>");
            }

            html.Append("</tr>");
            index++;
        }

        html.Append("</tbody></table></div>");
        blocks.Add(Html(html.ToString()));

        return index;
    }

    private static bool IsBlockStart(string[] lines, int index)
        => TryGetFenceLanguage(lines[index], out _)
           || TryGetHeading(lines[index], out _, out _)
           || IsHorizontalRule(lines[index])
           || IsTableStart(lines, index)
           || IsQuote(lines[index])
           || TryGetListItem(lines[index], ordered: false, out _)
           || TryGetListItem(lines[index], ordered: true, out _);

    private static bool TryGetFenceLanguage(string line, out string? language)
    {
        var trimmed = line.TrimStart();

        if (!trimmed.StartsWith("```", StringComparison.Ordinal))
        {
            language = null;
            return false;
        }

        var value = trimmed[3..].Trim();
        language = value.Length == 0
            ? null
            : new string(value.Where(char.IsLetterOrDigit).Take(20).ToArray()).ToLowerInvariant();

        return true;
    }

    private static bool IsFence(string line)
        => line.TrimStart().StartsWith("```", StringComparison.Ordinal);

    private static bool TryGetHeading(string line, out int level, out string text)
    {
        level = 0;
        text = string.Empty;

        var trimmed = line.TrimStart();
        var hashes = 0;

        while (hashes < trimmed.Length && trimmed[hashes] == '#')
        {
            hashes++;
        }

        if (hashes is < 1 or > 6
            || hashes >= trimmed.Length
            || trimmed[hashes] != ' ')
        {
            return false;
        }

        level = hashes;
        text = trimmed[(hashes + 1)..].Trim();
        return true;
    }

    private static bool IsHorizontalRule(string line)
    {
        var trimmed = line.Trim();

        if (trimmed.Length < 3)
        {
            return false;
        }

        var marker = trimmed[0];

        return marker is '-' or '*' or '_'
               && trimmed.All(character => character == marker);
    }

    private static bool IsQuote(string line) => line.TrimStart().StartsWith('>');

    private static bool TryGetListItem(string line, bool ordered, out string item)
    {
        var match = ordered ? OrderedItemRegex().Match(line) : UnorderedItemRegex().Match(line);

        if (!match.Success)
        {
            item = string.Empty;
            return false;
        }

        item = match.Groups[1].Value.Trim();
        return true;
    }

    private static bool IsTableStart(string[] lines, int index)
    {
        if (index + 1 >= lines.Length
            || !lines[index].Contains('|', StringComparison.Ordinal)
            || !IsTableSeparator(lines[index + 1]))
        {
            return false;
        }

        var headerCells = SplitTableRow(lines[index]);
        var separatorCells = SplitTableRow(lines[index + 1]);

        return headerCells.Count > 0 && headerCells.Count == separatorCells.Count;
    }

    private static bool IsTableSeparator(string line)
    {
        var cells = SplitTableRow(line);

        return cells.Count > 0 && cells.All(cell => SeparatorCellRegex().IsMatch(cell));
    }

    private static List<string> SplitTableRow(string line)
    {
        var trimmed = line.Trim();

        if (trimmed.StartsWith('|'))
        {
            trimmed = trimmed[1..];
        }

        if (trimmed.EndsWith('|'))
        {
            trimmed = trimmed[..^1];
        }

        return trimmed
            .Split('|')
            .Select(cell => cell.Trim())
            .ToList();
    }

    private static bool IsSafeUrl(string url)
        => url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
           || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
           || url.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase);

    private static ChatMarkdownBlock Html(string html)
        => new(ChatMarkdownBlockKind.Html, html);

    private static string Escape(string value)
        => value
            .Replace("&", "&amp;", StringComparison.Ordinal)
            .Replace("<", "&lt;", StringComparison.Ordinal)
            .Replace(">", "&gt;", StringComparison.Ordinal)
            .Replace("\"", "&quot;", StringComparison.Ordinal)
            .Replace("'", "&#39;", StringComparison.Ordinal);

    [GeneratedRegex(@"\*\*(.+?)\*\*", RegexOptions.Singleline)]
    private static partial Regex BoldRegex();

    [GeneratedRegex(@"(?<!\*)\*(?!\*)(.+?)(?<!\*)\*(?!\*)", RegexOptions.Singleline)]
    private static partial Regex ItalicStarRegex();

    [GeneratedRegex(@"(?<!\w)_([^_]+)_(?!\w)", RegexOptions.Singleline)]
    private static partial Regex ItalicUnderscoreRegex();

    [GeneratedRegex(@"\[([^\]]+)\]\(([^)\s]+)\)", RegexOptions.Singleline)]
    private static partial Regex LinkRegex();

    [GeneratedRegex(@"^\s*[-*+]\s+(.*)$")]
    private static partial Regex UnorderedItemRegex();

    [GeneratedRegex(@"^\s*\d+[.)]\s+(.*)$")]
    private static partial Regex OrderedItemRegex();

    [GeneratedRegex(@"^:?-{3,}:?$")]
    private static partial Regex SeparatorCellRegex();
}
