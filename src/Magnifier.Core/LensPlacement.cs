namespace Magnifier.Core;

/// <summary>렌즈가 자기 원본을 덜 가리게 처음 놓을 자리와, 가린 부분을 계산한다.</summary>
public static class LensPlacement
{
    /// <summary>두 화면 영역이 겹치는 부분. 변만 맞닿으면 겹치지 않은 것으로 본다.</summary>
    public static ScreenRegion? Overlap(ScreenRegion first, ScreenRegion second)
    {
        var left = Math.Max(first.X, second.X);
        var top = Math.Max(first.Y, second.Y);
        var right = Math.Min(first.X + first.Width, second.X + second.Width);
        var bottom = Math.Min(first.Y + first.Height, second.Y + second.Height);
        return right > left && bottom > top ? new(left, top, right - left, bottom - top) : null;
    }

    /// <summary>두 영역을 모두 담는 가장 작은 영역.</summary>
    public static ScreenRegion Union(ScreenRegion first, ScreenRegion second)
    {
        var left = Math.Min(first.X, second.X);
        var top = Math.Min(first.Y, second.Y);
        return new(left, top,
            Math.Max(first.X + first.Width, second.X + second.Width) - left,
            Math.Max(first.Y + first.Height, second.Y + second.Height) - top);
    }

    /// <summary>
    /// 원하는 자리가 원본과 겹치면 원본 옆의 빈 자리로 옮긴다. 최소 크기까지는 줄여서 맞추고,
    /// 어느 쪽에도 들어가지 않으면 가장 적게 가리는 작업 영역 구석을 고르고, 그래도 원본의 절반 넘게
    /// 가리는 작은 화면에서만 최소 크기로 줄인다.
    /// </summary>
    public static ScreenRegion Opening(
        ScreenRegion work, ScreenRegion source, ScreenRegion preferred, int minimumWidth, int minimumHeight)
    {
        // 창은 최소 크기보다 작아지지 않으므로 실제로 차지할 크기로 겹침을 본다.
        preferred = new(preferred.X, preferred.Y,
            Math.Max(preferred.Width, minimumWidth), Math.Max(preferred.Height, minimumHeight));
        if (Overlap(source, preferred) is null) return preferred;
        var workRight = work.X + work.Width;
        var workBottom = work.Y + work.Height;
        var width = Math.Min(preferred.Width, work.Width);
        var height = Math.Min(preferred.Height, work.Height);

        ScreenRegion? best = null;
        void Consider(int roomWidth, int roomHeight, Func<int, int, (int X, int Y)> place)
        {
            var w = Math.Min(width, roomWidth);
            var h = Math.Min(height, roomHeight);
            if (w < Math.Max(1, minimumWidth) || h < Math.Max(1, minimumHeight)) return;
            if (best is { } current && (long)current.Width * current.Height >= (long)w * h) return;
            var (x, y) = place(w, h);
            best = new(Math.Clamp(x, work.X, workRight - w), Math.Clamp(y, work.Y, workBottom - h), w, h);
        }
        Consider(workRight - (source.X + source.Width), work.Height, (_, _) => (source.X + source.Width, source.Y));
        Consider(source.X - work.X, work.Height, (w, _) => (source.X - w, source.Y));
        Consider(work.Width, workBottom - (source.Y + source.Height), (_, _) => (source.X, source.Y + source.Height));
        Consider(work.Width, source.Y - work.Y, (_, h) => (source.X, source.Y - h));
        if (best is { } beside) return beside;

        var corner = LeastCoveringCorner(work, source, width, height);
        return CoveredArea(source, corner) * 2 <= (long)source.Width * source.Height ? corner
            : LeastCoveringCorner(work, source, Math.Clamp(minimumWidth, 1, width), Math.Clamp(minimumHeight, 1, height));
    }

    private static ScreenRegion LeastCoveringCorner(ScreenRegion work, ScreenRegion source, int width, int height)
    {
        var right = work.X + work.Width - width;
        var bottom = work.Y + work.Height - height;
        ScreenRegion[] corners =
            [new(right, bottom, width, height), new(work.X, bottom, width, height),
             new(right, work.Y, width, height), new(work.X, work.Y, width, height)];
        return corners.MinBy(corner => CoveredArea(source, corner));
    }

    private static long CoveredArea(ScreenRegion source, ScreenRegion lens) =>
        Overlap(source, lens) is { } covered ? (long)covered.Width * covered.Height : 0;
}
