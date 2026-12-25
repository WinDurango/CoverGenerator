using ImageMagick;
using SkiaSharp;

namespace WinDurango.CoverGenerator.Extensions;

public static class SKEncodedImageFormatExtensions
{
    extension(SKEncodedImageFormat)
    {
        public static SKEncodedImageFormat? FromMagickFormat(MagickFormat format)
        => format switch
            {
                MagickFormat.Bmp => SKEncodedImageFormat.Bmp,
                MagickFormat.Gif => SKEncodedImageFormat.Gif,
                MagickFormat.Ico => SKEncodedImageFormat.Ico,
                MagickFormat.Jpeg => SKEncodedImageFormat.Jpeg,
                MagickFormat.Png => SKEncodedImageFormat.Png,
                MagickFormat.Wbmp => SKEncodedImageFormat.Wbmp,
                MagickFormat.WebP => SKEncodedImageFormat.Webp,
                MagickFormat.Dng => SKEncodedImageFormat.Dng,
                MagickFormat.Heif => SKEncodedImageFormat.Heif,
                MagickFormat.Avif => SKEncodedImageFormat.Avif,
                MagickFormat.Jxl => SKEncodedImageFormat.Jpegxl,
                _ => null
            };
    }
}