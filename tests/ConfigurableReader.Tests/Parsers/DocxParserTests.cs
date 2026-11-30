using ConfigurableReader.Parsers.Docx;
using ConfigurableReader.Tests.TestSupport;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Shouldly;

namespace ConfigurableReader.Tests.Parsers;

public class DocxParserTests
{
    [Fact]
    public void FormatName_IsDocx()
    {
        var parser = new DocxBookParser();
        parser.FormatName.ShouldBe("Word Documents");
    }

    [Fact]
    public void SupportedExtensions_ContainsDocx()
    {
        var parser = new DocxBookParser();
        parser.SupportedExtensions.ShouldContain(".docx");
    }

    [Fact]
    public async Task CreateSourceAsync_JoinsParagraphsAndNormalizesWhitespace()
    {
        using var temp = new TempDirectory();
        string path = temp.File("sample.docx");
        CreateDocx(path, "First paragraph.", "   ", "Second   paragraph\twith  gaps.");

        using var source = await new DocxBookParser().CreateSourceAsync(path);
        string text = await source.GetTextAsync(0, source.TotalLength);

        // Blank paragraphs are skipped; runs of whitespace collapse to single spaces.
        text.ShouldBe("First paragraph. Second paragraph with gaps.");
        source.TotalLength.ShouldBe(text.Length);
    }

    [Fact]
    public async Task CreateSourceAsync_WithCorruptFile_Throws()
    {
        using var temp = new TempDirectory();
        string path = temp.File("broken.docx");
        await File.WriteAllTextAsync(path, "this is not a zip package", TestContext.Current.CancellationToken);

        await Should.ThrowAsync<Exception>(() => new DocxBookParser().CreateSourceAsync(path));
    }

    private static void CreateDocx(string path, params string[] paragraphs)
    {
        using var document = WordprocessingDocument.Create(path, WordprocessingDocumentType.Document);
        var mainPart = document.AddMainDocumentPart();
        var body = new Body();
        foreach (string paragraph in paragraphs)
        {
            body.Append(new Paragraph(new Run(new Text(paragraph) { Space = SpaceProcessingModeValues.Preserve })));
        }
        mainPart.Document = new Document(body);
    }
}
