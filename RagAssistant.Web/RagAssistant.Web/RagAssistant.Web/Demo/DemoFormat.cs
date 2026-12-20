using RagAssistant.Web.Localization;

namespace RagAssistant.Web.Demo;

public static class DemoFormat
{
    public static string Remaining(DateTimeOffset? expiresAtUtc, LocalizationService loc)
    {
        if (expiresAtUtc is null)
        {
            return loc["Common.Unavailable"];
        }

        var remaining = expiresAtUtc.Value - DateTimeOffset.UtcNow;

        if (remaining <= TimeSpan.Zero)
        {
            return loc["Demo.Time.Expired"];
        }

        return Duration((long)Math.Ceiling(remaining.TotalSeconds), loc);
    }

    public static string Duration(long seconds, LocalizationService loc)
    {
        if (seconds <= 0)
        {
            return loc["Common.Unavailable"];
        }

        var span = TimeSpan.FromSeconds(seconds);

        if (span.TotalDays >= 1)
        {
            var days = (long)Math.Floor(span.TotalDays);
            var hours = span.Hours;
            return loc["Demo.Time.DaysHours", days, hours];
        }

        if (span.TotalHours >= 1)
        {
            var hours = (long)Math.Floor(span.TotalHours);
            var minutes = span.Minutes;
            return loc["Demo.Time.HoursMinutes", hours, minutes];
        }

        if (span.TotalMinutes >= 1)
        {
            var minutes = (long)Math.Ceiling(span.TotalMinutes);
            return loc["Demo.Time.Minutes", minutes];
        }

        return loc["Demo.Time.Seconds", Math.Max(1, (long)Math.Ceiling(span.TotalSeconds))];
    }

    public static string EndMessage(DemoEndReason reason, LocalizationService loc)
        => reason switch
        {
            DemoEndReason.Exited => loc["Demo.Msg.Exited"],
            DemoEndReason.Expired => loc["Demo.Msg.SessionExpired"],
            DemoEndReason.Invalid => loc["Demo.Msg.SessionInvalid"],
            DemoEndReason.Ended => loc["Demo.Msg.SessionEnded"],
            _ => loc["Demo.Msg.SessionEnded"],
        };
}
