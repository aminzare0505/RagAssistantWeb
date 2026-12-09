using RagAssistant.Client.Generated;
using RagAssistant.Web.Documents;

namespace RagAssistant.Web.Tests;

public sealed class DocumentMetadataValidatorTests
{
    [Theory]
    [InlineData("report.pdf", 1)]
    [InlineData("report.doc", 2)]
    [InlineData("report.docx", 2)]
    [InlineData("report.xls", 3)]
    [InlineData("report.xlsx", 3)]
    [InlineData("report.txt", 4)]
    [InlineData("report.csv", 5)]
    [InlineData("report.exe", 0)]
    [InlineData("report", 0)]
    public void TypeFromFileName_returns_the_contract_value(string fileName, int expected)
    {
        Assert.Equal(expected, (int)DocumentTypeInfo.TypeFromFileName(fileName));
    }

    [Fact]
    public void A_matching_file_name_and_type_produce_no_errors()
    {
        Assert.Empty(DocumentMetadataValidator.ValidateFileName("report.pdf", (FileType)1));
    }

    [Fact]
    public void A_mismatched_extension_is_rejected()
    {
        var errors = DocumentMetadataValidator.ValidateFileName("report.pdf", (FileType)2);

        Assert.Contains(errors, error => error.Contains("extension must match", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void A_blank_file_name_is_rejected(string fileName)
    {
        Assert.Contains(
            DocumentMetadataValidator.ValidateFileName(fileName, (FileType)1),
            error => error.Contains("required", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void A_path_in_the_file_name_is_rejected()
    {
        var errors = DocumentMetadataValidator.ValidateFileName("..\\secret.pdf", (FileType)1);

        Assert.Contains(errors, error => error.Contains("path", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void A_reserved_device_name_is_rejected()
    {
        var errors = DocumentMetadataValidator.ValidateFileName("CON.pdf", (FileType)1);

        Assert.Contains(errors, error => error.Contains("reserved", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void A_file_name_longer_than_the_limit_is_rejected()
    {
        var fileName = new string('a', DocumentMetadataValidator.MaxFileNameLength) + ".pdf";

        Assert.NotEmpty(DocumentMetadataValidator.ValidateFileName(fileName, (FileType)1));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("contracts_2026")]
    [InlineData("contracts-2026")]
    public void A_valid_or_absent_collection_name_produces_no_errors(string? collectionName)
    {
        Assert.Empty(DocumentMetadataValidator.ValidateCollectionName(collectionName));
    }

    [Theory]
    [InlineData("contracts 2026")]
    [InlineData("contracts/2026")]
    [InlineData("قراردادها")]
    public void An_invalid_collection_name_is_rejected(string collectionName)
    {
        Assert.NotEmpty(DocumentMetadataValidator.ValidateCollectionName(collectionName));
    }
}
