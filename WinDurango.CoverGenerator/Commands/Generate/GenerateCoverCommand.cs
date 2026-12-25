using System.ComponentModel.DataAnnotations;
using DotMake.CommandLine;
using ImageMagick;
using ImageMagick.Formats;
using Microsoft.Extensions.Logging;
using SkiaSharp;
using WinDurango.CoverGenerator.Extensions;
using WinDurango.CoverGenerator.Helpers;

namespace WinDurango.CoverGenerator.Commands.Generate;

[CliCommand(Description = "Generate cover art", Parent = typeof(RootGenerateCommand), Name = "cover")]
public class GenerateCoverCommand(ILogger<GenerateCoverCommand> logger) : AbstractGeneratorCommand
{
        [CliOption(Name = "tiles", Alias = "t", Description = "Directory containing tile assets", ValidationRules = CliValidationRules.ExistingDirectory | CliValidationRules.LegalPath)]
        public DirectoryInfo? TileDirectory { get; set; }
        
        [CliOption(Name = "logo", Alias = "l", Description = "Logo image file", ValidationRules = CliValidationRules.ExistingFile | CliValidationRules.LegalPath)]
        public FileInfo? LogoFile { get; set; }

        [CliOption(Name = "output", Alias = "o", Description = "Logo image file", ValidationRules = CliValidationRules.LegalPath)]
        public FileInfo OutputFile { get; set; } = new(Path.Combine(Environment.CurrentDirectory, "output.png"));
        
        [CliArgument(Description = "Tile spacing in px")]
        public int TileSpacing { get; set; } = 64;
        
        [CliArgument(Description = "Blur radius")]
        public int Blur { get; set; } = 12;

        [CliOption(Description = "Optional resizing of the logo",
                   AllowMultipleArgumentsPerToken = true, Required = false)]
        [Length(2, 2)]
        public int[]? LogoSize { get; set; } = null;
        
        [CliOption(Description = "Optional resizing applied to each tile", AllowMultipleArgumentsPerToken = true, Required = false)]
        [Length(2, 2)]
        public int[]? TileSize { get; set; } = null;

