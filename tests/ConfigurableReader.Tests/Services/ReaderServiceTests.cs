using ConfigurableReader.Core;
using ConfigurableReader.Services;
using Moq;
using Shouldly;

namespace ConfigurableReader.Tests.Services;

public class ReaderServiceTests
{
    [Fact]
    public async Task SetSourceAsync_InitializesCorrectly()
    {
        // Arrange
        var service = new ReaderService();
        var mockSource = new Mock<IBookSource>();
        mockSource.Setup(s => s.TotalLength).Returns(1000);
        mockSource.Setup(s => s.GetTextAsync(It.IsAny<int>(), It.IsAny<int>()))
                  .ReturnsAsync("Sample text buffer");

        // Act
        await service.SetSourceAsync(mockSource.Object, 100);

        // Assert
        service.CurrentPosition.ShouldBe(100);
        service.TotalLength.ShouldBe(1000);
        service.BufferText.ShouldBe("Sample text buffer");
    }

    [Fact]
    public async Task Advance_UpdatesPosition_WhenNotPaused()
    {
        // Arrange
        var service = new ReaderService();
        var mockSource = new Mock<IBookSource>();
        mockSource.Setup(s => s.TotalLength).Returns(1000);
        mockSource.Setup(s => s.GetTextAsync(It.IsAny<int>(), It.IsAny<int>()))
                  .ReturnsAsync("Sample text buffer");

        await service.SetSourceAsync(mockSource.Object, 100);
        service.IsPaused = false; // Unpause

        // Act
        service.Advance(10.0, (pos, offset) =>
        {
            // Dummy mapping function that advances by 5 chars
            return (pos + 5, 0.0, false);
        });

        // Assert
        service.CurrentPosition.ShouldBe(105);
    }

    [Fact]
    public async Task AdvanceSigned_DirectionFollowsSign_NotIsReversing()
    {
        var service = new ReaderService();
        var mockSource = new Mock<IBookSource>();
        mockSource.Setup(s => s.TotalLength).Returns(1000);
        mockSource.Setup(s => s.GetTextAsync(It.IsAny<int>(), It.IsAny<int>()))
                  .ReturnsAsync("Sample text buffer");
        await service.SetSourceAsync(mockSource.Object, 100);
        service.IsPaused = false;
        service.IsReversing = true; // still easing out of forward motion

        double? receivedOffset = null;
        service.AdvanceSigned(7.0, (pos, offset) => { receivedOffset = offset; return (pos + 3, 0.0, false); });

        receivedOffset.ShouldBe(7.0);
        service.CurrentPosition.ShouldBe(103);
    }

    [Fact]
    public async Task AdvanceSigned_NegativeHittingStart_RaisesStartOfBook()
    {
        var service = new ReaderService();
        var mockSource = new Mock<IBookSource>();
        mockSource.Setup(s => s.TotalLength).Returns(1000);
        mockSource.Setup(s => s.GetTextAsync(It.IsAny<int>(), It.IsAny<int>()))
                  .ReturnsAsync("Sample text buffer");
        await service.SetSourceAsync(mockSource.Object, 5);
        service.IsReversing = true;
        service.IsPaused = false;

        bool startReached = false, endReached = false;
        service.StartOfBookReached += () => startReached = true;
        service.EndOfBookReached += () => endReached = true;

        service.AdvanceSigned(-50.0, (_, _) => (0, 0.0, true));

        startReached.ShouldBeTrue();
        endReached.ShouldBeFalse();
        service.IsPaused.ShouldBeTrue();
    }

    [Fact]
    public async Task AdvanceToPosition_UpdatesPositionAndHandlesEof()
    {
        // Arrange
        var service = new ReaderService();
        var mockSource = new Mock<IBookSource>();
        mockSource.Setup(s => s.TotalLength).Returns(500);
        mockSource.Setup(s => s.GetTextAsync(It.IsAny<int>(), It.IsAny<int>()))
                  .ReturnsAsync("Sample text buffer");

        await service.SetSourceAsync(mockSource.Object, 100);
        service.IsPaused = false;

        // Act: Advance within bounds
        service.AdvanceToPosition(250);
        service.CurrentPosition.ShouldBe(250);
        service.IsPaused.ShouldBeFalse();

        // Act: Advance to EOF
        bool eofFired = false;
        service.EndOfBookReached += () => eofFired = true;

        service.AdvanceToPosition(500);
        service.CurrentPosition.ShouldBe(500);
        service.IsPaused.ShouldBeTrue();
        eofFired.ShouldBeTrue();
    }

    [Fact]
    public async Task Advance_NearBufferEdge_StartsOnlyOneBackgroundSlideAtATime()
    {
        // Arrange: initial load returns immediately; later loads block until released.
        var service = new ReaderService();
        var release = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        int calls = 0;
        var mockSource = new Mock<IBookSource>();
        mockSource.Setup(s => s.TotalLength).Returns(200_000);
        mockSource.Setup(s => s.GetTextAsync(It.IsAny<int>(), It.IsAny<int>()))
                  .Returns(() => ++calls == 1 ? Task.FromResult(new string('a', 50_000)) : release.Task);

        await service.SetSourceAsync(mockSource.Object, 0);
        service.IsPaused = false;

        // Act: several frames close to the end of the 50k buffer while the slide is in flight.
        for (int i = 0; i < 5; i++)
        {
            service.Advance(1.0, (pos, _) => (45_000 + i, 0.0, false));
        }

        // Assert: one initial load + exactly one slide.
        calls.ShouldBe(2);

        release.SetResult(new string('b', 50_000));
        await service.PendingBufferSlide.ShouldNotBeNull();
        service.BufferStartPosition.ShouldBe(45_000 - 25_000);
    }

