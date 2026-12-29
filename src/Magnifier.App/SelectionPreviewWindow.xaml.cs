using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Magnifier.App.Localization;
using Magnifier.Core;

namespace Magnifier.App;

public partial class SelectionPreviewWindow : Window
{
    private readonly ILivePointerRelay _relay;
    private readonly IScreenCapture _screenCapture;
    private readonly IWindowEnvironment _windows;
    private readonly PointerInputSession _inputSession;
    private readonly DispatcherTimer _statusTimer;
    private ScreenRegion? _currentRegion;
    private nint _frameHandle;
    private WriteableBitmap? _bitmap;
    private RelayStatus? _relayStatus;
    private RelayStatus? _pendingRelayStatus;
    private bool _captureExcluded, _closed, _isMoving, _captureStopPending, _hideFromScreenCapture;
    private int _sourceRevision, _inputRequestRevision;
    private string? _captureFailureReason;
    private bool _editingAllowed = true;
    private bool _externalInteractionLocked;

    public SelectionPreviewWindow(ILivePointerRelay relay, IScreenCapture capture,
        IWindowEnvironment windows, IPointerInput pointer, bool hideFromScreenCapture = false)
    {
        _relay = relay;
        _screenCapture = capture;
        _windows = windows;
        _hideFromScreenCapture = hideFromScreenCapture;
        _inputSession = new PointerInputSession(pointer);
        InitializeComponent();
        _statusTimer = new DispatcherTimer(DispatcherPriority.Input)
        {
            Interval = TimeSpan.FromMilliseconds(16)
        };
        _statusTimer.Tick += (_, _) => ApplyPendingRelayStatus();
        _statusTimer.Start();
        _relay.StatusChanged += Relay_OnStatusChanged;
        Loaded += (_, _) => QueueGeometryUpdate();
        LocationChanged += (_, _) => { if (IsLoaded && !_sizing) QueueGeometryUpdate(); };
        SizeChanged += (_, _) => QueueGeometryUpdate();
        // A hidden lens ends its session, so reopening it does not flash the previous halt notice.
        IsVisibleChanged += (_, _) => { if (!IsVisible) _inputSessionStarted = false; };
        InitializeResizeControls();
        UpdateControls();
        CountdownText.Text = string.Format(Loc.Instance["Lens_Countdown_Format"], _countdownSeconds);
        Loc.Instance.PropertyChanged += (_, _) => ApplyLanguageDependentDynamicContent();
    }

    // Loc-bound XAML bindings refresh on their own; these overwrite Content/ToolTip
    // programmatically (narrow toolbar labels, on/off tooltips) and must be redriven by hand.
    private void ApplyLanguageDependentDynamicContent()
    {
        if (!IsInitialized) return;
        SetNormalToolbarNarrow(_normalToolbarNarrow, force: true);
        ApplyResizeModeUi();
        UpdateResizeThumbLocalization();
        UpdateInputHaltText();
    }

    public event Action? ReturnRequested;
    public event Action<bool>? EditingAllowedChanged;
    public event Action<string>? InputStatusChanged;
    public event Action? PlacementChanged;
    public event Action? RegionSettingsRequested;
    public event Action? AppSettingsRequested;
    public event Action? SourceEditRequested;
    public event Action<ScreenPoint>? LensHideRequested;
    public event Action? GeometryInvalidated;
    public nint WindowHandle { get; private set; }
    public ScreenRegion? CurrentRegion => _currentRegion;
    public double Zoom { get; private set; } = 2;

    public bool IsInteractionLocked => _externalInteractionLocked || _relayStatus is { IsPressed: true } or { WaitingForRelease: true };

    public void SetCaptureExclusion(bool excludeFromCapture)
    {
        _hideFromScreenCapture = excludeFromCapture;
        if (WindowHandle == nint.Zero) return;
        try
        {
            _screenCapture.SetWindowCaptureExclusion(WindowHandle, excludeFromCapture);
            _captureExcluded = excludeFromCapture;
        }
        catch (Exception exception)
        {
            PublishInputStatus(string.Format(Loc.Instance["Lens_CaptureExclusionFailed_Format"], RelayText.Describe(exception)));
        }
    }

