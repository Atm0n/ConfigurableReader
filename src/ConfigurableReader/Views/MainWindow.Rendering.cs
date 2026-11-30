using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using ConfigurableReader.Common;
using ConfigurableReader.Core;
using ConfigurableReader.Services;
using System;

namespace ConfigurableReader.Views;

public partial class MainWindow
{
    private readonly TranslateTransform _textTranslateTransform = new();
    private TimeSpan _lastFrameTime = TimeSpan.Zero;
    private bool _isAnimationLoopRunning = false;
    private int _renderedBasePosition = -1;
    private string? _currentRenderedText;
    private TextLayout? _currentTextLayout;

    private double _rsvpRemainingDelayMs = 0;
    private RsvpWord? _currentRsvpWord;

    // Smoothing state for the scrolling ticker.
    // Signed scroll velocity in px/s (positive = forward). Eased toward the target speed so that
    // starting, speed changes and direction flips glide instead of snapping.
    private double _scrollVelocity = 0;
    // Exponentially smoothed frame delta: evens out timestamp jitter, which otherwise shows up as
    // uneven per-frame steps (visible judder) even at a steady frame rate.
    private double _smoothedDeltaTime = 0;
    private TimeSpan _lastUiSyncTime = TimeSpan.Zero;

    /// <summary>Time constant of the velocity easing; ~3x this is the time to reach full speed.</summary>
    private const double VelocityEaseSeconds = 0.18;
    private const double DeltaSmoothingFactor = 0.2;
    /// <summary>Progress UI (slider, percentage, stats) refresh interval while playing.</summary>
    private static readonly TimeSpan UiSyncInterval = TimeSpan.FromMilliseconds(100);

    private void InitializeRendering()
    {
        MainTextBlock.RenderTransform = _textTranslateTransform;

        // Keep the line vertically centred when the reading area resizes while paused
        // (settings drawer collapsing, window resize, Zen mode); otherwise only the
        // animation loop would reposition it.
        ReadingAreaCanvas.SizeChanged += (_, _) =>
        {
            if (_settings.ReadingMode != "RSVP") UpdateRenderTransform();
        };
    }

    public void StartAnimationLoop()
    {
        if (_isAnimationLoopRunning) return;
        _isAnimationLoopRunning = true;
        _lastFrameTime = TimeSpan.Zero;
        _smoothedDeltaTime = 0;
        _scrollVelocity = 0; // ease in from rest
        RequestAnimationFrame(OnAnimationFrame);
    }

    private void OnAnimationFrame(TimeSpan timestamp)
    {
        if (_readerService.IsPaused || string.IsNullOrEmpty(_readerService.BufferText))
        {
            StopAnimationLoop();
            return;
        }

        try
        {
            if (_lastFrameTime == TimeSpan.Zero)
            {
                _lastFrameTime = timestamp;
            }
            else
            {
                double rawDelta = (timestamp - _lastFrameTime).TotalSeconds;
                _lastFrameTime = timestamp;

                // Clamp delta to prevent huge jumps after OS hitch or tab switch
                rawDelta = Math.Clamp(rawDelta, 0.0, 0.1);
                _smoothedDeltaTime = _smoothedDeltaTime <= 0
                    ? rawDelta
                    : _smoothedDeltaTime + (rawDelta - _smoothedDeltaTime) * DeltaSmoothingFactor;
                double deltaTime = _smoothedDeltaTime;

                if (_settings.ReadingMode == "RSVP")
                {
                    OnRsvpAnimationFrame(deltaTime);
                }
                else
                {
                    double targetVelocity = SpeedSlider.Value * (_readerService.IsReversing ? -1 : 1);
                    double easing = 1 - Math.Exp(-deltaTime / VelocityEaseSeconds);
                    _scrollVelocity += (targetVelocity - _scrollVelocity) * easing;

                    UpdateDisplayedText(syncSlider: false);
                    _readerService.AdvanceSigned(_scrollVelocity * deltaTime, MapPixelsToPosition);
                    UpdateRenderTransform();
                }

                if (timestamp - _lastUiSyncTime >= UiSyncInterval)
                {
                    _lastUiSyncTime = timestamp;
                    SyncProgressUi();
                }
            }
        }
        catch (Exception ex)
        {
            Common.AppLog.Error("Error in OnAnimationFrame", ex);
        }

        if (!_readerService.IsPaused)
        {
            RequestAnimationFrame(OnAnimationFrame);
        }
        else
        {
            StopAnimationLoop();
        }
    }

