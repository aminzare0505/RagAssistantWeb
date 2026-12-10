using RagAssistant.Client.Generated;
using RagAssistant.Web.Documents;

namespace RagAssistant.Web.Tests;

/// <summary>
/// The documents page must show the status and type the API returned; these tests pin the Persian
/// projection of the numeric contract values.
/// </summary>
public sealed class DocumentUiTextTests
{
    [Theory]
    [InlineData(0, "نامشخص")]
    [InlineData(1, "بارگذاری‌شده")]
    [InlineData(2, "ایندکس‌شده")]
    [InlineData(3, "ناموفق")]
    [InlineData(4, "در حال پردازش")]
    [InlineData(5, "پردازش‌شده")]
    [InlineData(6, "در حال حذف")]
    public void Status_labels_follow_the_contract_values(int value, string expected)
    {
        Assert.Equal(expected, DocumentUiText.StatusLabel((FileStatus)value));
    }

    [Theory]
    [InlineData(1, "PDF")]
    [InlineData(2, "Word")]
    [InlineData(3, "Excel")]
    [InlineData(4, "متن")]
    [InlineData(5, "CSV")]
    [InlineData(0, "نامشخص")]
    public void Type_labels_follow_the_contract_values(int value, string expected)
    {
        Assert.Equal(expected, DocumentUiText.TypeLabel((FileType)value));
    }

    [Theory]
    [InlineData(1, "is-uploaded")]
    [InlineData(2, "is-ready")]
    [InlineData(3, "is-failed")]
    [InlineData(4, "is-busy")]
    [InlineData(5, "is-ready")]
    [InlineData(6, "is-busy")]
    [InlineData(0, "is-unknown")]
    public void Status_css_classes_follow_the_contract_values(int value, string expected)
    {
        Assert.Equal(expected, DocumentUiText.StatusCssClass((FileStatus)value));
    }

    [Fact]
    public void Every_status_has_a_description()
    {
        foreach (var value in Enumerable.Range(0, 7))
        {
            Assert.False(string.IsNullOrWhiteSpace(DocumentUiText.StatusDescription((FileStatus)value)));
        }
    }

    [Fact]
    public void Only_processing_and_deleting_are_busy()
    {
        foreach (var value in Enumerable.Range(0, 7))
        {
            var expected = value is DocumentUiText.ProcessingStatus or DocumentUiText.DeletingStatus;

            Assert.Equal(expected, DocumentStatusInfo.From((FileStatus)value).IsBusy);
        }
    }
}
