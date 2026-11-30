namespace ConfigurableReader.Tests.TestSupport;

/// <summary>A uniquely named temporary folder that is deleted when disposed.</summary>
internal sealed class TempDirectory : IDisposable
{
    public string Path { get; } =
        System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ConfigurableReader.Tests", Guid.NewGuid().ToString("N"));

    public TempDirectory() => Directory.CreateDirectory(Path);

    /// <summary>Full path for a file inside this folder (the file is not created).</summary>
    public string File(string name) => System.IO.Path.Combine(Path, name);

    public void Dispose()
    {
        try { Directory.Delete(Path, recursive: true); }
        catch (IOException) { /* best effort: a parser may still hold a handle briefly */ }
    }
}

/// <summary>
/// Tests in this collection read or write the shared app data folder (library, settings),
/// so they run one at a time instead of racing each other's saves.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class AppDataCollection
{
    public const string Name = "AppData";
}
