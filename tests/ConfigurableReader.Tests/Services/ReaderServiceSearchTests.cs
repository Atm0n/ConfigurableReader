using ConfigurableReader.Core;
using ConfigurableReader.Services;
using Shouldly;

namespace ConfigurableReader.Tests.Services;

/// <summary>
/// Search reads the book in 100,000-character chunks with an overlap of (query length - 1),
/// so these tests deliberately place matches across chunk boundaries.
/// </summary>
public class ReaderServiceSearchTests
{
    private const int ChunkSize = 100_000;
    private const string Needle = "needle";

    [Fact]
    public async Task FindNextAsync_FindsFirstMatchAtOrAfterStart()
    {
        var service = await CreateServiceAsync(Haystack(1_000, (100, Needle), (500, Needle)));

        (await service.FindNextAsync(Needle, 0)).ShouldBe(100);
        (await service.FindNextAsync(Needle, 100)).ShouldBe(100);
        (await service.FindNextAsync(Needle, 101)).ShouldBe(500);
    }

    [Fact]
    public async Task FindNextAsync_FindsMatchStraddlingChunkBoundary()
    {
        int position = ChunkSize - 3; // "nee" in the first chunk, "dle" in the second
        var service = await CreateServiceAsync(Haystack(250_000, (position, Needle)));

        (await service.FindNextAsync(Needle, 0)).ShouldBe(position);
    }

    [Fact]
    public async Task FindNextAsync_IsCaseInsensitive()
    {
        var service = await CreateServiceAsync(Haystack(1_000, (42, "NeEdLe")));

        (await service.FindNextAsync(Needle, 0)).ShouldBe(42);
    }

    [Theory]
    [InlineData("")]
    [InlineData("absent")]
    public async Task FindNextAsync_WhenNothingToFind_ReturnsMinusOne(string query)
    {
        var service = await CreateServiceAsync(Haystack(1_000, (10, Needle)));

        (await service.FindNextAsync(query, 0)).ShouldBe(-1);
    }

    [Fact]
    public async Task FindNextAsync_StartPastEnd_ReturnsMinusOne()
    {
        var service = await CreateServiceAsync(Haystack(1_000, (10, Needle)));

        (await service.FindNextAsync(Needle, 5_000)).ShouldBe(-1);
    }

    [Fact]
    public async Task FindPreviousAsync_FindsNearestEarlierMatch()
    {
        var service = await CreateServiceAsync(Haystack(1_000, (100, Needle), (500, Needle)));

        (await service.FindPreviousAsync(Needle, 999)).ShouldBe(500);
        (await service.FindPreviousAsync(Needle, 400)).ShouldBe(100);
    }

    [Fact]
    public async Task FindPreviousAsync_FindsMatchStraddlingChunkBoundary()
    {
        // Searching back from 199,999 reads [100,000, 200,000) first, then [5, 100,005):
        // a match spanning 100,000 only fits in the overlap of the second chunk.
        int position = ChunkSize - 2;
        var service = await CreateServiceAsync(Haystack(250_000, (position, Needle)));

        (await service.FindPreviousAsync(Needle, 199_999)).ShouldBe(position);
    }

    [Fact]
    public async Task FindPreviousAsync_WhenNoEarlierMatch_ReturnsMinusOne()
    {
        var service = await CreateServiceAsync(Haystack(1_000, (500, Needle)));

        (await service.FindPreviousAsync(Needle, 100)).ShouldBe(-1);
    }

    private static async Task<ReaderService> CreateServiceAsync(string text)
    {
        var service = new ReaderService();
        await service.SetSourceAsync(new MemoryBookSource(text));
        return service;
    }

    /// <summary>A run of filler text with the given words written at exact positions.</summary>
    private static string Haystack(int length, params (int Position, string Word)[] words)
    {
        char[] chars = new string('.', length).ToCharArray();
        foreach (var (position, word) in words)
        {
            word.CopyTo(0, chars, position, word.Length);
        }
        return new string(chars);
    }
}
