using ConfigurableReader.Core;
using ConfigurableReader.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ConfigurableReader.Services;

public class ReaderController
{
    private readonly DocumentRegistry _documentRegistry;
    private readonly ReaderService _readerService;
    private List<BookRecord> _bookRecords = [];

    public string? CurrentBookFilePath { get; private set; }
    public BookRecord? CurrentRecord => CurrentBookFilePath != null ? FindRecord(CurrentBookFilePath) : null;

    private int _suppressCodeUpdatesCount;
    public bool IsUpdatingFromCode => _suppressCodeUpdatesCount > 0;

    public IDisposable SuppressCodeUpdates()
    {
        return new UpdateGuard(this);
    }

    private class UpdateGuard : IDisposable
    {
        private readonly ReaderController _controller;
        private bool _disposed;

        public UpdateGuard(ReaderController controller)
        {
            _controller = controller;
            System.Threading.Interlocked.Increment(ref _controller._suppressCodeUpdatesCount);
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                System.Threading.Interlocked.Decrement(ref _controller._suppressCodeUpdatesCount);
                _disposed = true;
            }
        }
    }

    public ReaderController(DocumentRegistry documentRegistry, ReaderService readerService)
    {
        _documentRegistry = documentRegistry ?? throw new ArgumentNullException(nameof(documentRegistry));
        _readerService = readerService ?? throw new ArgumentNullException(nameof(readerService));
        LoadBookRecords();
    }

    public void LoadBookRecords()
    {
        _bookRecords = BookRecordStore.Load();
    }

    public List<BookRecord> BookRecords => _bookRecords;

    private BookRecord? FindRecord(string filePath) =>
        _bookRecords.FirstOrDefault(r => PathsEqual(r.FilePath, filePath));

    /// <summary>
    /// Compares library identifiers. Local paths are case-insensitive on Windows and macOS
    /// (default file systems), so "C:\Books\A.epub" and "c:\books\a.epub" map to one record.
    /// URLs and Linux paths stay case-sensitive.
    /// </summary>
    public static bool PathsEqual(string? a, string? b)
    {
        if (a == null || b == null) return a == b;

        bool isUrl = a.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                     a.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
        bool caseInsensitive = !isUrl && (OperatingSystem.IsWindows() || OperatingSystem.IsMacOS());

        return string.Equals(a, b, caseInsensitive ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
    }

    public BookRecord GetOrCreateRecord(string filePath)
    {
        var record = FindRecord(filePath);
        if (record == null)
        {
            record = new BookRecord { FilePath = filePath };
            _bookRecords.Add(record);
        }
        return record;
    }

    public void SaveCurrentPosition()
    {
        var record = CurrentRecord;
        if (record != null)
        {
            record.ScrollPosition = _readerService.CurrentPosition;
            record.LastReadDate = DateTime.Now;
            BookRecordStore.Save(_bookRecords);
        }
    }

    // Opens run one at a time: an overlapping open (double click, drag & drop while a slow PDF
    // loads) could otherwise save one book's position into another book's record.
    private readonly SemaphoreSlim _openLock = new(1, 1);

    public async Task<string> OpenBookAsync(string filePath)
    {
        await _openLock.WaitAsync();
        try
        {
            // Parse first: if this throws, the previously opened book stays current
            // and no library record is created for the failed path.
            var source = await _documentRegistry.CreateSourceAsync(filePath);

            // Persist progress in the book being replaced (opening a file or URL from inside the
            // reader, or drag & drop), otherwise that position is lost.
            SaveCurrentPosition();

            int resumePosition = FindRecord(filePath)?.ScrollPosition ?? 0;
            using (SuppressCodeUpdates())
            {
                try
                {
                    await _readerService.SetSourceAsync(source, resumePosition);
                }
                catch
                {
                    source.Dispose();
                    throw;
                }
            }

            // Only now does the new book become current and get a library record: if loading its
            // text failed above, the library has no ghost entry carrying the previous book's position.
            CurrentBookFilePath = filePath;
            var record = GetOrCreateRecord(filePath);

            record.LastReadDate = DateTime.Now;
            record.TotalLength = source.TotalLength;
            if (!string.IsNullOrEmpty(source.Title))
            {
                record.Title = source.Title;
            }
            else if (string.IsNullOrEmpty(record.Title))
            {
                record.Title = Path.GetFileNameWithoutExtension(filePath);
            }

            BookRecordStore.Save(_bookRecords);
            return record.Title;
        }
        finally
        {
            _openLock.Release();
        }
    }

    public void RemoveBookRecord(BookRecord record)
    {
        _bookRecords.Remove(record);
        BookRecordStore.Save(_bookRecords);
        if (PathsEqual(CurrentBookFilePath, record.FilePath))
        {
            CurrentBookFilePath = null;
        }
    }
}
