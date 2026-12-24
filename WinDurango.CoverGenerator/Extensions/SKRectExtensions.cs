using SkiaSharp;

namespace WinDurango.CoverGenerator.Extensions;

public static class SKRectExtensions
{
    extension(SKRect)
    {
        public static SKRect FromPoints(SKPoint p1, SKPoint p2) => new SKRect(p1.X, p1.Y, p2.X, p2.Y);
    }
}