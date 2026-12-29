using System.ComponentModel;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Magnifier.App.Localization;
using Magnifier.Core;
using Magnifier.Infrastructure;

namespace Magnifier.App;

// Composition root: windows below this boundary consume Core contracts only.
public partial class MainWindow : Window
{
    private readonly IScreenCapture _capture;
    private readonly IWindowEnvironment _windows;
    private readonly IPointerInput _pointer;
    private readonly ILivePointerRelay _relay;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(33) };
    private SelectionOverlayWindow? _frame;
    private SelectionPreviewWindow? _lens;
    private ScreenRegion? _region;
    private bool _capturing, _returning, _shuttingDown, _closed;
    private bool _selecting, _openingLens, _lensHidden;
    private int _captureVersion, _sessionVersion;
    private TaskCompletionSource? _captureFinished;
    private LensLayout? _layout;
    private MagnifierSettings _settings;

    public MainWindow() : this(new WindowsScreenCapture(), new WindowsWindowEnvironment(),
        new WindowsPointerInput(), new WindowsLivePointerRelay(), MagnifierSettingsStore.Load())
    {
        InitializePointerTiming(PointerTimingStore.Load());
    }

    internal MainWindow(IScreenCapture capture, IWindowEnvironment windows, IPointerInput pointer,
        ILivePointerRelay relay, MagnifierSettings settings, TimeProvider? clock = null)
    {
        _capture = capture;
        _windows = windows;
        _pointer = pointer;
        _relay = relay;
        _indicatorLifetime = new SourceIndicatorLifetime(clock ?? TimeProvider.System);
        InitializeComponent();
        _settings = settings;
        MagnifierTheme.Apply(_settings.Theme);
        Loc.Instance.SetLanguage(_settings.Language);
        _layout = LensLayoutStore.Load();
        _timer.Tick += CaptureTick;
        _indicatorTimer.Tick += (_, _) => UpdateIndicatorExpiry();
        Closing += MainClosing;
        SourceInitialized += (_, _) => HwndSource.FromHwnd(new WindowInteropHelper(this).Handle)?.AddHook(WindowMessage);
    }

    private async void SelectRegionButton_OnClick(object sender, RoutedEventArgs e) => await SelectRegionAsync();

    private async Task SelectRegionAsync()
    {
        if (_selecting || _openingLens || _returning || _shuttingDown) return;
        var version = ++_sessionVersion;
        _selecting = true;
        SelectRegionButton.IsEnabled = false;
        var savedLayout = _layout;
        try
        {
            _timer.Stop();
            HideSourceIndicator();
            if (_lens is not null) await _lens.StopAsync(Loc.Instance["MainWindow_Reason_SelectingRegion"]);
            else await _relay.StopAsync(Loc.Instance["MainWindow_Reason_SelectingRegion"]);
            if (version != _sessionVersion || _returning || _shuttingDown) return;
            EnsureWindows();
            _editingSource = false;
            _lens!.SetSourceEditing(false);
            await _lens.SetInputSuspendedAsync(false, Loc.Instance["MainWindow_Reason_NewRegionResumeHold"]);
            if (version != _sessionVersion || _returning || _shuttingDown) return;
            _lens!.Hide();
            _frame!.SetEditingEnabled(true);
            _frame.SetSelectionMode(true);
            _frame!.ShowEditor();
            var work = _windows.GetWindowWorkArea(new WindowInteropHelper(this).Handle);
            var source = _settings.RememberLayout ? savedLayout?.Source : null;
            if (source is null || !_windows.IsRegionVisible(source.Value))
            {
                var requested = new ScreenRegion(work.X + (work.Width - _settings.DefaultSourceWidth) / 2,
                    work.Y + (work.Height - _settings.DefaultSourceHeight) / 2,
                    _settings.DefaultSourceWidth, _settings.DefaultSourceHeight);
                source = ScreenRegionSizing.Fit(requested, work);
            }
            _frame.ApplySizing(source.Value.Width, source.Value.Height,
                _settings.RememberLayout ? savedLayout?.LockedAspectRatio : null);
            _frame.SetRegion(source.Value);
            _region = _frame.Region;
            _captureVersion++;
            Hide();
            SelectionStatusText.Text = Loc.Instance["MainWindow_Status_AdjustBorder"];
        }
        catch (Exception ex)
        {
            if (version != _sessionVersion) return;
            await ReturnToScreenAsync();
            SelectionStatusText.Text = string.Format(Loc.Instance["MainWindow_Status_SelectFailed_Format"], ex.Message);
        }
        finally { SelectRegionButton.IsEnabled = true; }
    }

    private async Task OpenSelectedRegionAsync()
    {
        if (!_selecting || _openingLens || _returning || _shuttingDown || _frame is null || _lens is null) return;
        var version = _sessionVersion;
        var savedLayout = _layout;
        _selecting = false;
        _openingLens = true;
        _frame.SetSelectionMode(false);
        try
        {
            var selectedRegion = _frame.Region;
            var work = _windows.GetWindowWorkArea(_frame.WindowHandle);
            _frame.Hide();
            _lens.Show();
            _lensHidden = false;
            _collapsedLens?.Hide();
            if (_settings.RememberLayout && savedLayout is { } layout && _windows.IsRegionVisible(layout.Lens))
                _windows.PlaceWindow(_lens.WindowHandle, layout.Lens);
            else
            {
                var dpi = VisualTreeHelper.GetDpi(_lens);
                var preferred = new ScreenRegion(work.X + work.Width / 3, work.Y + work.Height / 3,
                    Math.Min(800, work.Width * 2 / 3), Math.Min(640, work.Height - 60));
                _windows.PlaceWindow(_lens.WindowHandle, LensPlacement.Opening(work, selectedRegion, preferred,
                    (int)Math.Ceiling(_lens.MinWidth * dpi.DpiScaleX), (int)Math.Ceiling(_lens.MinHeight * dpi.DpiScaleY)));
            }
            _lens.SetZoom(_settings.RememberLayout ? savedLayout?.Zoom ?? _settings.DefaultZoom : _settings.DefaultZoom);
            // The confirmed source stays exactly where the user placed it.
            await ChangeSourceAsync(selectedRegion);
            if (version != _sessionVersion || _returning || _shuttingDown) return;
            ApplySourceIndicatorPolicy();
            await _lens.RefreshGeometryAsync();
            if (version != _sessionVersion || _returning || _shuttingDown) return;
            if (_captureFinished is { } pending) await pending.Task;
            if (version != _sessionVersion || _returning || _shuttingDown) return;
            await CaptureOnceAsync();
            if (version != _sessionVersion || _returning || _shuttingDown) return;
            await _lens.StartInputAsync();
            if (version == _sessionVersion && !_returning && !_shuttingDown) _timer.Start();
        }
        catch (Exception ex)
        {
            if (version != _sessionVersion) return;
            await ReturnToScreenAsync();
            SelectionStatusText.Text = string.Format(Loc.Instance["MainWindow_Status_ZoomFailed_Format"], RelayText.Describe(ex));
        }
        finally
        {
            if (version == _sessionVersion)
            {
                _openingLens = false;
                RememberLayout();
            }
        }
    }

    private void EnsureWindows()
    {
        if (_frame is not null && _lens is not null) return;
        // Hiding an owner also hides its owned windows. These two windows must stay
        // visible while the entry window is hidden; their lifetime is managed below.
        _frame = new SelectionOverlayWindow(_capture, _windows, _settings.HideAppWindowsFromScreenCapture);
        _lens = new SelectionPreviewWindow(_relay, _capture, _windows, _pointer, _settings.HideAppWindowsFromScreenCapture);
        _lens.SetToolbarPlacement(_settings.ToolbarPlacement);
        _lens.SetDisplayMode(_settings.LensDisplayMode);
        _indicator = new SourceIndicatorWindow(_capture, _windows, _settings.HideAppWindowsFromScreenCapture);
        CreateCollapsedLensOverlay();
        _frame.RegionChanged += region =>
        {
            if (_returning || _shuttingDown || _frame.IsVisible != true) return;
            if (_selecting)
            {
                _region = region;
                _captureVersion++;
                return;
            }
            // 재편집의 초안은 편집창만 소유한다. 완료 전 캡처 원본을 바꾸지 않는다.
        };
        _frame.AdjustmentStarted += async () =>
        {
            if (_selecting || _returning || _shuttingDown) return;
            try { await _lens.PauseAsync(Loc.Instance["MainWindow_Reason_AdjustSource"]); }
            catch (Exception ex) { SelectionStatusText.Text = RelayText.Describe(ex); }
        };
        _frame.RegionConfirmed += async () =>
        {
            if (_editingSource) await CompleteSourceEditingAsync();
            else await OpenSelectedRegionAsync();
        };
        _frame.ReturnRequested += async () => await ReturnToScreenAsync();
        _frame.RegionSettingsRequested += async () => await ShowRegionSettingsAsync(_frame);
        _frame.AppSettingsRequested += async () => await ShowAppSettingsAsync(_frame);
        _lens.ReturnRequested += async () => await ReturnToScreenAsync();
        _lens.RegionSettingsRequested += async () => await ShowRegionSettingsAsync(_lens);
        _lens.AppSettingsRequested += async () => await ShowAppSettingsAsync(_lens);
        _lens.SourceEditRequested += async () => await BeginSourceEditingAsync();
        _lens.LensHideRequested += async anchor => await HideLensAsync(anchor);
        _lens.GeometryInvalidated += () => _captureVersion++;
        _lens.EditingAllowedChanged += _ => UpdateSourceEditorEnabled();
        _lens.InputStatusChanged += text => SelectionStatusText.Text = text;
        _lens.PlacementChanged += RememberLayout;
        _frame.Closing += PreventSecondaryClose;
        _lens.Closing += PreventSecondaryClose;
    }

    private void PreventSecondaryClose(object? sender, CancelEventArgs e)
    {
        if (_shuttingDown) return;
        e.Cancel = true;
        _ = ReturnToScreenAsync();
    }

    private async Task ChangeSourceAsync(ScreenRegion region)
    {
        if (_lens is null || _frame is null) return;
        if (_region != region) { _region = region; _captureVersion++; }
        await _lens.SetSourceAsync(region, _frame.WindowHandle);
        RememberLayout();
    }

    private async void CaptureTick(object? sender, EventArgs e) => await CaptureOnceAsync();

    private async Task CaptureOnceAsync()
    {
        if (_capturing || _region is not { } region || _lens?.IsVisible != true || _returning || _editingSource || _modalOpen) return;
        var version = _captureVersion;
        _capturing = true;
        var finished = _captureFinished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            if (!_windows.IsRegionVisible(region)) throw new InvalidOperationException(Loc.Instance["MainWindow_Error_RegionOffscreen"]);
            var frame = await Task.Run(() => _capture.Capture(region));
            if (version != _captureVersion || _returning || _lens?.IsVisible != true) return;
            _lens.UpdateCapture(frame, true);
        }
        catch (Exception ex)
        {
            if (version == _captureVersion && !_returning && _lens is not null)
                await _lens.ShowCaptureFailureAsync(region, ex.Message);
        }
        finally { _capturing = false; _captureFinished = null; finished.TrySetResult(); }
    }

    private void RememberLayout()
    {
        if (_selecting || _openingLens || _editingSource || _lens?.IsVisible != true) return;
        if (_region is not { } region || _lens?.WindowHandle is not { } handle || handle == 0) return;
        _layout = new(region, _windows.GetWindowBounds(handle), _lens.Zoom, _frame?.LockedAspectRatio);
    }

    private async Task<bool> ReturnToScreenAsync()
    {
        if (_returning || _shuttingDown) return false;
        _returning = true;
        _sessionVersion++;
        _timer.Stop();
        HideSourceIndicator();
        _captureVersion++;
        try
        {
            // Release -> disable -> hide both -> restore entry. A new open requests input anew.
            if (_lens is not null) await _lens.StopAsync(Loc.Instance["MainWindow_Status_Idle"], closing: true);
            else await _relay.StopAsync(Loc.Instance["MainWindow_Status_Idle"]);
            RememberLayout();
            _selecting = false;
            _openingLens = false;
            _lensHidden = false;
            _editingSource = false;
            _lens?.SetSourceEditing(false);
            _frame?.Hide();
            _lens?.Hide();
            _collapsedLens?.Hide();
            Show();
            Activate();
            SelectionStatusText.Text = Loc.Instance["MainWindow_Status_Returned"];
            if (_layout is not null && !LensLayoutStore.Save(_layout))
                SelectionStatusText.Text += Loc.Instance["MainWindow_Status_LayoutSessionOnlySuffix"];
            return true;
        }
        catch (Exception ex) { Show(); SelectionStatusText.Text = string.Format(Loc.Instance["MainWindow_Status_ReturnFailed_Format"], RelayText.Describe(ex)); return false; }
        finally { _returning = false; }
    }

    // A second launch asks the existing instance to use this same release-first return path.
    // It intentionally does not reopen interaction from a hidden lens.
    internal Task<bool> RestoreForActivationAsync() => ReturnToScreenAsync();

    private nint WindowMessage(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        if (msg == 0x007E) Dispatcher.BeginInvoke(async () =>
        {
            if (!await ReturnToScreenAsync()) return;
            var handle = new WindowInteropHelper(this).Handle;
            var work = _windows.GetWindowWorkArea(handle);
            var bounds = _windows.GetWindowBounds(handle);
            var width = Math.Min(bounds.Width, work.Width);
            var height = Math.Min(bounds.Height, work.Height);
            _windows.PlaceWindow(handle, new ScreenRegion(
                Math.Clamp(bounds.X, work.X, work.X + work.Width - width),
                Math.Clamp(bounds.Y, work.Y, work.Y + work.Height - height), width, height));
            SelectionStatusText.Text = Loc.Instance["MainWindow_Status_ScreenChanged"];
        });
        return 0;
    }

    private async void MainClosing(object? sender, CancelEventArgs e)
    {
        if (_closed) return;
        e.Cancel = true;
        if (_shuttingDown) return;
        await ReturnToScreenAsync();
        _shuttingDown = true;
        try
        {
            await _relay.DisposeAsync();
            _frame?.Close();
            _lens?.Close();
            _indicator?.Close();
            _collapsedLens?.Close();
            _timingWindow?.Close();
            _closed = true;
            Close();
        }
        catch (Exception ex)
        {
            _shuttingDown = false;
            Show();
            SelectionStatusText.Text = string.Format(Loc.Instance["MainWindow_Status_CloseNeedsRelease_Format"], RelayText.Describe(ex));
        }
    }
}