    private void StopAnimationLoop()
    {
        _isAnimationLoopRunning = false;
        _lastFrameTime = TimeSpan.Zero;
        _lastUiSyncTime = TimeSpan.Zero;
        _scrollVelocity = 0;
        // Progress UI is throttled while playing; make sure it shows the exact final position.
        SyncProgressUi();
    }

    /// <summary>
    /// Updates the position slider, percentage and reading stats. Called at a throttled rate while
    /// playing: doing it every frame forces layout of the toolbar and allocates strings per frame,
    /// which causes GC pauses and dropped frames in the ticker.
    /// </summary>
    private void SyncProgressUi()
    {
        if (_readerService.TotalLength <= 0) return;
        using (_controller.SuppressCodeUpdates())
        {
            TextSlider.Value = _readerService.CurrentPosition;
        }
        UpdatePercentage();
    }

    private void OnRsvpAnimationFrame(double deltaTime)
    {
        _rsvpRemainingDelayMs -= deltaTime * 1000.0;

        if (_rsvpRemainingDelayMs <= 0)
        {
            AdvanceRsvpWord();
        }
    }

    private void AdvanceRsvpWord()
    {
        if (string.IsNullOrEmpty(_readerService.BufferText)) return;

        if (_readerService.IsReversing)
        {
            int currentStart = _currentRsvpWord?.StartPosition ?? _readerService.CurrentPosition;
            var prevWord = RsvpProcessor.FindPreviousWord(_readerService.BufferText, _readerService.BufferStartPosition, currentStart);
            if (prevWord == null)
            {
                _readerService.AdvanceToPosition(0);
                return;
            }

            _currentRsvpWord = prevWord;
            _readerService.AdvanceToPosition(_currentRsvpWord.StartPosition);
            DisplayRsvpWord(_currentRsvpWord);
            _rsvpRemainingDelayMs = RsvpProcessor.CalculateDelayMs(_settings.RsvpWpm, _currentRsvpWord.DelayMultiplier);
        }
        else
        {
            int nextTargetPos = _currentRsvpWord != null
                ? _currentRsvpWord.StartPosition + _currentRsvpWord.Length
                : _readerService.CurrentPosition;

            var nextWord = RsvpProcessor.FindWordAtOrAfter(_readerService.BufferText, _readerService.BufferStartPosition, nextTargetPos);
            if (nextWord == null)
            {
                _readerService.AdvanceToPosition(_readerService.TotalLength);
                return;
            }

            _currentRsvpWord = nextWord;
            _readerService.AdvanceToPosition(_currentRsvpWord.StartPosition);
            DisplayRsvpWord(_currentRsvpWord);
            _rsvpRemainingDelayMs = RsvpProcessor.CalculateDelayMs(_settings.RsvpWpm, _currentRsvpWord.DelayMultiplier);
        }

        using (_controller.SuppressCodeUpdates())
        {
            TextSlider.Value = _readerService.CurrentPosition;
        }
    }

    private void DisplayRsvpWord(RsvpWord word)
    {
        if (RsvpPrefixText == null || RsvpOrpText == null || RsvpSuffixText == null) return;
        RsvpPrefixText.Text = word.Prefix;
        RsvpOrpText.Text = word.OrpChar.ToString();
        RsvpSuffixText.Text = word.Suffix;
    }

    private (int newPos, double newOffset, bool eof) MapPixelsToPosition(int currentPos, double targetOffset)
    {
        // Check our own layout state, not MainTextBlock.Text: in Speed Reading mode the text is
        // supplied through Inlines and Text is null, which would freeze the ticker.
        if (_currentTextLayout == null || _currentRenderedText == null) return (currentPos, 0, false);

        int localIndex = Math.Clamp(currentPos - _renderedBasePosition, 0, _currentRenderedText?.Length ?? 0);

        var startRect = _currentTextLayout.HitTestTextPosition(localIndex);
        double absoluteTargetX = startRect.Left + targetOffset;

        var hit = _currentTextLayout.HitTestPoint(new Point(absoluteTargetX, 0));
        int newGlobalPos = _renderedBasePosition + hit.TextPosition;

        if (newGlobalPos >= _readerService.TotalLength) return (_readerService.TotalLength, 0, true);
        if (newGlobalPos < 0) return (0, 0, true);

        var newRect = _currentTextLayout.HitTestTextPosition(hit.TextPosition);
        double newSubOffset = absoluteTargetX - newRect.Left;

        return (newGlobalPos, newSubOffset, false);
    }

