namespace NumbersSkia.Mappers;

using NumbersSkia.Agent;
using NumbersSkia.Drawing;
using NumbersCore.Primitives;
using SkiaSharp;
using System;
using System.IO;

public class SKImageMapper : SKMapper
{
    public static Func<string, SKBitmap?>? BitmapLoader { get; set; }

    public SKRect Bounds { get; set; }
    public Focal AspectRatio => (Focal)MathElement;
    public SKBitmap Bitmap { get; set; }
    public SKPaint BorderPen { get; set; } = null;
    private string _path { get; set; }

    public SKImageMapper(MouseAgent agent, string path, SKSegment guideline = null) : base(agent, new Focal(800, 800), guideline)
    {
        SetBitmap(path);
    }

    public void SetBitmap(string imageName)
    {
        Bitmap = BitmapLoader?.Invoke(imageName);
        string appDirectory = AppDomain.CurrentDomain.BaseDirectory;
        string imageFolder = "Images";
        _path = Path.Combine(appDirectory, imageFolder, imageName);
        if (Bitmap == null && _path != null && _path != "" && File.Exists(_path))
        {
            Bitmap = SKBitmap.Decode(_path);
        }

        if (Bitmap != null)
        {
            AspectRatio.Reset(Bitmap.Width, Bitmap.Height);
            var w = Bitmap.Width;
            var h = Bitmap.Height;
            Guideline = (Guideline == null) ? new SKSegment(0, 0, w, h) : Guideline;
            var ratio = Guideline.AbsLength / (float)w;
            var x = Guideline.StartPoint.X;
            var y = Guideline.StartPoint.Y;
            Bounds = new SKRect(x, y, w * ratio + x, h * ratio + y);
        }
    }
    public override SKPath GetHighlightAt(Highlight highlight)
    {
        throw new NotImplementedException();
    }

    public override void Draw()
    {
        if (Bitmap != null)
        {
            Renderer.DrawBitmap(Bitmap, Bounds);
        }
    }

    public void Reset(string path)
    {
        SetBitmap(path);
    }
}