    public async Task SetSourceAsync(ScreenRegion source, nint frameHandle)
    {
        if (_currentRegion == source && _frameHandle == frameHandle) return;
        var revision = ++_sourceRevision;
        await PauseAsync(Loc.Instance["Lens_Reason_SourceChanging"]);
        if (_closed || revision != _sourceRevision) return;
        _frameHandle = frameHandle;
        _currentRegion = source;
        _captureFailureReason = null;
        ClearPoints();
        _bitmap = null;
        CapturedImage.Source = null;
        ClearSelfCover();
        EmptyImageText.Visibility = Visibility.Visible;
        EmptyImageText.Text = Loc.Instance["Lens_WaitingForSource"];
        UpdateBoundsText(source);
        RequestViewportCentering();
        ResizeLens();
        await Dispatcher.Yield(DispatcherPriority.Loaded);
        await ConfigureGeometryAsync();
        UpdateControls();
    }

    public void UpdateCapture(CapturedFrame frame, bool isLivePreview)
    {
        if (_closed || _captureStopPending ||
            (_currentRegion is null && _relayStatus is { IsPressed: true })) return;
        // 이미지 표시가 먼저 있어야 WPF Image의 실제 크기를 측정할 수 있다.
        // 좌표 대기는 표시를 막지 않고, relay의 새 프레임 인정만 보류한다.
        if (_currentRegion is null)
        {
            _currentRegion = frame.Region;
            UpdateBoundsText(frame.Region);
            RequestViewportCentering();
            ResizeLens();
            QueueGeometryUpdate();
        }
        if (_currentRegion != frame.Region) return;
        _captureFailureReason = null;
        if (_bitmap is null || _bitmap.PixelWidth != frame.Region.Width || _bitmap.PixelHeight != frame.Region.Height)
        {
            // BitBlt의 BI_RGB 32비트 출력은 BGRX다. Bgr32로 표시하면 매 프레임
            // 알파 채널을 따로 채울 필요가 없어 장시간 캡처의 CPU 부하를 줄인다.
            _bitmap = new WriteableBitmap(frame.Region.Width, frame.Region.Height, 96, 96, PixelFormats.Bgr32, null);
            CapturedImage.Source = _bitmap;
            QueueGeometryUpdate();
        }
        var pixels = MemoryMarshal.TryGetArray(frame.Bgra32Pixels, out ArraySegment<byte> buffer)
            ? buffer : new ArraySegment<byte>(frame.Bgra32Pixels.ToArray());
        _bitmap.WritePixels(new Int32Rect(0, 0, frame.Region.Width, frame.Region.Height),
            pixels.Array!, frame.Stride, pixels.Offset);
        UpdateSelfCover(frame.Region);
        EmptyImageText.Visibility = Visibility.Collapsed;
        if (!_geometryPending) _relay.RefreshFrame();
        CaptureStatusText.Text = isLivePreview
            ? Loc.Instance["Lens_CaptureStatus_Live"]
            : Loc.Instance["Lens_CaptureStatus_Passive"];
        UpdateControls();
        if (_pendingStart.TakeOnFrame()) _ = StartPendingInputAsync();
    }

    /// <param name="closing">The lens is about to hide: do not flash the halt notice on the way out.</param>
    public async Task StopAsync(string reason, bool closing = false)
    {
        var sessionStarted = _inputSessionStarted;
        if (closing) _inputSessionStarted = false;
        _inputRequestRevision++;
        _pendingStart.Cancel();
        _resumeAfterAuxiliary = false;
        CancelStraightStroke();
        Exception? auxiliaryFailure = null;
        try { _inputSession.SetInputEnabled(false); }
        catch (Exception exception) { auxiliaryFailure = exception; reason += string.Format(Loc.Instance["Lens_Reason_AuxiliaryReleaseFailed_Format"], RelayText.Describe(exception)); }
        SetPreviewInputToggle(false);
        try { await _relay.StopAsync(reason); }
        catch (Exception exception)
        {
            _inputSessionStarted = sessionStarted;
            PublishInputStatus(string.Format(Loc.Instance["Lens_Reason_StopFailed_Format"], RelayText.Describe(exception)));
            throw;
        }
        _handToolEnabled = false;
        EndPan();
        _isMoving = _moveReady = _isResizing = _resizeReady = false;
        ++_resizeRevision;
        if (Mouse.Captured is Thumb thumb &&
            (thumb == TitleThumb || thumb == CompactMoveThumb || ResizeLayer.Children.Contains(thumb))) thumb.CancelDrag();
        ApplyPanModeUi();
        await ApplyInputSuspensionAsync(reason);
        UpdateControls();
        if (auxiliaryFailure is not null) throw new InvalidOperationException(reason, auxiliaryFailure);
    }

    public async Task PauseAsync(string reason)
    {
        try { await _relay.PauseAsync(reason); }
        catch (Exception exception) { PublishInputStatus(string.Format(Loc.Instance["Lens_Reason_PauseFailed_Format"], RelayText.Describe(exception))); throw; }
    }

