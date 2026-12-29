using System.Windows;
using Magnifier.Core;

namespace Magnifier.App;

public partial class SelectionPreviewWindow
{
    private ScreenRegion? _selfCover, _lastCaptureBounds;

    // The screen copy contains this window unless Windows excludes it from capture. Cover that part
    // instead of showing the lens inside itself. The frame still arrives, so input keeps running.
    private void UpdateSelfCover(ScreenRegion source)
    {
        ScreenRegion? bounds = WindowHandle == nint.Zero || _captureExcluded ? null : _windows.GetWindowBounds(WindowHandle);
        // The desktop image can trail a move by one frame, so the previous place stays covered too.
        var painted = bounds is { } now && _lastCaptureBounds is { } before ? LensPlacement.Union(before, now) : bounds;
        _lastCaptureBounds = bounds;
        _selfCover = painted is { } lens ? LensPlacement.Overlap(source, lens) : null;
        PlaceSelfCover();
    }

    private void ClearSelfCover()
    {
        _selfCover = _lastCaptureBounds = null;
        PlaceSelfCover();
    }

    private void PlaceSelfCover()
    {
        if (_selfCover is not { } cover || _currentRegion is not { } source)
        {
            SelfCover.Visibility = Visibility.Collapsed;
            return;
        }
        var scaleX = CapturedImage.Width / source.Width;
        var scaleY = CapturedImage.Height / source.Height;
        var left = (cover.X - source.X) * scaleX;
        var top = (cover.Y - source.Y) * scaleY;
        SelfCover.Margin = new Thickness(left, top, 0, 0);
        SelfCover.Width = cover.Width * scaleX;
        SelfCover.Height = cover.Height * scaleY;
        // Keep the explanation inside the part of the image that is scrolled into view.
        var viewLeft = ImageScroller.HorizontalOffset;
        var viewTop = ImageScroller.VerticalOffset;
        SelfCover.Padding = ImageScroller.ViewportWidth <= 0 || ImageScroller.ViewportHeight <= 0 ? default : new Thickness(
            Math.Clamp(viewLeft - left, 0, SelfCover.Width),
            Math.Clamp(viewTop - top, 0, SelfCover.Height),
            Math.Clamp(left + SelfCover.Width - viewLeft - ImageScroller.ViewportWidth, 0, SelfCover.Width),
            Math.Clamp(top + SelfCover.Height - viewTop - ImageScroller.ViewportHeight, 0, SelfCover.Height));
        SelfCover.Visibility = Visibility.Visible;
    }
}
