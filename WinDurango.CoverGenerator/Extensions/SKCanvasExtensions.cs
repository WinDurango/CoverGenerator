using SkiaSharp;

namespace WinDurango.CoverGenerator.Extensions;

public static class SKCanvasExtensions
{
    public readonly ref struct LayerScope : IDisposable
    {
        private readonly SKCanvas _canvas;
        private readonly SKPaint? _paint;

        private readonly int _save;
    
        public LayerScope(SKCanvas canvas, SKPaint? paint)
        {
            _canvas = canvas;
            _paint = paint;
        
            _save = _canvas.SaveLayer(paint);
        }

        public void Dispose()
        {
            _canvas.RestoreToCount(_save);
        }
    }
    
    extension(SKCanvas canvas)
    {
        /// <summary>
        /// Saves the canvas state and restores it on disposal
        /// </summary>
        /// <param name="paint">Applied to the offscreen canvas</param>
        /// <returns>The layer scope</returns>
        public LayerScope Layer(SKPaint? paint) => new(canvas, paint);
    }
}