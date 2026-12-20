using RagAssistant.Client.Generated;

namespace RagAssistant.Web.Demo;

public sealed record DemoSessionInfo(DateTimeOffset IssuedAtUtc, DateTimeOffset ExpiresAtUtc);

public interface IDemoSessionService
{
    Task<DemoResult<DemoAvailabilityModel>> GetAvailabilityAsync(CancellationToken cancellationToken = default);

    Task<DemoResult<DemoSessionInfo>> StartSessionAsync(CancellationToken cancellationToken = default);

    Task<DemoResult<DemoSessionStatusModel>> GetCurrentSessionAsync(CancellationToken cancellationToken = default);

    Task EndLocalSessionAsync(CancellationToken cancellationToken = default);
}
