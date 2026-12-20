using System.Net;
using System.Text.RegularExpressions;
using RagAssistant.Client.Generated;
using RagAssistant.Web.Localization;

namespace RagAssistant.Web.Account;

public sealed class AccountService : IAccountService
{
    private static readonly Regex WhitespacePattern = new("\\s+", RegexOptions.Compiled);

    private readonly IClient _client;
    private readonly ILogger<AccountService> _logger;
    private readonly LocalizationService _loc;

    public AccountService(IClient client, ILogger<AccountService> logger, LocalizationService loc)
    {
        _client = client;
        _logger = logger;
        _loc = loc;
    }

    public async Task<AccountResult<UserWorkspaceModel>> CreateOrganizationAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        var trimmed = (name ?? string.Empty).Trim();

        if (trimmed.Length == 0)
        {
            return AccountResult<UserWorkspaceModel>.Failure(_loc["Account.Msg.OrgNameRequired"]);
        }

        if (trimmed.Any(char.IsControl))
        {
            return AccountResult<UserWorkspaceModel>.Failure(_loc["Account.Msg.OrgNameInvalid"]);
        }

        var normalized = WhitespacePattern.Replace(trimmed, " ");

        if (normalized.Length < 3 || normalized.Length > 200)
        {
            return AccountResult<UserWorkspaceModel>.Failure(_loc["Account.Msg.OrgNameLength"]);
        }

        try
        {
            var response = await _client.TenantsAsync(
                new CreateOrganizationRequest { Name = normalized },
                cancellationToken);

            if (response is null || !response.IsSuccess || response.Value is null)
            {
                return AccountApiResults.MapFailure<UserWorkspaceModel>(
                    response?.StatusCode,
                    response?.Message,
                    AccountApiResults.ToErrors(response?.Errors),
                    _loc["Account.Msg.CreateOrgFailed"],
                    _loc,
                    response?.Quota);
            }

            return AccountResult<UserWorkspaceModel>.Success(response.Value, response.Message);
        }
        catch (ApiException exception)
        {
            var (message, errors) = AccountApiResults.Extract(exception);
            var quota = QuotaExceededParser.FromApiException(exception);

            if (exception.StatusCode != (int)HttpStatusCode.Unauthorized)
            {
                _logger.LogInformation(
                    "Organization creation failed with HTTP {StatusCode}.",
                    exception.StatusCode);
            }

            return AccountApiResults.MapFailure<UserWorkspaceModel>(
                exception.StatusCode,
                message,
                errors,
                _loc["Account.Msg.CreateOrgFailed"],
                _loc,
                quota);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return AccountResult<UserWorkspaceModel>.Failure(_loc["Account.Msg.Cancelled"]);
        }
        catch (TaskCanceledException)
        {
            return AccountResult<UserWorkspaceModel>.Failure(_loc["Account.Msg.Timeout"]);
        }
        catch (HttpRequestException exception)
        {
            _logger.LogWarning(
                "Organization creation failed at the transport level: {Error}.",
                exception.HttpRequestError);

            return AccountResult<UserWorkspaceModel>.Failure(_loc["Account.Msg.NetworkError"]);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Organization creation failed unexpectedly.");
            return AccountResult<UserWorkspaceModel>.Failure(_loc["Account.Msg.Unexpected"]);
        }
    }
}

