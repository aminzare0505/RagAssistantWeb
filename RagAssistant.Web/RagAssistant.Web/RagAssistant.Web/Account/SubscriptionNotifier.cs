namespace RagAssistant.Web.Account;

public interface ISubscriptionNotifier
{
    event Action? Changed;

    void NotifyChanged();
}

internal sealed class SubscriptionNotifier : ISubscriptionNotifier
{
    public event Action? Changed;

    public void NotifyChanged()
    {
        Changed?.Invoke();
    }
}
