using System.Net;
using RagAssistant.Client.Generated;
using RagAssistant.Web.Localization;
using RagAssistant.Web.Tenancy;

namespace RagAssistant.Web.Account;

public sealed class SubscriptionService : ISubscriptionService
{
    private readonly IClient _client;
    private readonly ILogger<SubscriptionService> _logger;
    private readonly LocalizationService _loc;

    public SubscriptionService(IClient client, ILogger<SubscriptionService> logger, LocalizationService loc)
    {
        _client = client;
        _logger = logger;
        _loc = loc;
    }

    public Task<AccountResult<IReadOnlyList<PlanCatalogItemModel>>> GetPlansAsync(
        CancellationToken cancellationToken = default)
        => ExecuteAsync(
            async token =>
            {
                var response = await _client.PlansGETAsync(token);

                if (response is null || !response.IsSuccess || response.Value is null)
                {
                    return AccountApiResults.MapFailure<IReadOnlyList<PlanCatalogItemModel>>(
                        response?.StatusCode,
                        response?.Message,
                        AccountApiResults.ToErrors(response?.Errors),
                        _loc["Plans.Msg.CatalogLoadFailed"],
                        _loc,
                        response?.Quota);
                }

                return AccountResult<IReadOnlyList<PlanCatalogItemModel>>.Success(
                    response.Value.ToArray(),
                    response.Message);
            },
            _loc["Plans.Msg.CatalogLoadFailed"],
            cancellationToken);

    public Task<AccountResult<CurrentSubscriptionModel>> GetSubscriptionAsync(
        CancellationToken cancellationToken = default)
        => ExecuteAsync(
            async token =>
            {
                var response = await _client.SubscriptionGETAsync(cancellationToken: token);

                if (response is null || !response.IsSuccess || response.Value is null)
                {
                    return AccountApiResults.MapFailure<CurrentSubscriptionModel>(
                        response?.StatusCode,
                        response?.Message,
                        AccountApiResults.ToErrors(response?.Errors),
                        _loc["Plans.Msg.SubscriptionLoadFailed"],
                        _loc,
                        response?.Quota);
                }

                return AccountResult<CurrentSubscriptionModel>.Success(response.Value, response.Message);
            },
            _loc["Plans.Msg.SubscriptionLoadFailed"],
            cancellationToken);

    public Task<AccountResult<PurchaseModel>> PurchaseAsync(
        string planCode,
        string? idempotencyKey = null,
        CancellationToken cancellationToken = default)
    {
        var code = (planCode ?? string.Empty).Trim();

        if (code.Length == 0)
        {
            return Task.FromResult(AccountResult<PurchaseModel>.Failure(_loc["Plans.Msg.PlanCodeRequired"]));
        }

        var key = string.IsNullOrWhiteSpace(idempotencyKey) ? null : idempotencyKey.Trim();

        if (key is { Length: > 100 })
        {
            return Task.FromResult(AccountResult<PurchaseModel>.Failure(_loc["Plans.Msg.IdempotencyInvalid"]));
        }

        return ExecuteAsync(
            async token =>
            {
                var request = new CreatePurchaseRequest
                {
                    PlanCode = code,
                    IdempotencyKey = key,
                };

                var response = await _client.PurchasesPOSTAsync(request, token);

                if (response is null || !response.IsSuccess || response.Value is null)
                {
                    return AccountApiResults.MapFailure<PurchaseModel>(
                        response?.StatusCode,
                        response?.Message,
                        AccountApiResults.ToErrors(response?.Errors),
                        _loc["Plans.Msg.PurchaseFailed"],
                        _loc,
                        response?.Quota);
                }

                return AccountResult<PurchaseModel>.Success(response.Value, response.Message);
            },
            _loc["Plans.Msg.PurchaseFailed"],
            cancellationToken);
    }

    public Task<AccountResult<PurchaseModel>> GetPurchaseAsync(
        Guid purchaseId,
        CancellationToken cancellationToken = default)
    {
        if (purchaseId == Guid.Empty)
        {
            return Task.FromResult(AccountResult<PurchaseModel>.Failure(_loc["Plans.Msg.PurchaseNotFound"]));
        }

        return ExecuteAsync(
            async token =>
            {
                var response = await _client.PurchasesGETAsync(purchaseId, token);

                if (response is null || !response.IsSuccess || response.Value is null)
                {
                    return AccountApiResults.MapFailure<PurchaseModel>(
                        response?.StatusCode,
                        response?.Message,
                        AccountApiResults.ToErrors(response?.Errors),
                        _loc["Plans.Msg.PurchaseLoadFailed"],
                        _loc,
                        response?.Quota);
                }

                return AccountResult<PurchaseModel>.Success(response.Value, response.Message);
            },
            _loc["Plans.Msg.PurchaseLoadFailed"],
            cancellationToken);
    }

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
                    "A subscription request failed with HTTP {StatusCode}.",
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
                "A subscription request failed at the transport level: {Error}.",
                exception.HttpRequestError);

            return AccountResult<T>.Failure(_loc["Account.Msg.NetworkError"]);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "A subscription request failed unexpectedly.");
            return AccountResult<T>.Failure(_loc["Account.Msg.Unexpected"]);
        }
    }
}
