using System.ComponentModel.DataAnnotations;
using DotMake.CommandLine;
using ImageMagick;
using Microsoft.Extensions.Logging;
using SkiaSharp;
using WinDurango.CoverGenerator.Extensions;

namespace WinDurango.CoverGenerator.Commands.Generate;

public abstract class AbstractGeneratorCommand
{
    [CliOption(Description = "Output Image format")]
    public MagickFormat ImageFormat { get; set; } = MagickFormat.Unknown;

    [CliOption(Description = "Whether to use Skia instead of ImageMagick for encoding. Enabling this may result in faster encoding times but will highly reduce format support.")]
    public bool UseSkiaEncoding { get; set; } = false;
    
    [CliOption(Arity = CliArgumentArity.OneOrMore, Description = "Final image bounds", Required = true, AllowMultipleArgumentsPerToken = true)]
    [Length(2, 2)]
    public required int[] Bounds { get; set; }

    protected virtual async Task EncodeSkia(SKImage image, Stream stream)
    {
        //https://skia.org/docs/user/api/skcanvas_creation/
        SKData d = image.Encode(SKEncodedImageFormat.FromMagickFormat(ImageFormat).GetValueOrDefault(SKEncodedImageFormat.Png), 100);
        if (d == null)
        {
            throw new Exception("Failed to encode output image");
        }

        await d.AsStream().CopyToAsync(stream);//TODO isnt this the slow way of doing it???
    }

    protected virtual void EncodeImageMagick(SKImage image, Stream stream)
    {
        image.RequestReadPixels(image.Info, image.Info.Rect, (res) =>
        {
            var dat = res.GetPlaneData(0);
            PixelReadSettings settings = new(
                                             (uint)image.Width,
                                             (uint)image.Height,
                                             StorageType.Char,
                                             PixelMapping.RGBA);

            using MagickImage img = new(dat, settings);
                
            img.Write(stream, ImageFormat);
        });
    }
}