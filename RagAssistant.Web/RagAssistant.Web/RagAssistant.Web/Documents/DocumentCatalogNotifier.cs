namespace RagAssistant.Web.Documents;

public interface IDocumentCatalogNotifier
{
    event Action? DocumentsChanged;

    void NotifyChanged();
}

internal sealed class DocumentCatalogNotifier : IDocumentCatalogNotifier
{
    public event Action? DocumentsChanged;

    public void NotifyChanged()
    {
        DocumentsChanged?.Invoke();
    }
}
