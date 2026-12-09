using RagAssistant.Client.Generated;
using RagAssistant.Web.Documents;

namespace RagAssistant.Web.Tests;

public sealed class DocumentFormatTests
{
    [Theory]
    [InlineData(null, "—")]
    [InlineData(0L, "—")]
    [InlineData(512L, "512 B")]
    [InlineData(2048L, "2 KB")]
    [InlineData(1572864L, "1.5 MB")]
    public void Size_uses_binary_units(long? bytes, string expected)
    {
        Assert.Equal(expected, DocumentFormat.Size(bytes));
    }

    [Fact]
    public void DisplayName_falls_back_to_the_identifier()
    {
        Assert.Equal("Document #12", DocumentFormat.DisplayName(null, 12));
        Assert.Equal("Document #12", DocumentFormat.DisplayName("   ", 12));
        Assert.Equal("report.pdf", DocumentFormat.DisplayName("report.pdf", 12));
    }

    [Fact]
    public void Created_renders_a_dash_for_an_absent_date()
    {
        Assert.Equal("—", DocumentFormat.Created(null));
    }

    [Theory]
    [InlineData(0, "Unknown")]
    [InlineData(1, "Uploaded")]
    [InlineData(2, "Indexed")]
    [InlineData(3, "Failed")]
    [InlineData(4, "Processing")]
    [InlineData(5, "Processed")]
    [InlineData(6, "Deleting")]
    public void Status_labels_follow_the_contract_values(int value, string expected)
    {
        Assert.Equal(expected, DocumentStatusInfo.From((FileStatus)value).Label);
    }

    [Fact]
    public void Processing_and_deleting_are_marked_as_busy()
    {
        Assert.True(DocumentStatusInfo.From((FileStatus)4).IsBusy);
        Assert.True(DocumentStatusInfo.From((FileStatus)6).IsBusy);
        Assert.False(DocumentStatusInfo.From((FileStatus)1).IsBusy);
    }
}
