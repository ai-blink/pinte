using System.Windows;
using Magnifier.App.Localization;
using Magnifier.Core;

namespace Magnifier.App;

public partial class MainWindow
{
    private LensCollapseOverlayWindow? _collapsedLens;
    private ScreenRegion? _preHideLensBounds;

    private void CreateCollapsedLensOverlay()
    {
        _collapsedLens = new LensCollapseOverlayWindow(_capture, _windows, _settings.HideAppWindowsFromScreenCapture);
        _collapsedLens.ExpandRequested += async () => await ExpandCollapsedLensAsync();
        _collapsedLens.Closing += PreventSecondaryClose;
    }

    private async Task HideLensAsync(ScreenPoint anchor)
    {
        if (_lensHidden || _selecting || _openingLens || _editingSource || _modalOpen || _returning || _shuttingDown ||
            _lens?.IsVisible != true || _collapsedLens is null) return;

        _timer.Stop();
        HideSourceIndicator();
        _captureVersion++;
        try
        {
            await _lens.StopAsync(Loc.Instance["MainWindow_Reason_LensHide"], closing: true);
            if (_returning || _shuttingDown) return;
            RememberLayout();
            _preHideLensBounds = _windows.GetWindowBounds(_lens.WindowHandle);
            if (!_collapsedLens.ShowAt(anchor))
                throw new InvalidOperationException(_collapsedLens.FailureReason ?? Loc.Instance["MainWindow_Error_CollapseIcon"]);
            _lens.Hide();
            _lensHidden = true;
        }
        catch (Exception exception)
        {
            _lensHidden = false;
            _collapsedLens.Hide();
            try
            {
                if (_lens?.IsVisible == true)
                {
                    await _lens.RefreshGeometryAsync();
                    await CaptureOnceAsync();
                    await _lens.StartInputAsync();
                    _timer.Start();
                    _lens.ShowInteractionNotice(string.Format(Loc.Instance["MainWindow_Status_LensHideFailed_Format"], RelayText.Describe(exception)));
                }
            }
            catch (Exception resumeException)
            {
                _lens?.ShowInteractionNotice(string.Format(Loc.Instance["MainWindow_Status_LensHideResumeFailed_Format"], RelayText.Describe(resumeException)));
            }
        }
    }

    private async Task ExpandCollapsedLensAsync()
    {
        if (!_lensHidden || _lens is null || _collapsedLens?.IsVisible != true || _selecting || _openingLens ||
            _editingSource || _modalOpen || _returning || _shuttingDown) return;

        var version = _sessionVersion;
        _openingLens = true;
        try
        {
            _lens.Show();
            // WPF Hide()/Show() can recompute Left/Top from a stale DPI context while the
            // window has no monitor association, drifting it away from where it was pinned
            // before collapsing. Reassert the exact physical bounds the same way every other
            // lens placement does (native SetWindowPos), instead of trusting WPF's own restore.
            if (_preHideLensBounds is { } bounds) _windows.PlaceWindow(_lens.WindowHandle, bounds);
            _lens.Activate();
            await _lens.RefreshGeometryAsync();
            if (version != _sessionVersion || _returning || _shuttingDown) return;
            await CaptureOnceAsync();
            if (version != _sessionVersion || _returning || _shuttingDown) return;
            await _lens.StartInputAsync();
            if (version == _sessionVersion && !_returning && !_shuttingDown) _timer.Start();
            ApplySourceIndicatorPolicy();
            RememberLayout();
            _collapsedLens.Hide();
            _lensHidden = false;
            _preHideLensBounds = null;
        }
        catch (Exception exception)
        {
            _timer.Stop();
            _captureVersion++;
            try { await _lens.StopAsync(Loc.Instance["MainWindow_Reason_LensExpandFailed"]); }
            catch { }
            _lens.Hide();
            _lensHidden = true;
            _collapsedLens.Show();
            _lens.ShowInteractionNotice(string.Format(Loc.Instance["MainWindow_Status_LensExpandFailed_Format"], RelayText.Describe(exception)));
        }
        finally { _openingLens = false; }
    }
}