    [Fact]
    public async Task Advance_ReachingEndOfBook_PausesAndRaisesEndOfBook()
    {
        var service = new ReaderService();
        await service.SetSourceAsync(new MemoryBookSource(new string('x', 1_000)), 990);
        service.IsPaused = false;
        bool endReached = false, startReached = false;
        service.EndOfBookReached += () => endReached = true;
        service.StartOfBookReached += () => startReached = true;

        service.Advance(500.0, (_, _) => (1_000, 0.0, true));

        service.CurrentPosition.ShouldBe(1_000);
        service.IsPaused.ShouldBeTrue();
        endReached.ShouldBeTrue();
        startReached.ShouldBeFalse();
    }

    [Fact]
    public async Task AdvanceSigned_ReversingFromTheEnd_DoesNotReportStartOfBook()
    {
        // The first backward step is smaller than a character, so the position is still at the end.
        var service = new ReaderService();
        await service.SetSourceAsync(new MemoryBookSource(new string('x', 1_000)), 1_000);
        service.IsReversing = true;
        service.IsPaused = false;
        bool startReached = false, endReached = false;
        service.StartOfBookReached += () => startReached = true;
        service.EndOfBookReached += () => endReached = true;

        service.AdvanceSigned(-0.3, (pos, offset) => (pos, offset, false));

        service.IsPaused.ShouldBeFalse();
        startReached.ShouldBeFalse();
        endReached.ShouldBeFalse();
    }

    [Fact]
    public async Task AdvanceSigned_EasingPastTheEndAfterReversing_ClampsWithoutStopping()
    {
        // The user pressed Reverse near the end, but eased motion still carries the text forward.
        var service = new ReaderService();
        await service.SetSourceAsync(new MemoryBookSource(new string('x', 1_000)), 995);
        service.IsReversing = true;
        service.IsPaused = false;
        bool endReached = false;
        service.EndOfBookReached += () => endReached = true;

        service.AdvanceSigned(40.0, (_, _) => (1_000, 0.0, true));

        service.IsPaused.ShouldBeFalse();
        endReached.ShouldBeFalse();
        service.CurrentPosition.ShouldBe(1_000);
    }

    [Fact]
    public async Task Advance_WhilePaused_DoesNotMove()
    {
        var service = new ReaderService();
        await service.SetSourceAsync(new MemoryBookSource("some text"), 3);

        service.Advance(100.0, (pos, _) => (pos + 5, 0.0, false));

        service.CurrentPosition.ShouldBe(3);
    }

    [Fact]
    public async Task ResetPositionAsync_OutsideBuffer_ReloadsBufferAroundNewPosition()
    {
        string book = AlphabetText(200_000);
        var service = new ReaderService();
        await service.SetSourceAsync(new MemoryBookSource(book), 0);
        service.BufferStartPosition.ShouldBe(0);

        await service.ResetPositionAsync(150_000);

        service.CurrentPosition.ShouldBe(150_000);
        service.BufferStartPosition.ShouldBe(125_000); // centred: position - half the 50k buffer
        service.BufferText[150_000 - service.BufferStartPosition].ShouldBe(book[150_000]);
    }

    [Fact]
    public async Task ResetPositionAsync_IsClampedToBookBounds()
    {
        var service = new ReaderService();
        await service.SetSourceAsync(new MemoryBookSource(new string('x', 1_000)), 0);

        await service.ResetPositionAsync(-50);
        service.CurrentPosition.ShouldBe(0);

        await service.ResetPositionAsync(5_000);
        service.CurrentPosition.ShouldBe(1_000);
    }

    [Fact]
    public async Task ResetPositionAsync_StaleSlowLoad_DoesNotOverwriteNewerBuffer()
    {
        // A jump far ahead starts a slow read; a second jump back finishes first.
        // When the slow read finally completes, its result must be discarded.
        string book = AlphabetText(200_000);
        var slowRead = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var source = new Mock<IBookSource>();
        source.Setup(s => s.TotalLength).Returns(book.Length);
        source.Setup(s => s.GetTextAsync(It.IsAny<int>(), It.IsAny<int>()))
              .Returns<int, int>((start, count) => start == 125_000
                  ? slowRead.Task
                  : Task.FromResult(book.Substring(start, Math.Min(count, book.Length - start))));

        var service = new ReaderService();
        await service.SetSourceAsync(source.Object, 0);
        await service.ResetPositionAsync(100_000); // move the buffer away from the start

        Task slowJump = service.ResetPositionAsync(150_000);
        await service.ResetPositionAsync(10);
        slowRead.SetResult(book.Substring(125_000, 50_000));
        await slowJump;

        service.BufferStartPosition.ShouldBe(0);
        service.BufferText[10].ShouldBe(book[10]);
    }

    /// <summary>Text where every position has a predictable character, so slices can be verified.</summary>
    private static string AlphabetText(int length) =>
        string.Create(length, 0, (span, _) =>
        {
            for (int i = 0; i < span.Length; i++) span[i] = (char)('a' + i % 26);
        });
}
