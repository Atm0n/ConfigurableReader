using ConfigurableReader.Core;
using ConfigurableReader.Models;
using ConfigurableReader.Parsers.Txt;
using ConfigurableReader.Services;
using ConfigurableReader.Tests.TestSupport;
using Moq;
using Shouldly;

namespace ConfigurableReader.Tests.Services;

[Collection(AppDataCollection.Name)]
public class ReaderControllerTests
{
    [Fact]
    public void Constructor_InitializesEmptyBookRecords_WhenStoreIsEmpty()
    {
        // Arrange
        var registry = new DocumentRegistry();
        var readerService = new ReaderService();

        // Act
        var controller = new ReaderController(registry, readerService);

        // Assert
        // This will be empty if BookRecordStore.Load() returns empty or file doesn't exist during test.
        controller.BookRecords.ShouldNotBeNull();
    }

    [Fact]
    public void GetOrCreateRecord_AddsNewRecordToBookRecords()
    {
        // Arrange
        var registry = new DocumentRegistry();
        var readerService = new ReaderService();
        var controller = new ReaderController(registry, readerService);
        int initialCount = controller.BookRecords.Count;

        // Act
        var record = controller.GetOrCreateRecord("C:\\test\\book.txt");

        // Assert
        record.ShouldNotBeNull();
        record.FilePath.ShouldBe("C:\\test\\book.txt");
        controller.BookRecords.Count.ShouldBe(initialCount + 1);
        controller.BookRecords.ShouldContain(r => r.FilePath == "C:\\test\\book.txt");
    }

    [Fact]
    public void BookRecord_ProgressPercentageAndFormattedProgress_CalculatesCorrectly()
    {
        var record = new global::ConfigurableReader.Models.BookRecord
        {
            ScrollPosition = 250,
            TotalLength = 1000
        };

        record.ProgressPercentage.ShouldBe(25.0);
        record.FormattedProgress.ShouldBe($"{25.0:F1}%");
    }

    [Fact]
    public void BookRecord_FormattedProgress_WhenTotalLengthZero_ReturnsZeroPercent()
    {
        var record = new global::ConfigurableReader.Models.BookRecord
        {
            ScrollPosition = 0,
            TotalLength = 0
        };

        record.ProgressPercentage.ShouldBe(0);
        record.FormattedProgress.ShouldBe("0%");
    }

    [Fact]
    public async Task OpenBookAsync_WhenParsingFails_DoesNotChangeCurrentBookOrCreateRecord()
    {
        // Arrange: registry with no parsers, so any open throws NotSupportedException
        var registry = new DocumentRegistry();
        var readerService = new ReaderService();
        var controller = new ReaderController(registry, readerService);
        const string badPath = @"C:\test\unsupported.xyz";
        int initialCount = controller.BookRecords.Count;

        // Act
        await Should.ThrowAsync<NotSupportedException>(() => controller.OpenBookAsync(badPath));

        // Assert
        controller.CurrentBookFilePath.ShouldBeNull();
        controller.CurrentRecord.ShouldBeNull();
        controller.BookRecords.Count.ShouldBe(initialCount);
        controller.BookRecords.ShouldNotContain(r => r.FilePath == badPath);
    }

    [Fact]
    public void PathsEqual_IgnoresCaseForLocalPathsOnlyOnWindowsAndMac()
    {
        bool expected = OperatingSystem.IsWindows() || OperatingSystem.IsMacOS();
        ReaderController.PathsEqual(@"C:\Books\Novel.epub", @"c:\books\novel.epub").ShouldBe(expected);
        ReaderController.PathsEqual(@"C:\Books\Novel.epub", @"C:\Books\Novel.epub").ShouldBeTrue();
    }

    [Fact]
    public void PathsEqual_UrlsAreCaseSensitive()
    {
        ReaderController.PathsEqual("https://example.com/Article", "https://example.com/article").ShouldBeFalse();
        ReaderController.PathsEqual(null, null).ShouldBeTrue();
        ReaderController.PathsEqual("a.txt", null).ShouldBeFalse();
    }

    [Fact]
    public async Task OpenBookAsync_WhileAnotherBookIsOpen_SavesThatBooksPosition()
    {
        using var temp = new TempDirectory();
        string first = await WriteBookAsync(temp, "first.txt");
        string second = await WriteBookAsync(temp, "second.txt");
        var (controller, reader) = CreateControllerWithTxtParser();

        await controller.OpenBookAsync(first);
        await reader.ResetPositionAsync(1_234);
        await controller.OpenBookAsync(second);

        // In memory and on disk: switching books must not lose the place in the first one.
        controller.GetOrCreateRecord(first).ScrollPosition.ShouldBe(1_234);
        BookRecordStore.Load().Single(r => ReaderController.PathsEqual(r.FilePath, first)).ScrollPosition.ShouldBe(1_234);
    }

    [Fact]
    public async Task OpenBookAsync_ReopeningABook_ResumesAtSavedPosition()
    {
        using var temp = new TempDirectory();
        string first = await WriteBookAsync(temp, "resume-a.txt");
        string second = await WriteBookAsync(temp, "resume-b.txt");
        var (controller, reader) = CreateControllerWithTxtParser();

        await controller.OpenBookAsync(first);
        await reader.ResetPositionAsync(2_000);
        await controller.OpenBookAsync(second);
        await controller.OpenBookAsync(first);

        reader.CurrentPosition.ShouldBe(2_000);
    }

