using System.Globalization;
using RagAssistant.Client.Generated;
using RagAssistant.Web.Localization;

namespace RagAssistant.Web.Account;

public static class AccountFormat
{
    private static readonly TimeZoneInfo TehranTimeZone = ResolveTehranTimeZone();

    public static string Date(DateTimeOffset? value, LocalizationService loc)
    {
        if (value is null)
        {
            return loc["Common.Unavailable"];
        }

        var local = TimeZoneInfo.ConvertTime(value.Value, TehranTimeZone);

        if (loc.Language == LocalizationService.Persian)
        {
            var calendar = new PersianCalendar();
            var dateTime = local.DateTime;

            return string.Create(
                CultureInfo.InvariantCulture,
                $"{calendar.GetYear(dateTime):0000}/{calendar.GetMonth(dateTime):00}/{calendar.GetDayOfMonth(dateTime):00} {dateTime:HH:mm}");
        }

        return local.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
    }

    public static string DimensionLabel(PlanLimitDimension dimension, LocalizationService loc)
        => (int)dimension switch
        {
            1 => loc["Usage.Dimension.MaxDocuments"],
            2 => loc["Usage.Dimension.MaxFileSizeBytes"],
            3 => loc["Usage.Dimension.MaxTotalStorageBytes"],
            4 => loc["Usage.Dimension.MaxMembers"],
            5 => loc["Usage.Dimension.MaxChatMessages"],
            6 => loc["Usage.Dimension.MaxDocumentUploads"],
            _ => loc["Usage.Dimension.Unknown"],
        };

    public static string LimitValue(PlanLimitDimension dimension, long? value, LocalizationService loc)
    {
        if (value is null || value.Value <= 0)
        {
            return loc["Common.Unavailable"];
        }

        return IsByteDimension(dimension)
            ? FormatBytes(value.Value)
            : FormatNumber(value.Value);
    }

    public static string UsedValue(PlanLimitDimension dimension, long? value, LocalizationService loc)
    {
        if (value is null)
        {
            return loc["Common.Unavailable"];
        }

        return IsByteDimension(dimension)
            ? FormatBytes(value.Value)
            : FormatNumber(value.Value);
    }

    public static string PeriodLabel(PlanLimitPeriodType period, LocalizationService loc)
        => (int)period switch
        {
            1 => loc["Usage.Period.Daily"],
            2 => loc["Usage.Period.CalendarMonth"],
            3 => loc["Usage.Period.SubscriptionCycle"],
            4 => loc["Usage.Period.DemoSession"],
            5 => loc["Usage.Period.Current"],
            6 => loc["Usage.Period.CustomInterval"],
            _ => loc["Usage.Period.Unknown"],
        };

    public static string SourceLabel(PlanLimitSource source, LocalizationService loc)
        => (int)source switch
        {
            0 => loc["Usage.Source.Unavailable"],
            1 => loc["Usage.Source.Default"],
            2 => loc["Usage.Source.Plan"],
            3 => loc["Usage.Source.DemoPlan"],
            4 => loc["Usage.Source.TenantOverride"],
            _ => loc["Usage.Source.Unavailable"],
        };

    public static string MemberStatus(TenantMembershipStatus status, LocalizationService loc)
        => (int)status switch
        {
            1 => loc["Org.MemberStatus.Active"],
            2 => loc["Org.MemberStatus.Suspended"],
            3 => loc["Org.MemberStatus.Removed"],
            _ => loc["Org.MemberStatus.Unknown"],
        };

    public static string Roles(IEnumerable<string>? roles, LocalizationService loc)
    {
        var values = roles?
            .Where(role => !string.IsNullOrWhiteSpace(role))
            .Select(role => role.Trim())
            .ToArray();

        return values is { Length: > 0 } ? string.Join(", ", values) : loc["Common.Unavailable"];
    }

    public static string FormatNumber(long value)
        => value.ToString("N0", CultureInfo.InvariantCulture);

    public static string FormatBytes(long bytes)
    {
        if (bytes < 1024)
        {
            return $"{bytes} B";
        }

        if (bytes < 1024L * 1024)
        {
            return $"{bytes / 1024d:0.#} KB";
        }

        if (bytes < 1024L * 1024 * 1024)
        {
            return $"{bytes / (1024d * 1024):0.##} MB";
        }

        if (bytes < 1024L * 1024 * 1024 * 1024)
        {
            return $"{bytes / (1024d * 1024 * 1024):0.##} GB";
        }

        return $"{bytes / (1024d * 1024 * 1024 * 1024):0.##} TB";
    }

    private static bool IsByteDimension(PlanLimitDimension dimension)
        => (int)dimension is 2 or 3;

    private static TimeZoneInfo ResolveTehranTimeZone()
    {
        foreach (var id in new[] { "Asia/Tehran", "Iran Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        return TimeZoneInfo.Local;
    }
}
