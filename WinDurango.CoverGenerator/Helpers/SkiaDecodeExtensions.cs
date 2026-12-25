using SkiaSharp;

namespace WinDurango.CoverGenerator.Helpers;

public static class SkiaDecodeExtensions
{
    public static async IAsyncEnumerable<KeyValuePair<FileInfo, SKBitmap>> DecodeAllOfAsync(IEnumerable<FileInfo> files, Action<FileInfo>? preDecodeCallback = null)
    {
        foreach (FileInfo f in files)
        {
            preDecodeCallback?.Invoke(f);
            
            yield return new KeyValuePair<FileInfo, SKBitmap>(f, await DecodeAsync(f));
        }
    }
    
    public static async IAsyncEnumerable<KeyValuePair<FileInfo, SKBitmap>> DecodeAllOfAsync(IEnumerable<FileInfo> files, SKSizeI? resizeBounds, Action<FileInfo>? preDecodeCallback = null, Action<SKBitmap, FileInfo>? preResizeCallback = null)
    {
        foreach (FileInfo f in files)
        {
            preDecodeCallback?.Invoke(f);
            
            yield return new KeyValuePair<FileInfo, SKBitmap>(f, await DecodeAsync(f, resizeBounds, preResizeCallback != null ? (b) => preResizeCallback.Invoke(b, f) : null));
        }
    }
        
    public static async Task<SKBitmap> DecodeAsync(FileInfo f, SKSizeI? resizeBounds, Action<SKBitmap>? preResizeCallback = null)
    {
        await using FileStream stream = f.OpenRead();
        return Decode(stream, resizeBounds, preResizeCallback);
    }
    
    public static async Task<SKBitmap> DecodeAsync(FileInfo f)
    {
        await using FileStream stream = f.OpenRead();
        return Decode(stream);
    }
        
    public static SKBitmap Decode(Stream s, SKSizeI? resizeBounds, Action<SKBitmap>? preResizeCallback = null)
    {
        SKBitmap bmp = Decode(s);
        
        if (resizeBounds != null)
        {
            preResizeCallback?.Invoke(bmp);
                
            bmp = bmp.Resize(resizeBounds.Value, SKSamplingOptions.Default);
        }

        return bmp;
    }
    
    public static SKBitmap Decode(Stream s)
    {
        using SKCodec codec = SKCodec.Create(s);
        return SKBitmap.Decode(codec);
    }
}