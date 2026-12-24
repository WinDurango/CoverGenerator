using System.ComponentModel.DataAnnotations;
using DotMake.CommandLine;
using Microsoft.Extensions.Logging;
using SkiaSharp;
using WinDurango.CoverGenerator.Extensions;

namespace WinDurango.CoverGenerator.Commands;

    [CliCommand(Description = "Generate cover art")]
    public class RootCommand(ILogger<RootCommand> logger)
    {
        [CliOption(Description = "Directory containing assets", Required = true)]
        public required DirectoryInfo Directory { get; set; }
     
        [CliOption(Arity = CliArgumentArity.OneOrMore, Description = "Final image bounds", Required = true, AllowMultipleArgumentsPerToken = true)]
        [Length(2, 2)]
        public required int[] Bounds { get; set; }

        [CliArgument(Description = "Output Image format")]
        public SKEncodedImageFormat ImageFormat { get; set; } = SKEncodedImageFormat.Png;
        
        [CliArgument(Description = "Tile spacing in px")]
        public int TileSpacing { get; set; } = 64;
        
        [CliArgument(Description = "Blur radius")]
        public int Blur { get; set; } = 12;

        [CliOption(Description = "Optional resizing of the logo",
                   AllowMultipleArgumentsPerToken = true, Required = false)]
        [Length(2, 2)]
        public int[]? LogoSize { get; set; } = null;
        
        [CliOption(Description = "Optional resizing of each tile", AllowMultipleArgumentsPerToken = true, Required = false)]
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

            if (!Directory.Exists)
                throw new DirectoryNotFoundException(Directory.FullName);
            
            List<SKBitmap> images = [];
            SKBitmap? logo = null;
            
            DirectoryInfo iconsDir = new(Path.Combine(Directory.FullName, "icons"));
            if (iconsDir.Exists)
            {
                logger.LogDebug("iconsDir = {}", iconsDir);
                
                await foreach ((FileInfo file, SKBitmap bmp) in DecodeAllOfAsync(iconsDir.EnumerateFiles("*", SearchOption.AllDirectories)))
                {
                    logger.LogDebug("Decoding tile at {Path}", file);  
                    
                    SKBitmap b = bmp;
                    
                    if (TileSize != null)
                    {
                        logger.LogInformation("Resizing tile at {Path} -> {Width}x{Height}", file, TileSize[0], TileSize[1]);
                        
                        b = bmp.Resize(new SKSizeI(TileSize[0], TileSize[1]), SKSamplingOptions.Default);
                    }
                    
                    images.Add(b);
                }
            }

            FileInfo logoFile = new(Path.Combine(Directory.FullName, "logo.png"));
            if (logoFile.Exists)
            {
                logger.LogDebug("Decoding logo at {Path}", logoFile);  
                
                logo = await DecodeAsync(logoFile);
                if (LogoSize != null)
                {
                    logger.LogInformation("Resizing logo at {Path} -> {Width}x{Height}", logoFile, LogoSize[0], LogoSize[1]);
                    
                    logo = logo.Resize(new SKSizeI(LogoSize[0], LogoSize[1]), SKSamplingOptions.Default);
                }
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
                if (images.Count > 0)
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
                                
                                bmp = images[Random.Shared.Next(images.Count)];

                                canvas.DrawBitmap(bmp, cStart, SKSamplingOptions.Default, paint);

                                cStart.Y += bmp.Height + TileSpacing;
                                cEnd.Y += cStart.Y     + bmp.Height;

                                r = SKRect.FromPoints(cStart, cEnd);

                                totalPainted = (totalPainted + 1) % images.Count;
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

            logger.LogInformation("Encoding");
            
            //https://skia.org/docs/user/api/skcanvas_creation/
            SKImage o = surface.Snapshot();
            SKData d = o.Encode(ImageFormat, 100);

            logger.LogInformation("Writing");
            await using FileStream fs = new FileStream(Path.Combine(Directory.FullName, "output.png"), FileMode.Create);
            await d.AsStream().CopyToAsync(fs);//TODO isnt this the slow way of doing it???
        }

        public static async IAsyncEnumerable<KeyValuePair<FileInfo, SKBitmap>> DecodeAllOfAsync(IEnumerable<FileInfo> files)
        {
            foreach (FileInfo f in files)
            {
                yield return new KeyValuePair<FileInfo, SKBitmap>(f, await DecodeAsync(f));
            }
        }
        
        public static async Task<SKBitmap> DecodeAsync(FileInfo f)
        {
            await using FileStream stream = f.OpenRead();
            return Decode(stream);
        }
        
        public static SKBitmap Decode(Stream s)
        {
            using SKCodec codec = SKCodec.Create(s);
            return SKBitmap.Decode(codec);
        }
    }