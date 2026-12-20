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

    public static string PlanTypeLabel(PlanType type, LocalizationService loc)
        => (int)type switch
        {
            1 => loc["Plans.Type.Free"],
            2 => loc["Plans.Type.Paid"],
            3 => loc["Plans.Type.Demo"],
            _ => loc["Plans.Type.Unknown"],
        };

    public static string BillingPeriodLabel(PlanBillingPeriod period, int? months, LocalizationService loc)
        => (int)period switch
        {
            0 => loc["Plans.Billing.None"],
            1 => loc["Plans.Billing.Monthly"],
            2 => loc["Plans.Billing.Quarterly"],
            3 => loc["Plans.Billing.Yearly"],
            4 when months is > 0 => loc["Plans.Billing.CustomMonths", months.Value],
            4 => loc["Plans.Billing.Custom"],
            _ => loc["Plans.Billing.Unknown"],
        };

    public static string PurchaseStatusLabel(PurchaseStatus status, LocalizationService loc)
        => (int)status switch
        {
            1 => loc["Plans.PurchaseStatus.Pending"],
            2 => loc["Plans.PurchaseStatus.Succeeded"],
            3 => loc["Plans.PurchaseStatus.Failed"],
            4 => loc["Plans.PurchaseStatus.Cancelled"],
            5 => loc["Plans.PurchaseStatus.Expired"],
            _ => loc["Plans.PurchaseStatus.Unknown"],
        };

    public static string SubscriptionStateLabel(SubscriptionState state, LocalizationService loc)
        => (int)state switch
        {
            0 => loc["Usage.State.Unavailable"],
            1 => loc["Usage.State.Free"],
            2 => loc["Usage.State.Active"],
            3 => loc["Usage.State.Pending"],
            4 => loc["Usage.State.Suspended"],
            5 => loc["Usage.State.Cancelled"],
            6 => loc["Usage.State.Expired"],
            7 => loc["Usage.State.Demo"],
            _ => loc["Usage.State.Unavailable"],
        };

    public static string SubscriptionSourceLabel(SubscriptionSource source, LocalizationService loc)
        => (int)source switch
        {
            0 => loc["Usage.SubSource.None"],
            1 => loc["Usage.SubSource.FreePlan"],
            2 => loc["Usage.SubSource.DemoPlan"],
            3 => loc["Usage.SubSource.ManualAdminTest"],
            4 => loc["Usage.SubSource.Payment"],
            _ => loc["Usage.SubSource.None"],
        };

    public static bool TryParseQuotaDimension(string? value, out PlanLimitDimension dimension)
    {
        var text = value?.Trim();

        if (string.IsNullOrEmpty(text))
        {
            dimension = default;
            return false;
        }

        if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var numeric)
            && numeric is >= 1 and <= 6)
        {
            dimension = (PlanLimitDimension)numeric;
            return true;
        }

        switch (text.ToLowerInvariant())
        {
            case "maxdocuments":
                dimension = PlanLimitDimension._1;
                return true;
            case "maxfilesizebytes":
                dimension = PlanLimitDimension._2;
                return true;
            case "maxtotalstoragebytes":
                dimension = PlanLimitDimension._3;
                return true;
            case "maxmembers":
                dimension = PlanLimitDimension._4;
                return true;
            case "maxchatmessages":
                dimension = PlanLimitDimension._5;
                return true;
            case "maxdocumentuploads":
                dimension = PlanLimitDimension._6;
                return true;
            default:
                dimension = default;
                return false;
        }
    }

    public static string QuotaDimensionLabel(string? value, LocalizationService loc)
    {
        if (TryParseQuotaDimension(value, out var dimension))
        {
            return DimensionLabel(dimension, loc);
        }

        return string.IsNullOrWhiteSpace(value) ? loc["Usage.Dimension.Unknown"] : value.Trim();
    }

    public static bool TryParseQuotaPeriod(string? value, out PlanLimitPeriodType period)
    {
        var text = value?.Trim();

        if (string.IsNullOrEmpty(text))
        {
            period = default;
            return false;
        }

        if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var numeric)
            && numeric is >= 1 and <= 6)
        {
            period = (PlanLimitPeriodType)numeric;
            return true;
        }

        switch (text.ToLowerInvariant())
        {
            case "daily":
                period = PlanLimitPeriodType._1;
                return true;
            case "calendarmonth":
                period = PlanLimitPeriodType._2;
                return true;
            case "subscriptioncycle":
                period = PlanLimitPeriodType._3;
                return true;
            case "demosession":
                period = PlanLimitPeriodType._4;
                return true;
            case "current":
                period = PlanLimitPeriodType._5;
                return true;
            case "custominterval":
                period = PlanLimitPeriodType._6;
                return true;
            default:
                period = default;
                return false;
        }
    }

    public static string QuotaPeriodLabel(string? value, LocalizationService loc)
    {
        if (TryParseQuotaPeriod(value, out var period))
        {
            return PeriodLabel(period, loc);
        }

        return string.IsNullOrWhiteSpace(value) ? loc["Common.Unavailable"] : value.Trim();
    }

    public static string QuotaRecommendedAction(string? value, LocalizationService loc)
        => value?.Trim().ToLowerInvariant() switch
        {
            "waitforreset" => loc["Quota.Action.WaitForReset"],
            "renewplan" => loc["Quota.Action.RenewPlan"],
            "retry" => loc["Quota.Action.Retry"],
            "activateplan" => loc["Quota.Action.ActivatePlan"],
            _ => loc["Quota.Action.ViewPlans"],
        };

    public static string PlanPriceText(double priceAmount, string? currency, LocalizationService loc)
    {
        var amount = priceAmount.ToString("#,##0.##", CultureInfo.InvariantCulture);
        var code = string.IsNullOrWhiteSpace(currency) ? null : currency.Trim();

        return code is null
            ? loc["Plans.Price.Unknown"]
            : $"{amount} {code}";
    }

    public static string PlanRuleValue(PlanLimitDimension dimension, long value, LocalizationService loc)
        => value <= 0 ? loc["Common.Unavailable"] : LimitValue(dimension, value, loc);

    public static string PlanRulePeriod(PlanLimitRuleModel rule, LocalizationService loc)
    {
        var label = PeriodLabel(rule.PeriodType, loc);

        if ((int)rule.PeriodType == 6
            && (rule.IntervalMonths is > 0 || rule.IntervalDays is > 0))
        {
            var parts = new List<string>();

            if (rule.IntervalMonths is > 0)
            {
                parts.Add(loc["Plans.Rule.IntervalMonths", rule.IntervalMonths.Value]);
            }

            if (rule.IntervalDays is > 0)
            {
                parts.Add(loc["Plans.Rule.IntervalDays", rule.IntervalDays.Value]);
            }

            if (parts.Count > 0)
            {
                return $"{label} ({string.Join(", ", parts)})";
            }
        }

        return label;
    }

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
