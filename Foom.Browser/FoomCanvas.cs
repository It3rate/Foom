using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using NumbersSkia.Agent;
using NumbersSkia.Renderer;
using SkiaSharp;
using FoomKey = NumbersSkia.Agent.Keys;
using FoomMouseButton = NumbersSkia.Agent.MouseButtons;

namespace Foom.Browser;

internal sealed class FoomCanvas : Control
{
    public const float LogicalWidth = 1200f;
    public const float LogicalHeight = 880f;
    private const float ContentTopInset = 28f;

    private readonly CoreRenderer renderer;
    private readonly MouseAgent agent;

    public FoomCanvas(CoreRenderer renderer, MouseAgent agent)
    {
        this.renderer = renderer;
        this.agent = agent;
        ClipToBounds = true;
        Focusable = true;
    }

    public Action? PreviousRequested { get; init; }
    public Action? NextRequested { get; init; }
    public Action? ReloadRequested { get; init; }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        context.Custom(new FoomDrawOperation(new Rect(Bounds.Size), renderer));
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        Focus();
        e.Pointer.Capture(this);
        var point = e.GetCurrentPoint(this);
        var button = point.Properties.PointerUpdateKind switch
        {
            PointerUpdateKind.RightButtonPressed => FoomMouseButton.Right,
            PointerUpdateKind.MiddleButtonPressed => FoomMouseButton.Middle,
            _ => FoomMouseButton.Left,
        };
        var args = ToMouseArgs(point.Position, 0, Math.Max(1, e.ClickCount), button);
        var changed = e.ClickCount > 1 ? agent.MouseDoubleClick(args) : agent.MouseDown(args);
        if (changed)
        {
            InvalidateVisual();
        }
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (agent.MouseMove(ToMouseArgs(e.GetPosition(this), 0, 0, FoomMouseButton.None)))
        {
            InvalidateVisual();
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (agent.MouseUp(ToMouseArgs(e.GetPosition(this), 0, 1, FoomMouseButton.Left)))
        {
            InvalidateVisual();
        }
        e.Pointer.Capture(null);
        e.Handled = true;
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (agent.MouseWheel(ToMouseArgs(e.GetPosition(this), (int)(e.Delta.Y * 120), 0, FoomMouseButton.None)))
        {
            InvalidateVisual();
        }
        e.Handled = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Left)
        {
            PreviousRequested?.Invoke();
        }
        else if (e.Key == Key.Right)
        {
            NextRequested?.Invoke();
        }
        else if (e.Key is Key.Down or Key.F5)
        {
            ReloadRequested?.Invoke();
        }
        else if (TryMapKey(e, out var key) && agent.KeyDown(new KeyArgs(key)))
        {
            InvalidateVisual();
        }
        e.Handled = true;
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (TryMapKey(e, out var key))
        {
            agent.KeyUp(new KeyArgs(key));
            InvalidateVisual();
        }
        e.Handled = true;
    }

    private MouseArgs ToMouseArgs(Point point, int delta, int clicks, FoomMouseButton button)
    {
        var viewport = GetViewport(Bounds.Width, Bounds.Height);
        return new MouseArgs(
            (int)((point.X - viewport.Left) / viewport.Scale),
            (int)((point.Y - viewport.Top) / viewport.Scale),
            delta,
            clicks,
            button);
    }

    private static ContentViewport GetViewport(double width, double height)
    {
        var availableWidth = Math.Max(1d, width);
        var availableHeight = Math.Max(1d, height - ContentTopInset);
        var scale = (float)Math.Min(availableWidth / LogicalWidth, availableHeight / LogicalHeight);
        var left = (float)Math.Max(0d, (availableWidth - LogicalWidth * scale) / 2d);
        return new ContentViewport(left, ContentTopInset, Math.Max(scale, 0.001f));
    }

    private readonly record struct ContentViewport(float Left, float Top, float Scale);

    private static bool TryMapKey(KeyEventArgs e, out FoomKey result)
    {
        result = e.Key switch
        {
            Key.Escape => FoomKey.Escape,
            Key.Space => FoomKey.Space,
            Key.Delete => FoomKey.Delete,
            >= Key.A and <= Key.Z => FoomKey.A + (e.Key - Key.A),
            >= Key.D0 and <= Key.D9 => FoomKey.D0 + (e.Key - Key.D0),
            _ => FoomKey.None,
        };

        if (result == FoomKey.None)
        {
            return false;
        }

        if (e.KeyModifiers.HasFlag(KeyModifiers.Control)) result |= FoomKey.Control;
        if (e.KeyModifiers.HasFlag(KeyModifiers.Shift)) result |= FoomKey.Shift;
        if (e.KeyModifiers.HasFlag(KeyModifiers.Alt)) result |= FoomKey.Alt;
        return true;
    }

    private sealed class FoomDrawOperation(Rect bounds, CoreRenderer renderer) : ICustomDrawOperation
    {
        public Rect Bounds { get; } = bounds;

        public void Dispose()
        {
        }

        public bool HitTest(Point point) => Bounds.Contains(point);

        public bool Equals(ICustomDrawOperation? other) => false;

        public void Render(ImmediateDrawingContext context)
        {
            if (context.TryGetFeature(typeof(ISkiaSharpApiLeaseFeature)) is not ISkiaSharpApiLeaseFeature leaseFeature)
            {
                return;
            }

            using var lease = leaseFeature.Lease();
            var canvas = lease.SkCanvas;
            var viewport = GetViewport(Bounds.Width, Bounds.Height);
            var controlMatrix = canvas.TotalMatrix;
            var originalMatrix = renderer.Matrix;
            var viewportMatrix = SKMatrix.CreateScale(viewport.Scale, viewport.Scale);
            viewportMatrix.TransX = viewport.Left;
            viewportMatrix.TransY = viewport.Top;
            var contentMatrix = SKMatrix.CreateIdentity();
            SKMatrix.Concat(ref contentMatrix, viewportMatrix, originalMatrix);
            var combinedMatrix = SKMatrix.CreateIdentity();
            SKMatrix.Concat(ref combinedMatrix, controlMatrix, contentMatrix);

            canvas.Save();
            canvas.Clear(new SKColor(250, 248, 242));
            canvas.ClipRect(new SKRect(0f, 0f, (float)Bounds.Width, (float)Bounds.Height));
            renderer.Matrix = combinedMatrix;
            try
            {
                renderer.DrawOnCanvas(canvas);
            }
            finally
            {
                renderer.Matrix = originalMatrix;
                canvas.Restore();
            }
        }
    }
}
