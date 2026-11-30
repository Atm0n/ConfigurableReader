# ConfigurableReader

[![CI Build & Test](https://github.com/Atm0n/ConfigurableReader/actions/workflows/build.yml/badge.svg?branch=main)](https://github.com/Atm0n/ConfigurableReader/actions/workflows/build.yml)
[![Latest release](https://img.shields.io/github/v/release/Atm0n/ConfigurableReader)](https://github.com/Atm0n/ConfigurableReader/releases/latest)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

A modern, highly customizable desktop reading application built with [.NET 11](https://dotnet.microsoft.com/) and [Avalonia UI](https://github.com/AvaloniaUI/Avalonia). Designed for comfortable, hands-free reading, rapid comprehension, and effortless book management from either your desk or couch.

![Continuous scroll: a line of Pride and Prejudice gliding across the screen](docs/screenshots/scrolling.gif)

![The library: a bookshelf of covers with reading progress](docs/screenshots/library.png)

---

## 📸 A Quick Tour

| | |
| :---: | :---: |
| ![Continuous scroll mode](docs/screenshots/continuous-scroll.png) | ![Focus ruler mode with the Nord theme](docs/screenshots/focus-ruler-nord.png) |
| **Continuous Scroll**: the text glides past in a single line at your chosen speed, fading softly at the edges. | **Focus Ruler** (Nord theme): dims everything except the active line. |
| ![Speed reading with bold word starts in the Sepia theme](docs/screenshots/speed-reading-sepia.png) | ![RSVP mode with the optimal recognition point highlighted](docs/screenshots/rsvp-oled.png) |
| **Speed Reading** (Warm Sepia theme): bolds the start of each word to guide your eyes. | **RSVP** (OLED Black theme): one word at a time, with the focus letter fixed in place. |

Every setting is one click away in the collapsible **Settings & Controls** drawer (<kbd>S</kbd>):

![Settings and controls drawer](docs/screenshots/settings.png)

<sub>Screenshots show public-domain books and covers from [Standard Ebooks](https://standardebooks.org).</sub>

---

## 🌟 Key Features

### 📖 Multiple Reading Modes
- **Continuous Auto-Scroll:** High-performance typography rendering with smooth variable speed, bidirectional flow, and customizable edge fading.
- **Focus Ruler / Reading Mask:** Softly dims the upper and lower text canvas, isolating the active reading line with an adjustable focus aperture and guide rails to eliminate visual distractions (ideal for ADHD, dyslexia, and deep reading focus).
- **Bionic / Focus Reading:** Enhances reading speed and fixation by dynamically bolding the initial anchor letters of each word to guide saccadic eye movements.
- **RSVP (Rapid Serial Visual Presentation):** Spritz-style word-by-word streaming with an **Optimal Recognition Point (ORP)** focal highlight, eliminating eye movement fatigue and supporting speeds up to **2,000 WPM**.

### 📚 Multi-Format & Web Article Support
- **EPUB (`.epub`):** Chapter hierarchy, metadata parsing, and embedded cover art extraction.
- **PDF (`.pdf`):** High-fidelity text and Table of Contents extraction via [PdfPig](https://github.com/UglyToad/PdfPig), including cover page graphic extraction.
- **Web & Online Articles (`http://`, `https://`, `.html`, `.htm`):** Clean Readability-style web reader powered by [HtmlAgilityPack](https://github.com/zzzprojects/html-agility-pack) that strips ads, navbars, and noise, extracting clean headings and OpenGraph preview images.
- **Microsoft Word (`.docx`):** Document text parsing via [DocumentFormat.OpenXml](https://github.com/dotnet/Open-XML-SDK).
- **Markdown (`.md`):** Clean rendering with [Markdig](https://github.com/xoofx/markdig).
- **Plain Text (`.txt`):** Fast loading of any text file.

### 🖼️ Visual Bookshelf Library
- **Cover Art Extraction:** Automatically extracts and caches book covers for EPUB, PDF, and Web articles in `%APPDATA%\ConfigurableReader\Covers\`.
- **Organized Browsing:** Filter books by title or path, with instant sorting by **Recently Read**, **Title**, or **Progress %**.
- **Instant Resume:** Automatically remembers your exact reading position and progress for every document.

### 🎨 Themes & Typography Customization
- **Reading Themes:** Dark, Paper / Light, Warm Sepia, OLED Black, Solarized Dark, Nord and High Contrast, or pick any text and background colors (cycle themes with <kbd>T</kbd>).
- **Full Styling Freedom:** Custom text and background color pickers, font family selector, custom font sizes (including high-accessibility sizing), and edge fade gradient controls.
- **Zen Mode (<kbd>F11</kbd>, <kbd>Esc</kbd> to exit):** Distraction-free full-screen reading mode that hides toolbars and chrome for pure immersion.

### 📊 Reading Statistics & Live Analytics
- **Live WPM Estimate:** Real-time reading speed shown in the status bar (exact in RSVP mode; estimated from font size in scrolling modes).
- **Time Remaining:** Estimated time to finish the book at your current speed.

### 🧭 Navigation & Bookmarks
- **Table of Contents:** Live chapter tree for EPUB, PDF, and structured HTML articles.
- **Custom Bookmarks:** Save, label, and revisit specific passages with one click.
- **In-Book Search:** Full-text instant search with jump-to-result navigation.

### 🎮 Dual Input System (Keyboard + Gamepad)
- **Lean-Back Couch Reading:** Full native controller support for Xbox, PlayStation, Nintendo Switch, and standard HID gamepads via [HIDDevices](https://github.com/DevDecoder/HIDDevices).
- **Focus Detection:** Gamepad inputs are only processed when the reader window is focused to prevent accidental inputs while multitasking.
- **Live Mode Indicator:** Real-time status indicator (⌨️ / 🎮) in the status bar.
- **Drag & Drop:** Drag any supported file or web URL directly into the reader window.

### 🌐 Internationalization (i18n)
- Multilingual interface supporting **English (en-US)**, **Spanish (es-ES)**, and **Catalan (ca-ES)** with seamless runtime switching.

---

## ⌨️ Controls & Shortcuts

### Keyboard Controls

| Shortcut | Action |
| :--- | :--- |
| <kbd>Space</kbd> | Play / Pause reading |
| <kbd>←</kbd> / <kbd>→</kbd> | Set direction (Backward / Forward) |
| <kbd>↑</kbd> / <kbd>↓</kbd> | Adjust font size (Tap: 1pt, Double-tap: 10pt) |
| <kbd>Ctrl</kbd> + <kbd>Scroll</kbd> | Fine font size adjustment |
| <kbd>Scroll</kbd> | Scroll through text position |
| <kbd>R</kbd> | Reverse reading direction |
| <kbd>F</kbd> | Toggle edge fade effect |
| <kbd>S</kbd> | Toggle Settings drawer |
| <kbd>T</kbd> | Cycle through color themes |
| <kbd>M</kbd> | Cycle reading mode (Continuous Scroll ➔ Focus Ruler ➔ RSVP) |
| <kbd>K</kbd> | Open Keyboard Shortcut Manager (rebind any action) |
| <kbd>U</kbd> | Open Webpage / Article dialog |
| <kbd>F11</kbd> | Toggle Zen / Fullscreen mode |
| <kbd>Esc</kbd> | Exit Zen mode |
| <kbd>+</kbd> / <kbd>-</kbd> | Increase / Decrease scroll speed (or RSVP WPM) |
| <kbd>I</kbd> | Show About / Info dialog |

All keyboard shortcuts can be rebound with <kbd>K</kbd>. Speed Reading (bold word starts) is toggled in the Settings drawer (<kbd>S</kbd>).

### Gamepad Controls

| Button | Action |
| :--- | :--- |
| **A / B** | Play / Pause |
| **DPad Up / Down** | Adjust font size |
| **DPad Left / Right** | Set direction (Backward / Forward) |
| **X** | Reverse reading direction |
| **Y** | Toggle edge fade |
| **LB / RB (Bumpers)** | Adjust scroll speed |
| **LT / RT (Triggers)** | Rewind / Fast-forward (Hold to scroll, double-tap boost) |

> [!TIP]
> **Linux Gamepad Setup:**
> By default, Linux restricts access to raw HID device nodes (`/dev/hidraw*`) to root. The `.deb` package installs the needed udev rule for you. With the AppImage or the zip, install it once yourself:
> ```bash
> sudo cp packaging/linux/99-configurable-reader.rules /etc/udev/rules.d/
> sudo udevadm control --reload-rules && sudo udevadm trigger
> ```

---

## 📥 Installation

Download the latest release for your platform from the [Releases page](https://github.com/Atm0n/ConfigurableReader/releases/latest). Everything is self-contained, so no .NET installation is needed.

| Platform | Recommended download | How to install |
| :--- | :--- | :--- |
| Windows | `ConfigurableReader-Setup-<version>-x64.exe` | Run the installer. No administrator rights needed; it adds a Start menu entry. |
| Ubuntu / Debian | `configurablereader_<version>_amd64.deb` | `sudo apt install ./configurablereader_<version>_amd64.deb` (or double-click it). Adds a menu entry, the `configurablereader` command and gamepad permissions. |
| Any Linux | `ConfigurableReader-<version>-x86_64.AppImage` | `chmod +x` it and run it. Nothing to install. |
| macOS (Apple Silicon) | `ConfigurableReader-<version>-macOS-arm64.dmg` | Open it and drag **ConfigurableReader** to **Applications**. |
| macOS (Intel) | `ConfigurableReader-<version>-macOS-x64.dmg` | Open it and drag **ConfigurableReader** to **Applications**. |

Portable `.zip` builds for every platform are also attached to each release.

**Uninstalling:**
- **Windows:** *Settings → Apps → ConfigurableReader → Uninstall*. It asks whether to also delete your library, settings, covers and logs, for a completely clean removal.
- **Ubuntu / Debian:** `sudo apt purge configurablereader`, then `rm -rf ~/.config/ConfigurableReader` to also delete your data.
- **macOS:** drag **ConfigurableReader** from Applications to the Trash, then `rm -rf ~/.config/ConfigurableReader` to also delete your data.
- **AppImage / zip:** delete the file or folder, and `~/.config/ConfigurableReader` (Linux/macOS) or `%APPDATA%\ConfigurableReader` (Windows) for your data.

> [!NOTE]
> The builds are not code-signed.
> - **Windows:** SmartScreen may warn when you run the installer. Choose *More info → Run anyway*.
> - **macOS:** the first launch is blocked because the app isn't notarized by Apple. Open *System Settings → Privacy & Security* and click **Open Anyway**, or run once:
>   ```bash
>   xattr -dr com.apple.quarantine /Applications/ConfigurableReader.app
>   ```

---

## 🚀 Building from Source

### Prerequisites
- [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0)

### Building and Running
```bash
# Clone the repository
git clone https://github.com/Atm0n/ConfigurableReader.git
cd ConfigurableReader

# Run the test suite
dotnet test ConfigurableReader.slnx

# Launch the application
dotnet run --project src/ConfigurableReader
```

### Troubleshooting
Errors are logged to `%APPDATA%\ConfigurableReader\logs\app.log` (on Linux/macOS: `~/.config/ConfigurableReader/logs/app.log`). Please attach this file when reporting a bug.

---

## 💾 Your Data & Privacy

Everything is stored locally in one folder:

- **Windows:** `%APPDATA%\ConfigurableReader\`
- **Linux / macOS:** `~/.config/ConfigurableReader/`

| File / Folder | Contents |
| :--- | :--- |
| `settings.json` | Theme, font, speed, reading mode and key bindings |
| `bookrecords.json` | Your library, reading positions and bookmarks (saved on pause, when switching books and on exit) |
| `Covers/` | Cached cover images |
| `logs/app.log` | Error log |

To reset the app, close it and delete this folder. ConfigurableReader has no telemetry or accounts. The only network access is fetching web pages you open.

**Portable / custom location:** start the app with `--data-dir <folder>` (or set the `CONFIGURABLEREADER_DATA_DIR` environment variable) to keep all data somewhere else, such as next to the app on a USB drive.

---

## 🏗️ Architecture

```
ConfigurableReader/
├── src/
│   ├── ConfigurableReader.Core/          # Domain abstractions (IBookParser, IBookSource, BookmarkItem)
│   ├── Parsers/
│   │   ├── ConfigurableReader.Parsers.Epub/ # EPUB parsing & cover extraction (VersOne.Epub)
│   │   ├── ConfigurableReader.Parsers.Pdf/  # PDF text, TOC & cover extraction (PdfPig)
│   │   ├── ConfigurableReader.Parsers.Html/ # Web article extractor & HTML parser (HtmlAgilityPack)
│   │   ├── ConfigurableReader.Parsers.Docx/ # Word document parsing (DocumentFormat.OpenXml)
│   │   ├── ConfigurableReader.Parsers.Markdown/ # Markdown parsing (Markdig)
│   │   └── ConfigurableReader.Parsers.Txt/  # Plain text source
│   └── ConfigurableReader/              # Avalonia 12 UI Application
│       ├── Common/                      # AppPaths (data locations), constants, logging
│       ├── Models/                      # AppSettings, BookRecord, ReaderTheme
│       ├── Services/                    # ReaderService, ReaderController, CoverService, GamepadService
│       └── Views/                       # MainWindow (partial classes: Library, Input, Rendering, Bookmarks, Settings)
└── tests/
    └── ConfigurableReader.Tests/        # xUnit v3 tests using Shouldly, Moq & Microsoft.Testing.Platform
```

### Testing

The test suite runs on Windows, Linux and macOS in CI for every push and pull request to `developer` and `main`. It covers:

- **Parsers:** each format is tested against real files generated inside the tests (EPUB, PDF, DOCX, Markdown, HTML, TXT): text extraction, chapter order, table of contents positions and titles.
- **Reading engine:** sliding text buffer, end/start-of-book detection, position jumps and stale background loads, and search across internal chunk boundaries.
- **Persistence:** library and settings round-trips, recovery from corrupt files, and keeping your place when switching books.
- **Input:** keyboard bindings and gamepad state handling (debounce, quick taps, focus loss).

Tests never touch your real library: they redirect all app data to a temporary folder through `CONFIGURABLEREADER_DATA_DIR`.

---

## 📦 Dependencies

- [Avalonia UI](https://github.com/AvaloniaUI/Avalonia) (MIT)
- [HIDDevices](https://github.com/DevDecoder/HIDDevices) (Apache 2.0)
- [PdfPig](https://github.com/UglyToad/PdfPig) (MIT)
- [VersOne.Epub](https://github.com/versosoftware/versone.epub) (MIT)
- [HtmlAgilityPack](https://github.com/zzzprojects/html-agility-pack) (MIT)
- [DocumentFormat.OpenXml](https://github.com/dotnet/Open-XML-SDK) (MIT)
- [Markdig](https://github.com/xoofx/markdig) (BSD-2-Clause)
- [Shouldly](https://github.com/shouldly/shouldly) & [Moq](https://github.com/devlooped/moq) (tests only)

---

## 📄 License

This project is licensed under the **MIT License** - see the [LICENSE](LICENSE) file for details.
