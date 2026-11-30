using ConfigurableReader.Parsers.Markdown;
using ConfigurableReader.Tests.TestSupport;
using Shouldly;

namespace ConfigurableReader.Tests.Parsers;

public class MarkdownParserTests
{
    [Fact]
    public async Task CreateSourceAsync_ReadsAndNormalizesMarkdown()
    {
        string text = await ParseAsync("# Hello\n\nThis is **Markdown**.");

        text.ShouldContain("Hello");
        text.ShouldContain("This is Markdown.");
    }

    [Fact]
    public async Task CreateSourceAsync_StripsMarkupButKeepsReadableText()
    {
        string text = await ParseAsync("""
            ## Shopping list

            - [Apples](https://example.com/apples)
            - *Bread*

            > Quoted `code` line
            """);

        text.ShouldBe("Shopping list Apples Bread Quoted code line");
    }

    [Fact]
    public void SupportedExtensions_IncludeBothCommonMarkdownExtensions()
    {
        new MarkdownBookParser().SupportedExtensions.ShouldBe([".md", ".markdown"], ignoreOrder: true);
    }

    private static async Task<string> ParseAsync(string markdown)
    {
        using var temp = new TempDirectory();
        string path = temp.File("doc.md");
        await File.WriteAllTextAsync(path, markdown, TestContext.Current.CancellationToken);

        using var source = await new MarkdownBookParser().CreateSourceAsync(path);
        return await source.GetTextAsync(0, source.TotalLength);
    }
}
