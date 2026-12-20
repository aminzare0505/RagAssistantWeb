using System.Net;
using RagAssistant.Client.Generated;
using RagAssistant.Web.Authentication;
using RagAssistant.Web.Localization;

namespace RagAssistant.Web.Demo;

public sealed class DemoSessionService : IDemoSessionService
{
    private readonly IClient _client;
    private readonly IDemoSessionState _state;
    private readonly ITokenStore _tokenStore;
    private readonly LocalizationService _loc;
    private readonly ILogger<DemoSessionService> _logger;
    private readonly SemaphoreSlim _startGate = new(1, 1);
    private readonly SemaphoreSlim _statusGate = new(1, 1);

    public DemoSessionService(
        IClient client,
        IDemoSessionState state,
        ITokenStore tokenStore,
        LocalizationService loc,
        ILogger<DemoSessionService> logger)
    {
        _client = client;
        _state = state;
        _tokenStore = tokenStore;
        _loc = loc;
        _logger = logger;
    }

    public Task<DemoResult<DemoAvailabilityModel>> GetAvailabilityAsync(
        CancellationToken cancellationToken = default)
        => ExecuteAsync(
            async token =>
            {
                var response = await _client.AvailabilityAsync(cancellationToken: token);

                if (response is null || !response.IsSuccess || response.Value is null)
                {
                    return DemoApiResults.MapFailure<DemoAvailabilityModel>(
                        response?.StatusCode,
                        response?.Message,
                        ToErrors(response?.Errors),
                        _loc["Demo.Msg.Unavailable"],
                        _loc);
                }

                return DemoResult<DemoAvailabilityModel>.Success(response.Value, response.Message);
            },
            _loc["Demo.Msg.Unavailable"],
            cancellationToken);

    public async Task<DemoResult<DemoSessionInfo>> StartSessionAsync(
        CancellationToken cancellationToken = default)
    {
        var tokens = await _tokenStore.GetAsync(cancellationToken);

        if (tokens is not null)
        {
            return DemoResult<DemoSessionInfo>.Failure(_loc["Demo.Msg.GuestOnly"]);
        }

        if (!_startGate.Wait(0))
        {
            return DemoResult<DemoSessionInfo>.Failure(_loc["Demo.Msg.StartInProgress"]);
        }

        try
        {
            await _state.EnsureRestoredAsync(cancellationToken);

            if (_state.IsActive)
            {
                return DemoResult<DemoSessionInfo>.Failure(_loc["Demo.Msg.AlreadyActive"], statusCode: 409);
            }

            return await ExecuteAsync(
                async token =>
                {
                    var response = await _client.SessionsAsync(cancellationToken: token);
                    var issued = response?.Value;

                    if (response is null
                        || !response.IsSuccess
                        || issued is null
                        || string.IsNullOrWhiteSpace(issued.Token))
                    {
                        return DemoApiResults.MapFailure<DemoSessionInfo>(
                            response?.StatusCode,
                            response?.Message,
                            ToErrors(response?.Errors),
                            _loc["Demo.Msg.StartFailed"],
                            _loc);
                    }

                    await _state.SetSessionAsync(
                        issued.Token,
                        issued.IssuedAtUtc,
                        issued.ExpiresAtUtc,
                        token);

                    return DemoResult<DemoSessionInfo>.Success(
                        new DemoSessionInfo(issued.IssuedAtUtc, issued.ExpiresAtUtc),
                        response.Message);
                },
                _loc["Demo.Msg.StartFailed"],
                cancellationToken);
        }
        finally
        {
            _startGate.Release();
        }
    }

    public async Task<DemoResult<DemoSessionStatusModel>> GetCurrentSessionAsync(
        CancellationToken cancellationToken = default)
    {
        await _state.EnsureRestoredAsync(cancellationToken);

        if (!_state.HasSession)
        {
            return DemoResult<DemoSessionStatusModel>.Failure(_loc["Demo.Msg.NoActiveSession"]);
        }

        await _statusGate.WaitAsync(cancellationToken);

        try
        {
            return await ExecuteAsync(
                async token =>
                {
                    var response = await _client.Current2Async(cancellationToken: token);

                    if (response is null || !response.IsSuccess || response.Value is null)
                    {
                        if (response?.StatusCode == (int)HttpStatusCode.Unauthorized)
                        {
                            await _state.MarkEndedAsync(DemoEndReason.Invalid, CancellationToken.None);
                        }

                        return DemoApiResults.MapFailure<DemoSessionStatusModel>(
                            response?.StatusCode,
                            response?.Message,
                            ToErrors(response?.Errors),
                            _loc["Demo.Msg.StatusFailed"],
                            _loc);
                    }

                    await _state.ApplyStatusAsync(response.Value, token);
                    return DemoResult<DemoSessionStatusModel>.Success(response.Value, response.Message);
                },
                _loc["Demo.Msg.StatusFailed"],
                cancellationToken);
        }
        finally
        {
            _statusGate.Release();
        }
    }

    public Task EndLocalSessionAsync(CancellationToken cancellationToken = default)
        => _state.ClearAsync(DemoEndReason.Exited, cancellationToken);

    private async Task<DemoResult<T>> ExecuteAsync<T>(
        Func<CancellationToken, Task<DemoResult<T>>> action,
        string fallbackMessage,
        CancellationToken cancellationToken)
    {
        try
        {
            return await action(cancellationToken);
        }
        catch (ApiException exception)
        {
            if (exception.StatusCode != (int)HttpStatusCode.Unauthorized)
            {
                _logger.LogInformation(
                    "A demo request failed with HTTP {StatusCode}.",
                    exception.StatusCode);
            }

            var (message, errors) = DemoApiResults.Extract(exception);

            if (exception.StatusCode == (int)HttpStatusCode.Unauthorized && _state.HasSession)
            {
                var reason = _state.IsClockExpired ? DemoEndReason.Expired : DemoEndReason.Invalid;
                try
                {
                    await _state.MarkEndedAsync(reason, CancellationToken.None);
                }
                catch (Exception stateException)
                {
                    _logger.LogDebug(stateException, "The demo session state could not be cleared after a 401 response.");
                }
            }

            return DemoApiResults.MapFailure<T>(
                exception.StatusCode,
                message,
                errors,
                fallbackMessage,
                _loc);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return DemoResult<T>.Failure(_loc["Demo.Msg.Cancelled"]);
        }
        catch (TaskCanceledException)
        {
            _logger.LogWarning("A demo request timed out.");
            return DemoResult<T>.Failure(_loc["Demo.Msg.Timeout"]);
        }
        catch (HttpRequestException exception)
        {
            _logger.LogWarning(
                "A demo request failed at the transport level: {Error}.",
                exception.HttpRequestError);
            return DemoResult<T>.Failure(_loc["Demo.Msg.NetworkError"]);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "A demo request failed unexpectedly.");
            return DemoResult<T>.Failure(_loc["Demo.Msg.Unexpected"]);
        }
    }

    private static IReadOnlyList<string> ToErrors(ICollection<string>? errors)
        => errors is { Count: > 0 }
            ? errors.Where(error => !string.IsNullOrWhiteSpace(error)).Select(error => error.Trim()).ToArray()
            : [];
}
