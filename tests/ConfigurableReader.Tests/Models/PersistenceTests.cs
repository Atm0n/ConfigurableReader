using ConfigurableReader.Common;
using ConfigurableReader.Core;
using ConfigurableReader.Models;
using ConfigurableReader.Tests.TestSupport;
using Shouldly;

namespace ConfigurableReader.Tests.Models;

/// <summary>
/// Settings and the library are the user's only state: they must survive a save/load cycle
/// and a damaged file must never crash the app.
/// </summary>
[Collection(AppDataCollection.Name)]
public class PersistenceTests
{
    [Fact]
    public void AppPaths_UseTheTestDataDirectory()
    {
        // Guards the isolation itself: if this fails, tests would touch the real library.
        AppPaths.DataDirectory.ShouldBe(TestEnvironment.DataDirectory);
        AppPaths.BookRecordsFile.ShouldStartWith(TestEnvironment.DataDirectory);
        AppPaths.SettingsFile.ShouldStartWith(TestEnvironment.DataDirectory);
    }

    [Fact]
    public void BookRecordStore_SaveThenLoad_RoundTripsRecords()
    {
        var record = new BookRecord
        {
            FilePath = @"C:\books\roundtrip.epub",
            Title = "Round Trip",
            ScrollPosition = 4_321,
            TotalLength = 10_000,
        };
        record.CustomBookmarks.Add(new BookmarkItem("Favourite line", 1_234));

        BookRecordStore.Save([record]);
        var loaded = BookRecordStore.Load().ShouldHaveSingleItem();

        loaded.FilePath.ShouldBe(record.FilePath);
        loaded.Title.ShouldBe("Round Trip");
        loaded.ScrollPosition.ShouldBe(4_321);
        loaded.TotalLength.ShouldBe(10_000);
        loaded.CustomBookmarks.ShouldHaveSingleItem().Position.ShouldBe(1_234);
    }

    [Fact]
    public void BookRecordStore_CorruptFile_LoadsEmptyLibraryInsteadOfThrowing()
    {
        File.WriteAllText(AppPaths.BookRecordsFile, "{ this is not json");

        BookRecordStore.Load().ShouldBeEmpty();
    }

    [Fact]
    public void BookRecordStore_Save_LeavesNoTemporaryFileBehind()
    {
        BookRecordStore.Save([new BookRecord { FilePath = "a.txt" }]);

        File.Exists(AppPaths.BookRecordsFile + ".tmp").ShouldBeFalse();
    }

    [Fact]
    public void AppSettings_SaveThenLoad_RoundTripsUserChoices()
    {
        var settings = new AppSettings
        {
            FontSize = 72,
            ReadingMode = "RSVP",
            RsvpWpm = 450,
            SpeedReadingMode = true,
            SpeedReadingBoldRatio = 0.3,
            Language = "ca-ES",
        };

        settings.Save();
        var loaded = AppSettings.Load();

        loaded.FontSize.ShouldBe(72);
        loaded.ReadingMode.ShouldBe("RSVP");
        loaded.RsvpWpm.ShouldBe(450);
        loaded.SpeedReadingMode.ShouldBeTrue();
        loaded.SpeedReadingBoldRatio.ShouldBe(0.3);
        loaded.Language.ShouldBe("ca-ES");
    }

    [Fact]
    public void AppSettings_CorruptFile_FallsBackToDefaults()
    {
        File.WriteAllText(AppPaths.SettingsFile, "<<garbage>>");

        var settings = AppSettings.Load();

        settings.ReadingMode.ShouldBe("Marquee");
        settings.KeyBindings.ShouldNotBeNull();
    }

    [Fact]
    public void AppSettings_FileWithoutKeyBindings_GetsDefaultBindings()
    {
        // Settings written by an older version had no KeyBindings section.
        File.WriteAllText(AppPaths.SettingsFile, """{ "FontSize": 60, "KeyBindings": null }""");

        var settings = AppSettings.Load();

        settings.FontSize.ShouldBe(60);
        settings.KeyBindings.GetKey(ReaderAction.TogglePlayPause).ShouldBe(Avalonia.Input.Key.Space);
    }
}
