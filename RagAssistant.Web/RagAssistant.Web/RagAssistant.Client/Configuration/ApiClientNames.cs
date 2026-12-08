namespace RagAssistant.Client.Configuration;

/// <summary>
/// Names of the <see cref="System.Net.Http.HttpClient"/> instances created for the RagAssistant API.
/// </summary>
public static class ApiClientNames
{
    /// <summary>
    /// Dedicated, authentication-handler-free client used for refresh-token calls.
    /// Keeping the refresh channel separate prevents a circular dependency between the
    /// generated client, the bearer-token handler and the token store.
    /// </summary>
    public const string Refresh = "RagAssistantApi.Refresh";
}
