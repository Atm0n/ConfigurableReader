using Shouldly;

namespace ConfigurableReader.Tests;

public class ProgramArgumentsTests
{
    [Fact]
    public void ParseDataDirectoryArgument_ReturnsAbsolutePathOfFollowingArgument()
    {
        string relative = Path.Combine("portable", "data");

        string? result = Program.ParseDataDirectoryArgument(["--data-dir", relative]);

        result.ShouldBe(Path.GetFullPath(relative));
    }

    [Fact]
    public void ParseDataDirectoryArgument_IsCaseInsensitiveAndIgnoresOtherArguments()
    {
        string folder = Path.Combine(Path.GetTempPath(), "reader-data");

        Program.ParseDataDirectoryArgument(["book.epub", "--DATA-DIR", folder]).ShouldBe(folder);
    }

    public static TheoryData<string[]> ArgumentsWithoutDataDirectory => new()
    {
        Array.Empty<string>(),
        new[] { "--data-dir" },
        new[] { "--data-dir", "  " },
        new[] { "--other", "value" },
    };

    [Theory]
    [MemberData(nameof(ArgumentsWithoutDataDirectory))]
    public void ParseDataDirectoryArgument_WithoutUsableValue_ReturnsNull(string[] args)
    {
        Program.ParseDataDirectoryArgument(args).ShouldBeNull();
    }
}