    public async Task SetInputSuspendedAsync(bool suspended, string reason)
    {
        _externalInputSuspended = suspended;
        await ApplyInputSuspensionAsync(reason);
    }

    public void SetInteractionLocked(bool locked)
    {
        if (_externalInteractionLocked == locked) return;
        _externalInteractionLocked = locked;
        UpdateControls();
    }

    public void SetToolbarPlacement(ToolbarPlacement placement)
    {
        var top = placement == ToolbarPlacement.Top;
        TopToolbarRow.Height = top ? GridLength.Auto : new GridLength(0);
        BottomToolbarRow.Height = top ? new GridLength(0) : GridLength.Auto;
        Grid.SetRow(Toolbar, top ? 1 : 4);
        QueueGeometryUpdate();
    }

    public async Task ShowCaptureFailureAsync(ScreenRegion region, string reason)
    {
        if (_currentRegion is null && _captureFailureReason == reason) return;
        _captureFailureReason = reason;
        _currentRegion = null;
        _bitmap = null;
        CapturedImage.Source = null;
        ClearSelfCover();
        ClearPoints();
        EmptyImageText.Text = string.Format(Loc.Instance["Lens_CaptureFailed_Format"], reason);
        EmptyImageText.Visibility = Visibility.Visible;
        UpdateBoundsText(region);
        CaptureStatusText.Text = Loc.Instance["Lens_CaptureStatus_Retrying"];
        UpdateControls();
        _captureStopPending = true;
        try { await PauseAsync(string.Format(Loc.Instance["Lens_Reason_CaptureFailurePause_Format"], reason)); }
        catch { /* A release failure cancels the pending request in the relay. */ }
        finally { _captureStopPending = false; }
    }

    private async void Return_OnClick(object sender, RoutedEventArgs e)
    {
        await ReturnToOriginalScreenAsync();
    }

    private async void CloseLens_OnClick(object sender, RoutedEventArgs e)
    {
        await ReturnToOriginalScreenAsync();
        e.Handled = true;
    }

    private async Task ReturnToOriginalScreenAsync()
    {
        try
        {
            await StopAsync(Loc.Instance["Lens_Reason_ReturnRelease"], closing: true);
            ReturnRequested?.Invoke();
        }
        catch { }
    }

    private void Relay_OnStatusChanged(RelayStatus status)
    {
        // The hook thread only stores the latest value. UI cost is bounded to 62.5 Hz.
        Interlocked.Exchange(ref _pendingRelayStatus, status);
    }

    private void ApplyPendingRelayStatus()
    {
        if (_closed || Interlocked.Exchange(ref _pendingRelayStatus, null) is not { } status) return;
        try
        {
            _relayStatus = status;
            PublishInputStatus(RelayText.Format(status));
            // Post-release source dwell still routes movement through the logical lens cursor.
            VirtualCursor.Visibility = status.IsRelaying ? Visibility.Visible : Visibility.Collapsed;
            if (status.IsRelaying && CapturedImage.IsVisible)
            {
                var imagePoint = CapturedImage.PointFromScreen(new Point(status.Position.X, status.Position.Y));
                var point = CapturedImage.TranslatePoint(imagePoint, PointMarkerLayer);
                Canvas.SetLeft(VirtualCursor, point.X - 13);
                Canvas.SetTop(VirtualCursor, point.Y - 13);
            }
            UpdateControls();
        }
        catch (InvalidOperationException)
        {
            // The visual may disconnect during a return/close. Never propagate to the hook.
            VirtualCursor.Visibility = Visibility.Collapsed;
        }
    }

    private void UpdateControls()
    {
        if (!IsInitialized) return;
        var manipulationLocked = _externalInteractionLocked || _relayStatus is { IsPressed: true } or { WaitingForRelease: true }
            || _straightStrokeCancellation is not null;
        var locked = manipulationLocked;
        var editingAllowed = !manipulationLocked && !_sourceEditing;
        TitleThumb.IsEnabled = editingAllowed;
        ZoomDecreaseButton.IsEnabled = editingAllowed && _currentRegion.HasValue;
        ZoomIncreaseButton.IsEnabled = ZoomDecreaseButton.IsEnabled;
        FineZoomSlider.IsEnabled = ZoomDecreaseButton.IsEnabled;
        FineZoomText.IsEnabled = ZoomDecreaseButton.IsEnabled;
        PanModeButton.IsEnabled = editingAllowed && _currentRegion.HasValue && !AuxiliaryTools.IsExpanded;
        RegionSettingsButton.IsEnabled = editingAllowed && _currentRegion.HasValue;
        AppSettingsButton.IsEnabled = !manipulationLocked;
        ResizeModeButton.IsEnabled = editingAllowed && !_isResizing;
        SourceEditButton.IsEnabled = editingAllowed && _currentRegion.HasValue;
        HideLensButton.IsEnabled = editingAllowed && _currentRegion.HasValue && !_isResizing && !_isMoving;
        UpdateCompactControls();
        AuxiliaryTools.IsEnabled = editingAllowed || AuxiliaryTools.IsExpanded;
        AuxiliaryControls.IsEnabled = !locked;
        if (_editingAllowed != editingAllowed)
        {
            _editingAllowed = editingAllowed;
            EditingAllowedChanged?.Invoke(editingAllowed);
        }
        UpdateResizeControlState();
        UpdateStrokeControls();
        UpdateInputHaltNotice();
    }

