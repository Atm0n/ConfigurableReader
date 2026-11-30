using ConfigurableReader.Core;
using Shouldly;

namespace ConfigurableReader.Tests.Core;

public class SpeedReadingProcessorTests
{
    [Fact]
    public void ProcessText_WithDefaultRatio_BoldsHalfOfWord()
    {
        // Arrange
        string text = "Reader";

        // Act
        var segments = SpeedReadingProcessor.ProcessText(text);

        // Assert
        // "Reader" has 6 letters. At 0.5 ratio, bold length should be 3: "Rea" (Bold) + "der" (Normal)
        segments.Count.ShouldBe(2);

        segments[0].Text.ShouldBe("Rea");
        segments[0].IsBold.ShouldBeTrue();

        segments[1].Text.ShouldBe("der");
        segments[1].IsBold.ShouldBeFalse();
    }

    [Fact]
    public void ProcessText_WithCustomRatio_BoldsCorrectPercentage()
    {
        // Arrange
        string text = "Configurable"; // 12 letters
        double ratio = 0.25; // 12 * 0.25 = 3 letters bolded

        // Act
        var segments = SpeedReadingProcessor.ProcessText(text, ratio);

        // Assert
        segments.Count.ShouldBe(2);

        segments[0].Text.ShouldBe("Con");
        segments[0].IsBold.ShouldBeTrue();

        segments[1].Text.ShouldBe("figurable");
        segments[1].IsBold.ShouldBeFalse();
    }

    [Fact]
    public void ProcessText_WithSingleLetterWord_ClampsToAtLeastOneBoldLetter()
    {
        // Arrange
        string text = "a";
        double ratio = 0.1;

        // Act
        var segments = SpeedReadingProcessor.ProcessText(text, ratio);

        // Assert
        // Even with a very small ratio, we should clamp to 1 bold letter
        segments.Count.ShouldBe(1);
        segments[0].Text.ShouldBe("a");
        segments[0].IsBold.ShouldBeTrue();
    }

    [Fact]
    public void ProcessText_WithNonWordCharacters_PreservesThemAsNormal()
    {
        // Arrange
        string text = "Hello, world!";

        // Act
        var segments = SpeedReadingProcessor.ProcessText(text);

        // Assert
        // "Hello" (Bold "Hel" + Normal "lo")
        // ", " (Normal ", ")
        // "world" (Bold "wor" + Normal "ld")
        // "!" (Normal "!")
        segments.Count.ShouldBe(6);

        segments[0].Text.ShouldBe("Hel");
        segments[0].IsBold.ShouldBeTrue();

        segments[1].Text.ShouldBe("lo");
        segments[1].IsBold.ShouldBeFalse();

        segments[2].Text.ShouldBe(", ");
        segments[2].IsBold.ShouldBeFalse();

        segments[3].Text.ShouldBe("wor");
        segments[3].IsBold.ShouldBeTrue();

        segments[4].Text.ShouldBe("ld");
        segments[4].IsBold.ShouldBeFalse();

        segments[5].Text.ShouldBe("!");
        segments[5].IsBold.ShouldBeFalse();
    }

    [Fact]
    public void GetBoldSpans_ReturnsAccurateIndexAndLengthForTextLayout()
    {
        // Arrange
        string text = "Speed Reader";

        // Act
        var spans = SpeedReadingProcessor.GetBoldSpans(text, 0.5);

        // Assert
        spans.Count.ShouldBe(2);
        // "Speed" starts at 0, 5 * 0.5 = ceil(2.5) = 3 chars bold ("Spe")
        spans[0].Index.ShouldBe(0);
        spans[0].Length.ShouldBe(3);

        // "Reader" starts at 6, 6 * 0.5 = 3 chars bold ("Rea")
        spans[1].Index.ShouldBe(6);
        spans[1].Length.ShouldBe(3);
    }

    /// <summary>
    /// The renderer draws <see cref="SpeedReadingProcessor.ProcessText"/> segments but positions
    /// the scrolling text with a layout built from <see cref="SpeedReadingProcessor.GetBoldSpans"/>.
    /// If the two ever disagree, bold glyphs are measured with the wrong width and the text drifts.
    /// </summary>
    [Theory]
    [InlineData("The quick brown fox jumps over the lazy dog.", 0.5)]
    [InlineData("Àlgebra, pingüí i camió: l'últim exemple!", 0.4)]
    [InlineData("Numbers 123 and symbols #$% stay normal; a I o.", 0.1)]
    [InlineData("  leading and trailing spaces  ", 1.0)]
    [InlineData("Ünïcödé — dashes… and “quotes”", 0.75)]
    [InlineData("", 0.5)]
    public void ProcessText_And_GetBoldSpans_AlwaysAgree(string text, double ratio)
    {
        var segments = SpeedReadingProcessor.ProcessText(text, ratio);
        var spans = SpeedReadingProcessor.GetBoldSpans(text, ratio);

        string.Concat(segments.Select(s => s.Text)).ShouldBe(text); // segmentation is lossless

        var boldFromSegments = new List<(int Index, int Length)>();
        int offset = 0;
        foreach (var segment in segments)
        {
            if (segment.IsBold) boldFromSegments.Add((offset, segment.Text.Length));
            offset += segment.Text.Length;
        }

        spans.ShouldBe(boldFromSegments);
    }
}
