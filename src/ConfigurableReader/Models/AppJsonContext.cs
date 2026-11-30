using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ConfigurableReader.Models;

/// <summary>
/// Compile-time JSON serialization for the files the app persists. Produces the same JSON as
/// reflection-based serialization, but works in trimmed release builds (no reflection needed).
/// </summary>
[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(AppSettings))]
[JsonSerializable(typeof(List<BookRecord>))]
internal partial class AppJsonContext : JsonSerializerContext
{
}