    private void UpdateRenderTransform()
    {
        if (_currentTextLayout == null || string.IsNullOrEmpty(_readerService.BufferText) || _currentRenderedText == null) return;

        int localIndex = Math.Clamp(_readerService.CurrentPosition - _renderedBasePosition, 0, _currentRenderedText?.Length ?? 0);
        var rect = _currentTextLayout.HitTestTextPosition(localIndex);

        _textTranslateTransform.X = -(rect.Left - _readerService.CurrentOffsetX);

        if (ReadingAreaCanvas.Bounds.Height > 0)
        {
            double stableHeight = MainTextBlock.FontSize * AppConstants.VerticalCenteringMultiplier;
            if (MainTextBlock.Height != stableHeight) MainTextBlock.Height = stableHeight;
            double top = (ReadingAreaCanvas.Bounds.Height - stableHeight) / 2;
            Canvas.SetTop(MainTextBlock, top);
        }
    }

    private void UpdateDisplayedText(bool syncSlider = true)
    {
        if (string.IsNullOrEmpty(_readerService.BufferText)) return;

        // Ensure current position is within the buffer before attempting to render
        if (_readerService.CurrentPosition < _readerService.BufferStartPosition ||
            _readerService.CurrentPosition >= _readerService.BufferStartPosition + _readerService.BufferText.Length)
        {
            return;
        }

        if (_settings.ReadingMode == "RSVP")
        {
            _currentRsvpWord = RsvpProcessor.FindWordAtOrAfter(_readerService.BufferText, _readerService.BufferStartPosition, _readerService.CurrentPosition);
            if (_currentRsvpWord != null)
            {
                DisplayRsvpWord(_currentRsvpWord);
                _rsvpRemainingDelayMs = RsvpProcessor.CalculateDelayMs(_settings.RsvpWpm, _currentRsvpWord.DelayMultiplier);
            }
            else
            {
                if (RsvpPrefixText != null) RsvpPrefixText.Text = string.Empty;
                if (RsvpOrpText != null) RsvpOrpText.Text = string.Empty;
                if (RsvpSuffixText != null) RsvpSuffixText.Text = string.Empty;
            }

            using (_controller.SuppressCodeUpdates())
            {
                TextSlider.Value = _readerService.CurrentPosition;
            }
            return;
        }

        const int safeZone = 2000;
        bool isForcedRefresh = _renderedBasePosition == -1;
        // Reading backwards, MapPixelsToPosition can't return a position before the rendered window
        // (hit-testing clamps to its first character), so "<" alone would never fire: re-render as
        // soon as the position reaches the window start while earlier text exists.
        bool needsUpdate = isForcedRefresh ||
                           _readerService.CurrentPosition < _renderedBasePosition ||
                           (_readerService.CurrentPosition <= _renderedBasePosition &&
                            _renderedBasePosition > _readerService.BufferStartPosition) ||
                           _readerService.CurrentPosition > _renderedBasePosition + AppConstants.MaxBufferLength - safeZone;

        if (needsUpdate)
        {
            // _renderedBasePosition must be relative to the buffer for substring to work,
            // OR we map absolute to relative. Let's keep _renderedBasePosition as absolute.
            _renderedBasePosition = Math.Max(_readerService.BufferStartPosition, _readerService.CurrentPosition - safeZone);

            int relativeBase = _renderedBasePosition - _readerService.BufferStartPosition;
            int length = Math.Min(AppConstants.MaxBufferLength, _readerService.BufferText.Length - relativeBase);

            if (length > 0)
            {
                string newText = _readerService.BufferText.Substring(relativeBase, length);

                if (isForcedRefresh || _currentRenderedText != newText)
                {
                    _currentRenderedText = newText;

                    if (_settings.SpeedReadingMode)
                    {
                        MainTextBlock.Text = null;
                        if (MainTextBlock.Inlines != null)
                        {
                            MainTextBlock.Inlines.Clear();
                            var segments = ConfigurableReader.Core.SpeedReadingProcessor.ProcessText(newText, _settings.SpeedReadingBoldRatio);
                            foreach (var seg in segments)
                            {
                                MainTextBlock.Inlines.Add(new Avalonia.Controls.Documents.Run(seg.Text)
                                {
                                    FontWeight = seg.IsBold ? FontWeight.Bold : FontWeight.Normal
                                });
                            }
                        }

                        var typeface = new Typeface(MainTextBlock.FontFamily, MainTextBlock.FontStyle, MainTextBlock.FontWeight);
                        var boldTypeface = new Typeface(MainTextBlock.FontFamily, MainTextBlock.FontStyle, FontWeight.Bold);

                        var overrides = new System.Collections.Generic.List<global::Avalonia.Utilities.ValueSpan<TextRunProperties>>();
                        var boldProperties = new GenericTextRunProperties(boldTypeface, MainTextBlock.FontSize, null, MainTextBlock.Foreground);

                        var boldSpans = ConfigurableReader.Core.SpeedReadingProcessor.GetBoldSpans(newText, _settings.SpeedReadingBoldRatio);
                        foreach (var (spanIndex, spanLength) in boldSpans)
                        {
                            overrides.Add(new global::Avalonia.Utilities.ValueSpan<TextRunProperties>(spanIndex, spanLength, boldProperties));
                        }

                        _currentTextLayout = new TextLayout(
                            newText,
                            typeface,
                            MainTextBlock.FontSize,
                            MainTextBlock.Foreground,
                            textStyleOverrides: overrides);
                    }
                    else
                    {
                        if (MainTextBlock.Inlines != null) MainTextBlock.Inlines.Clear();
                        MainTextBlock.Text = newText;

                        var typeface = new Typeface(MainTextBlock.FontFamily, MainTextBlock.FontStyle, MainTextBlock.FontWeight);
                        _currentTextLayout = new TextLayout(
                            newText,
                            typeface,
                            MainTextBlock.FontSize,
                            MainTextBlock.Foreground);
                    }
                }
            }
        }

        if (!syncSlider) return;
        using (_controller.SuppressCodeUpdates())
        {
            TextSlider.Value = _readerService.CurrentPosition;
        }
    }


