namespace RagAssistant.Web.Authentication;

/// <summary>
/// User-facing strings for the authentication flow.
/// </summary>
/// <remarks>
/// The application has no localization infrastructure yet (the Razor template is English-only and
/// the API returns its own localized messages). This type is the single place where the new
/// authentication strings live, so they can be moved behind an <c>IStringLocalizer</c> later
/// without touching the components.
/// </remarks>
public static class AuthenticationMessages
{
    // Validation
    public const string UsernameRequired = "Enter your username.";
    public const string PasswordRequired = "Enter your password.";
    public const string UsernameTooLong = "The username is too long.";
    public const string EmailRequired = "Enter your email address.";
    public const string EmailInvalid = "Enter a valid email address.";
    public const string EmailTooLong = "The email address is too long.";
    public const string PasswordConfirmationRequired = "Re-enter your password.";
    public const string PasswordMismatch = "The passwords do not match.";

    // Sign-in outcome
    public const string InvalidCredentials = "The username or password is incorrect.";
    public const string Forbidden = "This account is not allowed to sign in.";
    public const string BadRequest = "The sign-in request was rejected. Check your details and try again.";
    public const string TooManyRequests = "Too many sign-in attempts. Wait a moment and try again.";
    public const string ServerError = "The server could not complete the request. Please try again later.";
    public const string NetworkError = "The server is unreachable. Check your connection and try again.";
    public const string Timeout = "The server took too long to respond. Please try again.";
    public const string Cancelled = "The sign-in attempt was cancelled.";
    public const string Unexpected = "Sign-in failed unexpectedly. Please try again.";

    // Registration outcome
    public const string RegistrationBadRequest = "The registration details were rejected. Check the username, email and password.";
    public const string AccountExists = "An account with this username or email address already exists.";
    public const string RegistrationCancelled = "The registration attempt was cancelled.";
    public const string RegistrationUnexpected = "Registration failed unexpectedly. Please try again.";

    // Session
    public const string SessionExpired = "Your session has expired. Sign in again.";
    public const string SignOutFailed = "Signing out locally. The server could not be notified.";
}
