using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using RagAssistant.Client.Generated;
using RagAssistant.Web.Localization;

namespace RagAssistant.Web.Authentication;

/// <summary>
/// Implementation of the account-registration use case on top of the generated API client.
/// </summary>
/// <remarks>
/// <para>
/// The generated API client owns the request/response contract. This service only validates the
/// required values, calls the endpoint and translates failures into messages that are safe to
/// display. Passwords and response bodies are never logged.
/// </para>
/// <para>
/// Registration does not create a session: the endpoint returns the created user, not tokens. The
/// UI therefore sends the user back to the sign-in page after a successful registration.
/// </para>
/// </remarks>
public sealed class RegistrationService : IRegistrationService
{
    private readonly IClient _client;
    private readonly ILogger<RegistrationService> _logger;
    private readonly LocalizationService _loc;

    public RegistrationService(IClient client, LocalizationService loc, ILogger<RegistrationService>? logger = null)
    {
        _client = client;
        _loc = loc;
        _logger = logger ?? NullLogger<RegistrationService>.Instance;
    }

    public async Task<RegistrationResult> RegisterAsync(
        string userName,
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userName))
        {
            return RegistrationResult.Failure(_loc["Validation.UsernameRequired"]);
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            return RegistrationResult.Failure(_loc["Validation.EmailRequired"]);
        }

        if (string.IsNullOrEmpty(password))
        {
            return RegistrationResult.Failure(_loc["Validation.PasswordRequired"]);
        }

        try
        {
            // The DTO is the generated one; nothing is duplicated on the web side.
            var response = await _client.RegisterAsync(
                new RegisterUserRequest
                {
                    UserName = userName.Trim(),
                    Email = email.Trim(),
                    Password = password,
                },
                cancellationToken);

            if (response is null)
            {
                _logger.LogWarning("The registration endpoint returned an empty response.");
                return RegistrationResult.Failure(_loc["Auth.Msg.RegistrationUnexpected"]);
            }

            if (!response.IsSuccess || response.Value is null)
            {
                _logger.LogInformation(
                    "The registration endpoint rejected the request with status code {StatusCode}.",
                    response.StatusCode);

                return RegistrationResult.Failure(MapStatusCode(response.StatusCode));
            }

            return RegistrationResult.Success();
        }
        catch (ApiException ex)
        {
            // The generated client throws for every status other than 201. The response body is
            // never surfaced; only the status code is mapped onto a safe message.
            _logger.LogInformation("The registration request failed with HTTP {StatusCode}.", ex.StatusCode);
            return RegistrationResult.Failure(MapStatusCode(ex.StatusCode));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return RegistrationResult.Failure(_loc["Auth.Msg.RegistrationCancelled"]);
        }
        catch (TaskCanceledException)
        {
            // HttpClient timeout (the caller did not cancel).
            _logger.LogWarning("The registration request timed out.");
            return RegistrationResult.Failure(_loc["Auth.Msg.Timeout"]);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning("The registration request failed at the transport level: {Error}.", ex.HttpRequestError);
            return RegistrationResult.Failure(_loc["Auth.Msg.NetworkError"]);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "The registration request failed unexpectedly.");
            return RegistrationResult.Failure(_loc["Auth.Msg.RegistrationUnexpected"]);
        }
    }

    /// <summary>
    /// Maps an HTTP status code returned by the API onto a user-facing message.
    /// </summary>
    private string MapStatusCode(int statusCode) => statusCode switch
    {
        (int)HttpStatusCode.BadRequest => _loc["Auth.Msg.RegistrationBadRequest"],
        (int)HttpStatusCode.Conflict => _loc["Auth.Msg.AccountExists"],
        (int)HttpStatusCode.TooManyRequests => _loc["Auth.Msg.TooManyRequests"],
        >= 500 => _loc["Auth.Msg.ServerError"],
        _ => _loc["Auth.Msg.RegistrationUnexpected"],
    };
}