    [Fact]
    public async Task OpenBookAsync_RecordsTitleAndLength()
    {
        using var temp = new TempDirectory();
        string path = await WriteBookAsync(temp, "My Novel.txt");
        var (controller, _) = CreateControllerWithTxtParser();

        string title = await controller.OpenBookAsync(path);

        title.ShouldBe("My Novel"); // plain text has no metadata: falls back to the file name
        controller.CurrentRecord.ShouldNotBeNull();
        controller.CurrentRecord.TotalLength.ShouldBe(BookLength);
    }

    [Fact]
    public async Task RemoveBookRecord_ForTheOpenBook_ClearsCurrentBook()
    {
        using var temp = new TempDirectory();
        string path = await WriteBookAsync(temp, "remove-me.txt");
        var (controller, _) = CreateControllerWithTxtParser();
        await controller.OpenBookAsync(path);

        controller.RemoveBookRecord(controller.CurrentRecord!);

        controller.CurrentBookFilePath.ShouldBeNull();
        BookRecordStore.Load().ShouldNotContain(r => ReaderController.PathsEqual(r.FilePath, path));
    }

    [Fact]
    public async Task OpenBookAsync_WhenTextFailsToLoad_KeepsPreviousBookAndCreatesNoRecord()
    {
        using var temp = new TempDirectory();
        string first = await WriteBookAsync(temp, "keep-me.txt");
        var brokenSource = new Mock<IBookSource>();
        brokenSource.Setup(s => s.TotalLength).Returns(1_000);
        brokenSource.Setup(s => s.GetTextAsync(It.IsAny<int>(), It.IsAny<int>())).ThrowsAsync(new IOException("unreadable"));
        var (controller, reader) = CreateControllerWithParsers(ParserFor(".broken", () => brokenSource.Object));
        string broken = temp.File("bad.broken");

        await controller.OpenBookAsync(first);
        await reader.ResetPositionAsync(1_234);
        await Should.ThrowAsync<IOException>(() => controller.OpenBookAsync(broken));

        controller.CurrentBookFilePath.ShouldBe(first);
        controller.BookRecords.ShouldNotContain(r => ReaderController.PathsEqual(r.FilePath, broken));
        reader.CurrentPosition.ShouldBe(1_234);
        reader.BufferText.ShouldStartWith("w"); // still the first book's text
        brokenSource.Verify(s => s.Dispose(), Times.Once);
    }

    [Fact]
    public async Task OpenBookAsync_OverlappingOpens_DoNotSaveOneBooksPositionIntoAnother()
    {
        using var temp = new TempDirectory();
        string first = await WriteBookAsync(temp, "overlap-a.txt");
        string last = temp.File("overlap-c.fast"); // parses instantly, so it races the slow load
        string slow = temp.File("overlap-b.slow");
        var release = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var slowSource = new Mock<IBookSource>();
        slowSource.Setup(s => s.TotalLength).Returns(2_000);
        slowSource.Setup(s => s.GetTextAsync(It.IsAny<int>(), It.IsAny<int>())).Returns(release.Task);
        var (controller, reader) = CreateControllerWithParsers(
            ParserFor(".slow", () => slowSource.Object),
            ParserFor(".fast", () => new MemoryBookSource(new string('f', 3_000))));

        await controller.OpenBookAsync(first);
        await reader.ResetPositionAsync(1_234);

        Task openSlow = controller.OpenBookAsync(slow); // stuck loading its text
        Task openLast = controller.OpenBookAsync(last); // requested while the slow one loads
        release.SetResult(new string('s', 2_000));
        await Task.WhenAll(openSlow, openLast);

        controller.CurrentBookFilePath.ShouldBe(last);
        controller.GetOrCreateRecord(first).ScrollPosition.ShouldBe(1_234);
        controller.GetOrCreateRecord(slow).ScrollPosition.ShouldBe(0); // not the first book's 1,234
    }

    private static IBookParser ParserFor(string extension, Func<IBookSource> createSource)
    {
        var parser = new Mock<IBookParser>();
        parser.Setup(p => p.SupportedExtensions).Returns([extension]);
        parser.Setup(p => p.CreateSourceAsync(It.IsAny<string>())).ReturnsAsync(createSource);
        return parser.Object;
    }

    private static (ReaderController Controller, ReaderService Reader) CreateControllerWithParsers(params IBookParser[] extra)
    {
        var registry = new DocumentRegistry();
        registry.RegisterParser(new TxtBookParser());
        foreach (var parser in extra) registry.RegisterParser(parser);
        var reader = new ReaderService();
        return (new ReaderController(registry, reader), reader);
    }

    private const int BookLength = 5_000;

    private static (ReaderController Controller, ReaderService Reader) CreateControllerWithTxtParser()
    {
        var registry = new DocumentRegistry();
        registry.RegisterParser(new TxtBookParser());
        var reader = new ReaderService();
        return (new ReaderController(registry, reader), reader);
    }

    private static async Task<string> WriteBookAsync(TempDirectory temp, string name)
    {
        string path = temp.File(name);
        await File.WriteAllTextAsync(path, new string('w', BookLength), TestContext.Current.CancellationToken);
        return path;
    }
}
