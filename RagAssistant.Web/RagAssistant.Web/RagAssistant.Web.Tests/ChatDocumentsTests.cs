using RagAssistant.Client.Generated;
using RagAssistant.Web.Chat;

namespace RagAssistant.Web.Tests;

/// <summary>
/// The document picker must only offer documents the retrieval pipeline can actually use, and the
/// list it filters always comes from the owner-scoped documents endpoint.
/// </summary>
public sealed class ChatDocumentsTests
{
    [Theory]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(3, false)]
    [InlineData(4, false)]
    [InlineData(5, true)]
    [InlineData(6, false)]
    [InlineData(0, false)]
    public void Only_indexed_and_processed_documents_are_selectable(int status, bool expected)
    {
        var document = new DocumentDto { Id = 1, Status = (FileStatus)status, FileName = "report.pdf" };

        Assert.Equal(expected, ChatDocuments.IsRetrievable(document));
    }

    [Fact]
    public void Documents_without_an_identity_are_ignored()
    {
        DocumentDto[] documents =
        [
            new() { Id = 0, Status = (FileStatus)2, FileName = "no-identity.pdf" },
            new() { Id = 4, Status = (FileStatus)2, FileName = "indexed.pdf" },
            new() { Id = 5, Status = (FileStatus)4, FileName = "still-processing.pdf" },
        ];

        var retrievable = ChatDocuments.Retrievable(documents);

        var only = Assert.Single(retrievable);
        Assert.Equal(4, only.Id);
    }

    [Fact]
    public void A_missing_page_is_treated_as_empty()
    {
        Assert.Empty(ChatDocuments.Retrievable(null));
    }

    [Fact]
    public void Display_name_falls_back_to_the_document_id()
    {
        Assert.Equal("report.pdf", ChatDocuments.DisplayName(new DocumentDto { Id = 3, FileName = "report.pdf" }));
        Assert.Equal("سند #3", ChatDocuments.DisplayName(new DocumentDto { Id = 3, FileName = "  " }));
    }

    [Fact]
    public void Labels_use_the_existing_type_and_status_projections()
    {
        var document = new DocumentDto { Id = 2, Type = (FileType)1, Status = (FileStatus)2, FileName = "a.pdf" };

        Assert.Equal("PDF", ChatDocuments.TypeLabel(document));
        Assert.Equal("ایندکس‌شده", ChatDocuments.StatusLabel(document));
    }
}