    private void UpdatePercentage()
    {
        if (_readerService.TotalLength > 0)
        {
            double percentage = (double)_readerService.CurrentPosition / _readerService.TotalLength * 100;
            PercentageText.Text = $"{percentage:F1}%";
            UpdateReadingStats();
        }
    }

    private void UpdateReadingStats()
    {
        if (_readerService.TotalLength <= 0 || ReadingStatsText == null) return;

        // Standard typographic convention: 5 characters per word.
        const double charsPerWord = 5.0;
        double wpm;
        if (_settings.ReadingMode == "RSVP")
        {
            wpm = _settings.RsvpWpm;
        }
        else
        {
            // Average character width for proportional Latin fonts is approx 0.55 * fontSize.
            double fontSize = MainTextBlock.FontSize > 0 ? MainTextBlock.FontSize : 48;
            double charsPerSecond = SpeedSlider.Value / Math.Max(1.0, fontSize * 0.55);
            wpm = charsPerSecond * 60.0 / charsPerWord;
        }

        int remainingChars = Math.Max(0, _readerService.TotalLength - _readerService.CurrentPosition);
        string wpmText = wpm.ToString("F0", System.Globalization.CultureInfo.CurrentCulture);
        if (wpm > 0 && remainingChars > 0)
        {
            int totalMinutes = (int)Math.Ceiling(remainingChars / charsPerWord / wpm);
            string timeEst = totalMinutes >= 60
                ? string.Format(LocalizationService.GetString("DurationHoursMinutes"), totalMinutes / 60, totalMinutes % 60)
                : string.Format(LocalizationService.GetString("DurationMinutes"), totalMinutes);

            ReadingStatsText.Text = string.Format(LocalizationService.GetString("ReadingStatsWpmTimeLeft"), wpmText, timeEst);
        }
        else
        {
            ReadingStatsText.Text = string.Format(LocalizationService.GetString("ReadingStatsWpm"), wpmText);
        }
    }

    private void UpdateEdgeFading(bool enable)
    {
        ReadingAreaCanvas.OpacityMask = enable ? (IBrush)Resources["EdgeFadeMask"]! : null;
    }

    private void AdjustFontSize(int delta)
    {
        double newSize = MainTextBlock.FontSize + delta;
        double clampedSize = Math.Clamp(newSize, AppConstants.MinFontSize, AppConstants.MaxFontSize);
        UpdateFontSize(clampedSize);
        FontSizeNumeric.Value = (decimal)clampedSize;

        _renderedBasePosition = -1;
        UpdateDisplayedText();
        if (_settings.ReadingMode != "RSVP")
        {
            UpdateRenderTransform();
        }
    }
}