    private void PublishInputStatus(string status)
    {
        InputStatusText.Text = status;
        InputStatusText.ToolTip = status;
        InputStatusChanged?.Invoke(status);
    }

    private void UpdateBoundsText(ScreenRegion region) => SelectionBoundsText.Text =
        string.Format(Loc.Instance["Lens_BoundsText_Format"], region.X, region.Y, region.Width, region.Height);

    private void CapturedImage_OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        if (_pendingPointTarget != PointTarget.None) SelectPointFromImage(e.GetPosition(CapturedImage));
        else PublishInputStatus(AuxiliaryTools.IsExpanded ? Loc.Instance["Lens_Status_PickPointFirst"]
            : _relayStatus is { InputRequested: true } ? Loc.Instance["Lens_Status_WaitingForRelease"] : Loc.Instance["Lens_Status_ReturnToZoomAgain"]);
    }

    private void RegionSettings_OnClick(object sender, RoutedEventArgs e)
    {
        if (_editingAllowed)
        {
            RegionSettingsRequested?.Invoke();
        }
        e.Handled = true;
    }

    private void AppSettings_OnClick(object sender, RoutedEventArgs e)
    {
        if (AppSettingsButton.IsEnabled)
        {
            AppSettingsRequested?.Invoke();
        }
        e.Handled = true;
    }

    private void HideLens_OnClick(object sender, RoutedEventArgs e)
    {
        if (HideLensButton.IsEnabled && CompactHideLensButton.IsEnabled)
        {
            var button = (FrameworkElement)sender;
            var anchor = button.PointToScreen(new Point(button.ActualWidth / 2, button.ActualHeight / 2));
            LensHideRequested?.Invoke(new ScreenPoint((int)Math.Round(anchor.X), (int)Math.Round(anchor.Y)));
        }
        e.Handled = true;
    }

    public void ShowInteractionNotice(string message) => PublishInputStatus(message);

    private void CapturedImage_OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdatePointMarkers();
        QueueGeometryUpdate();
    }

    private async void TitleThumb_OnDragStarted(object sender, DragStartedEventArgs e)
    {
        _isMoving = _editingAllowed;
        if (!_isMoving) return;
        _moveReady = false;
        try { await ApplyInputSuspensionAsync(Loc.Instance["Lens_Reason_Moving"]); _moveReady = _isMoving; }
        catch { _isMoving = false; ((Thumb)sender).CancelDrag(); }
    }
    private void TitleThumb_OnDragDelta(object sender, DragDeltaEventArgs e)
    {
        if (!_isMoving || !_moveReady || !_editingAllowed) return;
        Left += e.HorizontalChange;
        Top += e.VerticalChange;
    }
    private async void TitleThumb_OnDragCompleted(object sender, DragCompletedEventArgs e)
    {
        await FinishMoveAsync();
    }
    private async void TitleThumb_OnLostMouseCapture(object sender, MouseEventArgs e)
    {
        if (!_isMoving) return;
        await FinishMoveAsync();
    }

    private void SelectionPreviewWindow_OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        // The relay's global low-level keyboard hook distinguishes a physical Escape from a
        // virtual keyboard's injected Escape. WPF does not expose that provenance, so it must
        // only consume this focused key and leave cancellation to the Infrastructure boundary.
        e.Handled = true;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        WindowHandle = new WindowInteropHelper(this).Handle;
        SetCaptureExclusion(_hideFromScreenCapture);
        UpdateControls();
    }

    protected override void OnClosed(EventArgs e)
    {
        _closed = true;
        StopGeometryRetry();
        _statusTimer.Stop();
        _relay.StatusChanged -= Relay_OnStatusChanged;
        try { if (_captureExcluded) _screenCapture.SetWindowCaptureExclusion(WindowHandle, false); }
        catch { }
        base.OnClosed(e);
    }
}
