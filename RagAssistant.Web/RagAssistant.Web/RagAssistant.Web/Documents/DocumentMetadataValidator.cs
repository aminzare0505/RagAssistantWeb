using System.Text.RegularExpressions;
using RagAssistant.Client.Generated;

namespace RagAssistant.Web.Documents;

/// <summary>
/// Client-side mirror of the backend metadata rules in <c>DocumentValidator</c>. It exists to give
/// immediate feedback; the API validates again and remains authoritative.
/// </summary>
public static class DocumentMetadataValidator
{
    public const int MaxFileNameLength = 256;
    public const int MaxCollectionNameLength = 256;

    private static readonly char[] InvalidFileNameCharacters = ['\\', '/', ':', '*', '?', '"', '<', '>', '|', '\0'];

    private static readonly Regex CollectionNamePattern =
        new("^[A-Za-z0-9_-]+$", RegexOptions.CultureInvariant);

    private static readonly HashSet<string> ReservedDeviceNames =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "CON", "PRN", "AUX", "NUL",
            "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
            "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
        };

    public static IReadOnlyList<string> ValidateFileName(string? fileName, FileType type)
    {
        var errors = new List<string>();
        var trimmed = fileName?.Trim();

        if (string.IsNullOrEmpty(trimmed))
        {
            errors.Add("نام فایل الزامی است.");
            return errors;
        }

        if (trimmed.Length > MaxFileNameLength)
        {
            errors.Add($"نام فایل نباید بیشتر از {MaxFileNameLength} نویسه باشد.");
            return errors;
        }

        if (trimmed.IndexOfAny(InvalidFileNameCharacters) >= 0
            || !string.Equals(trimmed, Path.GetFileName(trimmed), StringComparison.Ordinal))
        {
            errors.Add("نام فایل نباید شامل مسیر یا نویسه‌های غیرمجاز باشد.");
        }

        var deviceNameCandidate = trimmed.Split('.', StringSplitOptions.None)[0].TrimEnd(' ');

        if (ReservedDeviceNames.Contains(deviceNameCandidate))
        {
            errors.Add("نام فایل نباید نام دستگاه رزروشده باشد.");
        }

        var extension = Path.GetExtension(trimmed);

        if (string.IsNullOrEmpty(extension))
        {
            errors.Add("نام فایل باید پسوند پشتیبانی‌شده داشته باشد.");
        }
        else if (DocumentTypeInfo.TypeFromFileName(trimmed) != type)
        {
            errors.Add("پسوند فایل باید با نوع سند مطابقت داشته باشد.");
        }

        return errors;
    }

    public static IReadOnlyList<string> ValidateCollectionName(string? collectionName)
    {
        if (string.IsNullOrWhiteSpace(collectionName))
        {
            return [];
        }

        var trimmed = collectionName.Trim();

        if (trimmed.Length > MaxCollectionNameLength)
        {
            return [$"نام مجموعه نباید بیشتر از {MaxCollectionNameLength} نویسه باشد."];
        }

        return CollectionNamePattern.IsMatch(trimmed)
            ? []
            : ["نام مجموعه فقط می‌تواند شامل حروف، ارقام، زیرخط و خط تیره باشد."];
    }
}
