using ConfigurableReader.Parsers.Epub;
using ConfigurableReader.Tests.TestSupport;
using Shouldly;
using System.IO.Compression;
using System.Text;

namespace ConfigurableReader.Tests.Parsers;

public class EpubParserTests
{
    [Fact]
    public void FormatName_IsEpub()
    {
        var parser = new EpubBookParser();
        parser.FormatName.ShouldBe("EPUB Books");
    }

    [Fact]
    public void SupportedExtensions_ContainsEpub()
    {
        var parser = new EpubBookParser();
        parser.SupportedExtensions.ShouldContain(".epub");
    }

    [Fact]
    public void ExtractTextFromHtml_RemovesScriptsAndInsertsBlockSpacing()
    {
        string html = "<html><head><style>body { color: red; }</style><script>alert(1);</script></head><body><h1>Chapter 1</h1><p>First paragraph.</p><p>Second paragraph.</p></body></html>";
        string extracted = EpubBookParser.ExtractTextFromHtml(html);
        string normalized = EpubBookParser.NormalizeWhitespace(extracted);

        normalized.ShouldBe("Chapter 1 First paragraph. Second paragraph.");
    }

    [Fact]
    public async Task CreateSourceAsync_JoinsChaptersInSpineOrderWithSingleSpace()
    {
        using var temp = new TempDirectory();
        string path = CreateSampleEpub(temp);

        using var source = await new EpubBookParser().CreateSourceAsync(path);
        string text = await source.GetTextAsync(0, source.TotalLength);

        text.ShouldBe(FullText);
        source.TotalLength.ShouldBe(FullText.Length);
    }

    [Fact]
    public async Task CreateSourceAsync_ReadsTitleFromMetadata()
    {
        using var temp = new TempDirectory();
        string path = CreateSampleEpub(temp);

        using var source = await new EpubBookParser().CreateSourceAsync(path);

        source.Title.ShouldBe("The Test Book");
    }

    [Fact]
    public async Task CreateSourceAsync_MapsTableOfContentsToChapterStarts()
    {
        using var temp = new TempDirectory();
        string path = CreateSampleEpub(temp);

        using var source = await new EpubBookParser().CreateSourceAsync(path);

        source.TableOfContents.Select(t => t.Title).ShouldBe(["One", "Two"]);
        source.TableOfContents[0].Position.ShouldBe(0);
        source.TableOfContents[1].Position.ShouldBe(FullText.IndexOf("Chapter Two", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(0, 11)]   // inside chapter one
    [InlineData(15, 20)]  // spans the virtual space between chapters
    [InlineData(30, 100)] // runs past the end: clamped
    public async Task GetTextAsync_ReturnsTheRequestedSlice(int start, int count)
    {
        using var temp = new TempDirectory();
        string path = CreateSampleEpub(temp);

        using var source = await new EpubBookParser().CreateSourceAsync(path);
        string slice = await source.GetTextAsync(start, count);

        slice.ShouldBe(FullText.Substring(start, Math.Min(count, FullText.Length - start)));
    }

    private const string FullText = "Chapter One Alpha beta. Chapter Two Gamma delta.";

    /// <summary>Builds a minimal but valid EPUB 3 file: metadata, a nav document and two chapters.</summary>
    private static string CreateSampleEpub(TempDirectory temp)
    {
        string path = temp.File("sample.epub");
        using var zip = ZipFile.Open(path, ZipArchiveMode.Create);

        // The mimetype entry must come first and be stored uncompressed.
        Add(zip, "mimetype", "application/epub+zip", CompressionLevel.NoCompression);
        Add(zip, "META-INF/container.xml", """
            <?xml version="1.0"?>
            <container version="1.0" xmlns="urn:oasis:names:tc:opendocument:xmlns:container">
              <rootfiles><rootfile full-path="OEBPS/content.opf" media-type="application/oebps-package+xml"/></rootfiles>
            </container>
            """);
        Add(zip, "OEBPS/content.opf", """
            <?xml version="1.0" encoding="UTF-8"?>
            <package xmlns="http://www.idpf.org/2007/opf" version="3.0" unique-identifier="uid">
              <metadata xmlns:dc="http://purl.org/dc/elements/1.1/">
                <dc:identifier id="uid">urn:uuid:test-book</dc:identifier>
                <dc:title>The Test Book</dc:title>
                <dc:language>en</dc:language>
              </metadata>
              <manifest>
                <item id="nav" href="nav.xhtml" media-type="application/xhtml+xml" properties="nav"/>
                <item id="c1" href="c1.xhtml" media-type="application/xhtml+xml"/>
                <item id="c2" href="c2.xhtml" media-type="application/xhtml+xml"/>
              </manifest>
              <spine><itemref idref="c1"/><itemref idref="c2"/></spine>
            </package>
            """);
        Add(zip, "OEBPS/nav.xhtml", """
            <html xmlns="http://www.w3.org/1999/xhtml" xmlns:epub="http://www.idpf.org/2007/ops">
              <head><title>Contents</title></head>
              <body><nav epub:type="toc"><ol>
                <li><a href="c1.xhtml">One</a></li>
                <li><a href="c2.xhtml">Two</a></li>
              </ol></nav></body>
            </html>
            """);
        Add(zip, "OEBPS/c1.xhtml", Chapter("Chapter One", "Alpha beta."));
        Add(zip, "OEBPS/c2.xhtml", Chapter("Chapter Two", "Gamma delta."));
        return path;
    }

    private static string Chapter(string heading, string body) => $"""
        <html xmlns="http://www.w3.org/1999/xhtml">
          <head><title>{heading}</title><style>p {"{"} margin: 0; {"}"}</style></head>
          <body><h1>{heading}</h1><p>{body}</p></body>
        </html>
        """;

    private static void Add(ZipArchive zip, string name, string content, CompressionLevel level = CompressionLevel.Optimal)
    {
        using var writer = new StreamWriter(zip.CreateEntry(name, level).Open(), new UTF8Encoding(false));
        writer.Write(content);
    }
}
