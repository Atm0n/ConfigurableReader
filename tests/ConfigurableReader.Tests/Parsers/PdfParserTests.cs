using ConfigurableReader.Parsers.Pdf;
using ConfigurableReader.Tests.TestSupport;
using Shouldly;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Outline;
using UglyToad.PdfPig.Outline.Destinations;
using UglyToad.PdfPig.Writer;

namespace ConfigurableReader.Tests.Parsers;

public class PdfParserTests
{
    [Fact]
    public void FormatName_IsPdf()
    {
        var parser = new PdfBookParser();
        parser.FormatName.ShouldBe("PDF Documents");
    }

    [Fact]
    public void SupportedExtensions_ContainsPdf()
    {
        var parser = new PdfBookParser();
        parser.SupportedExtensions.ShouldContain(".pdf");
    }

    [Fact]
    public async Task CreateSourceAsync_ExtractsTextFromEveryPageInOrder()
    {
        using var temp = new TempDirectory();
        string path = temp.File("sample.pdf");
        CreatePdf(path, withBookmarks: false, "Opening page text", "Closing page text");

        using var source = await new PdfBookParser().CreateSourceAsync(path);
        string text = await source.GetTextAsync(0, source.TotalLength);

        text.ShouldBe("Opening page text Closing page text");
        source.TableOfContents.ShouldBeEmpty();
    }

    [Fact]
    public async Task CreateSourceAsync_MapsBookmarksToPageStartPositions()
    {
        using var temp = new TempDirectory();
        string path = temp.File("bookmarked.pdf");
        CreatePdf(path, withBookmarks: true, "Opening page text", "Closing page text");

        using var source = await new PdfBookParser().CreateSourceAsync(path);
        string text = await source.GetTextAsync(0, source.TotalLength);

        source.TableOfContents.Count.ShouldBe(2);
        source.TableOfContents[0].Title.ShouldBe("Chapter 1");
        source.TableOfContents[0].Position.ShouldBe(0);
        source.TableOfContents[1].Title.ShouldBe("Chapter 2");
        source.TableOfContents[1].Position.ShouldBe(text.IndexOf("Closing", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ExtractCoverImageAsync_WithoutImages_ReturnsNull()
    {
        using var temp = new TempDirectory();
        string path = temp.File("noimages.pdf");
        CreatePdf(path, withBookmarks: false, "Only text here");

        (await new PdfBookParser().ExtractCoverImageAsync(path)).ShouldBeNull();
    }

    private static void CreatePdf(string path, bool withBookmarks, params string[] pageTexts)
    {
        var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);

        foreach (string pageText in pageTexts)
        {
            var page = builder.AddPage(PageSize.A4);
            page.AddText(pageText, 12, new PdfPoint(50, 700), font);
        }

        if (withBookmarks)
        {
            var nodes = pageTexts.Select((_, i) => (BookmarkNode)new DocumentBookmarkNode(
                $"Chapter {i + 1}", 0,
                new ExplicitDestination(i + 1, ExplicitDestinationType.FitPage, ExplicitDestinationCoordinates.Empty),
                [])).ToList();
            builder.Bookmarks = new Bookmarks(nodes);
        }

        File.WriteAllBytes(path, builder.Build());
    }
}
