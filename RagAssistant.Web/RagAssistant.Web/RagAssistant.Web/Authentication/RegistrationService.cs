using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using RagAssistant.Client.Generated;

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

    public RegistrationService(IClient client, ILogger<RegistrationService>? logger = null)
    {
        _client = client;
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
            return RegistrationResult.Failure(AuthenticationMessages.UsernameRequired);
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            return RegistrationResult.Failure(AuthenticationMessages.EmailRequired);
        }

        if (string.IsNullOrEmpty(password))
        {
            return RegistrationResult.Failure(AuthenticationMessages.PasswordRequired);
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
                return RegistrationResult.Failure(AuthenticationMessages.RegistrationUnexpected);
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
            return RegistrationResult.Failure(AuthenticationMessages.RegistrationCancelled);
        }
        catch (TaskCanceledException)
        {
            // HttpClient timeout (the caller did not cancel).
            _logger.LogWarning("The registration request timed out.");
            return RegistrationResult.Failure(AuthenticationMessages.Timeout);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning("The registration request failed at the transport level: {Error}.", ex.HttpRequestError);
            return RegistrationResult.Failure(AuthenticationMessages.NetworkError);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "The registration request failed unexpectedly.");
            return RegistrationResult.Failure(AuthenticationMessages.RegistrationUnexpected);
        }
    }

    /// <summary>
    /// Maps an HTTP status code returned by the API onto a user-facing message.
    /// </summary>
    private static string MapStatusCode(int statusCode) => statusCode switch
    {
        (int)HttpStatusCode.BadRequest => AuthenticationMessages.RegistrationBadRequest,
        (int)HttpStatusCode.Conflict => AuthenticationMessages.AccountExists,
        (int)HttpStatusCode.TooManyRequests => AuthenticationMessages.TooManyRequests,
        >= 500 => AuthenticationMessages.ServerError,
        _ => AuthenticationMessages.RegistrationUnexpected,
    };
}