        public async Task RunAsync()
        {
            if (Bounds.Length != 2) throw new ArgumentOutOfRangeException(nameof(Bounds));
            //THIS IS A FUCKING STUPID HACK
            if (TileSize is { Length: > 0 })
            {
                if (TileSize.Length != 2) throw new ArgumentOutOfRangeException(nameof(TileSize));
            }
            else
            {
                TileSize = null;
            }

            if (LogoSize is { Length: > 0 })
            {
                if (LogoSize.Length != 2) throw new ArgumentOutOfRangeException(nameof(LogoSize));
            }
            else
            {
                LogoSize = null;
            }

            IMagickFormatInfo? formatInfo;
            if (ImageFormat == MagickFormat.Unknown)
            {
                formatInfo = MagickFormatInfo.Create(OutputFile.FullName);
                
                if (formatInfo == null)
                    throw new ArgumentException("Failed to detect output file format by file extension, and no format was provided.");
                
                ImageFormat = formatInfo.Format;
            }
            else
            {
                formatInfo = MagickFormatInfo.Create(ImageFormat);
            }
            
            if (formatInfo == null) throw new ArgumentException("Either unsupported format or invalid format was provided.");
            if (!formatInfo.SupportsWriting) throw new ArgumentException($"Given output file's format ({formatInfo.Format}) does not support encoding.");
            
            //thanks to https://swharden.com/csdv/skiasharp/skiasharp/
            SKImageInfo info = new()
            {
                Width = Bounds[0],
                Height = Bounds[1],
                AlphaType = SKAlphaType.Premul,
                ColorType = SKColorType.Rgba8888,
            };
            
            logger.LogDebug("Info -> {}", info);
            
            SKSurface surface = SKSurface.Create(info);
            SKCanvas canvas = surface.Canvas;
            
            List<SKBitmap> tiles = [];
            SKBitmap? logo = null;
            
            if (TileDirectory != null)
            {
                SKSizeI? sz = TileSize != null ? new SKSizeI(TileSize[0], TileSize[1]) : null;
                tiles = await SkiaDecodeExtensions.DecodeAllOfAsync(TileDirectory.EnumerateFiles("*"), sz, (f) =>
                {
                    logger.LogDebug("Decoding tile at {Path}", f);
                }, (b, f) =>
                {
                    logger.LogInformation("Resizing tile at {Path} -> {Width}x{Height}", f, sz!.Value.Width, sz!.Value.Height);
                }).Select(s => s.Value).ToListAsync();
            }

            if (LogoFile != null)
            {
                logger.LogDebug("Decoding logo at {Path}", LogoFile);  
                
                SKSizeI? sz = LogoSize != null ? new SKSizeI(LogoSize[0], LogoSize[1]) : null;
                logo = await SkiaDecodeExtensions.DecodeAsync(LogoFile, sz, (b) =>
                {
                    logger.LogInformation("Resizing logo at {Path} -> {Width}x{Height}", LogoFile, sz!.Value.Width, sz.Value.Height);
                });
            }
            
            SKPaint paint = new()
            {
                IsAntialias = true
            };
            
            SKImageFilter f = SKImageFilter.CreateBlur(Blur, Blur, SKShaderTileMode.Clamp);
            SKPaint blurPaint = new()
            {
                IsAntialias = true,
                ImageFilter = f,
            };
            
            canvas.Clear(new SKColor(0x1a, 0x1a, 0x1e));
            using (canvas.Layer(blurPaint))
            {
                //THIS SHIT TOOK ME SO LONG TO WRITE
                if (tiles.Count != 0)
                {
                    logger.LogDebug("Drawing tiles");

                    SKRect? r = null;

                    int totalPainted = 0;
                    int cRow = 0, cColumn = 0;
                    while (info.Rect.IntersectsWithInclusive(SKRectI.Truncate(r ?? SKRect.Empty)))
                    {
                        SKPoint cStart = new(-30, -30);
                        SKPoint cEnd = new(0, 0);
                        r = SKRect.FromPoints(cStart, cEnd);

                        SKBitmap? bmp = null;
                        while (info.Rect.Width > cStart.X)
                        {
                            logger.LogDebug("X = {X}, Y = {Y}", cStart.X, cStart.Y);

                            while (info.Rect.Height > cStart.Y)
                            {
                                logger.LogDebug("X = {X}, Y = {Y}", cStart.X, cStart.Y);

                                bmp = tiles[Random.Shared.Next(tiles.Count)];

                                canvas.DrawBitmap(bmp, cStart, SKSamplingOptions.Default, paint);

                                cStart.Y += bmp.Height + TileSpacing;
                                cEnd.Y += cStart.Y     + bmp.Height;

                                r = SKRect.FromPoints(cStart, cEnd);

                                totalPainted = (totalPainted + 1) % tiles.Count;
                                cColumn++;
                            }

                            cStart.Y = (cRow % 2 == 0) ? -120 : 0;
                            cEnd.Y = 0;

                            if (bmp != null)
                            {
                                cStart.X += bmp.Width + TileSpacing;
                                cEnd.X += cStart.X    + bmp.Width;
                            }

                            r = SKRect.FromPoints(cStart, cEnd);
                            cRow++;
                        }

                        // break;
                    }
                }
            }

            if (logo != null)
            {
                logger.LogDebug("Drawing logo");
                
                canvas.DrawBitmap(logo, new SKPoint((info.Width - logo.Width) / 2, (info.Height - logo.Height) / 2), SKSamplingOptions.Default, paint);
            }

            logger.LogInformation("Encoding as {Format}", ImageFormat);
            
            SKImage o = surface.Snapshot();

            await using FileStream fs = OutputFile.Open(FileMode.Create);
            if (!UseSkiaEncoding) await EncodeSkia(o, fs);
            else                  EncodeImageMagick(o, fs); //FOR EXTRA FORMAT SUPPORT
        }
}