using System.Net;
using RagAssistant.Client.Generated;
using RagAssistant.Web.Localization;
using RagAssistant.Web.Tenancy;

namespace RagAssistant.Web.Account;

public sealed class PlanUsageService : IPlanUsageService
{
    private readonly IClient _client;
    private readonly ILogger<PlanUsageService> _logger;
    private readonly LocalizationService _loc;

    public PlanUsageService(IClient client, ILogger<PlanUsageService> logger, LocalizationService loc)
    {
        _client = client;
        _logger = logger;
        _loc = loc;
    }

    public Task<AccountResult<EffectiveLimitsModel>> GetLimitsAsync(
        CancellationToken cancellationToken = default)
        => ExecuteAsync(
            async token =>
            {
                var response = await _client.Limits2Async(cancellationToken: token);

                if (response is null || !response.IsSuccess || response.Value is null)
                {
                    return AccountApiResults.MapFailure<EffectiveLimitsModel>(
                        response?.StatusCode,
                        response?.Message,
                        AccountApiResults.ToErrors(response?.Errors),
                        _loc["Usage.Msg.LimitsLoadFailed"],
                        _loc,
                        response?.Quota);
                }

                return AccountResult<EffectiveLimitsModel>.Success(response.Value, response.Message);
            },
            _loc["Usage.Msg.LimitsLoadFailed"],
            cancellationToken);

    public Task<AccountResult<TenantUsageModel>> GetUsageAsync(
        CancellationToken cancellationToken = default)
        => ExecuteAsync(
            async token =>
            {
                var response = await _client.UsageAsync(cancellationToken: token);

                if (response is null || !response.IsSuccess || response.Value is null)
                {
                    return AccountApiResults.MapFailure<TenantUsageModel>(
                        response?.StatusCode,
                        response?.Message,
                        AccountApiResults.ToErrors(response?.Errors),
                        _loc["Usage.Msg.UsageLoadFailed"],
                        _loc,
                        response?.Quota);
                }

                return AccountResult<TenantUsageModel>.Success(response.Value, response.Message);
            },
            _loc["Usage.Msg.UsageLoadFailed"],
            cancellationToken);

    private async Task<AccountResult<T>> ExecuteAsync<T>(
        Func<CancellationToken, Task<AccountResult<T>>> action,
        string fallbackMessage,
        CancellationToken cancellationToken)
    {
        try
        {
            return await action(cancellationToken);
        }
        catch (ApiException exception)
        {
            var (message, errors) = AccountApiResults.Extract(exception);
            var quota = QuotaExceededParser.FromApiException(exception);

            if (exception.StatusCode != (int)HttpStatusCode.Unauthorized)
            {
                _logger.LogInformation(
                    "A plan/usage request failed with HTTP {StatusCode}.",
                    exception.StatusCode);
            }

            return AccountApiResults.MapFailure<T>(
                exception.StatusCode,
                message,
                errors,
                fallbackMessage,
                _loc,
                quota);
        }
        catch (TenantContextRequiredException)
        {
            return AccountResult<T>.Failure(_loc["Workspace.Msg.SelectionRequired"]);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return AccountResult<T>.Failure(_loc["Account.Msg.Cancelled"]);
        }
        catch (TaskCanceledException)
        {
            return AccountResult<T>.Failure(_loc["Account.Msg.Timeout"]);
        }
        catch (HttpRequestException exception)
        {
            _logger.LogWarning(
                "A plan/usage request failed at the transport level: {Error}.",
                exception.HttpRequestError);

            return AccountResult<T>.Failure(_loc["Account.Msg.NetworkError"]);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "A plan/usage request failed unexpectedly.");
            return AccountResult<T>.Failure(_loc["Account.Msg.Unexpected"]);
        }
    }
}

