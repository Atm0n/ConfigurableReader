using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace ConfigurableReader.Models;

/// <summary>
/// Persists per-book reading positions to a dedicated file, separate from app settings.
/// </summary>
public static class BookRecordStore
{
    private static string StorePath => Common.AppPaths.BookRecordsFile;

    public static List<BookRecord> Load()
    {
        try
        {
            if (File.Exists(StorePath))
            {
                string json = File.ReadAllText(StorePath);
                return JsonSerializer.Deserialize(json, AppJsonContext.Default.ListBookRecord) ?? [];
            }
        }
        catch (Exception ex)
        {
            Common.AppLog.Error("Failed to load book records", ex);
        }
        return [];
    }

    public static void Save(List<BookRecord> records)
    {
        try
        {
            string? directory = Path.GetDirectoryName(StorePath);
            if (directory != null) Directory.CreateDirectory(directory);
            string tempPath = StorePath + ".tmp";
            string json = JsonSerializer.Serialize(records, AppJsonContext.Default.ListBookRecord);
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, StorePath, overwrite: true);
        }
        catch (Exception ex)
        {
            Common.AppLog.Error("Failed to save book records", ex);
        }
    }
}
