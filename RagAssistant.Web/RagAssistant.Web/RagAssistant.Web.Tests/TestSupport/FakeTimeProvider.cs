namespace RagAssistant.Web.Tests.TestSupport;

/// <summary>
/// Minimal <see cref="TimeProvider"/> double. The real testing package
/// (Microsoft.Extensions.TimeProvider.Testing) is not part of the offline package cache, therefore
/// the clock is hand-written: the production code only uses <see cref="GetUtcNow"/>.
/// </summary>
internal sealed class FakeTimeProvider : TimeProvider
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => UtcNow;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        => throw new NotSupportedException("Timers are not used by the authentication services.");
}
