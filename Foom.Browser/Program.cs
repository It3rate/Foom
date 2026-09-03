using Avalonia;
using Avalonia.Browser;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using MathDemo;
using NumbersSkia.Agent;
using NumbersSkia.Demo;
using NumbersSkia.Mappers;
using NumbersSkia.Renderer;
using NumbersCore.Primitives;
using SkiaSharp;

namespace Foom.Browser;

internal static class Program
{
    private static Task Main(string[] args) =>
        AppBuilder.Configure<App>()
            .WithInterFont()
            .StartBrowserAppAsync("out");
}

internal sealed class App : Application
{
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is ISingleViewApplicationLifetime singleView)
        {
            singleView.MainView = new NumbersVisualizerView();
        }

        base.OnFrameworkInitializationCompleted();
    }
}

internal sealed class NumbersVisualizerView : Grid
{
    private readonly IDemos demos;
    private readonly MouseAgent agent;
    private readonly FoomCanvas canvas;
    private readonly TextBlock pageLabel;
    private readonly TextBlock equationLabel;
    private readonly DispatcherTimer redrawTimer;
    private int pageIndex;

    public NumbersVisualizerView()
    {
        ConfigureImageLoading();

        var renderer = CoreRenderer.Instance;
        renderer.Width = (int)FoomCanvas.LogicalWidth;
        renderer.Height = (int)FoomCanvas.LogicalHeight;

        var workspace = new Workspace(Brain.ActiveBrain);
        demos = new Slides(workspace.Brain);
        agent = new MouseAgent(workspace, renderer, demos);

        RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        RowDefinitions.Add(new RowDefinition(GridLength.Star));
        Background = new SolidColorBrush(Color.Parse("#F6F3EA"));

        var toolbar = new WrapPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(14, 9),
        };

        toolbar.Children.Add(CreateLabel("FOOM NUMBERS", 13, FontWeight.Bold));
        toolbar.Children.Add(CreateButton("Previous", () => LoadPage(pageIndex - 1)));
        toolbar.Children.Add(CreateButton("Reload", () => LoadPage(pageIndex)));
        toolbar.Children.Add(CreateButton("Next", () => LoadPage(pageIndex + 1)));
        pageLabel = CreateLabel(string.Empty, 14, FontWeight.SemiBold);
        toolbar.Children.Add(pageLabel);

        equationLabel = CreateLabel(string.Empty, 11, FontWeight.Normal);
        equationLabel.MaxWidth = 360;
        equationLabel.TextTrimming = TextTrimming.CharacterEllipsis;
        equationLabel.IsVisible = false;
        toolbar.Children.Add(equationLabel);
        Children.Add(toolbar);

        canvas = new FoomCanvas(renderer, agent)
        {
            PreviousRequested = () => LoadPage(pageIndex - 1),
            NextRequested = () => LoadPage(pageIndex + 1),
            ReloadRequested = () => LoadPage(pageIndex),
        };
        Grid.SetRow(canvas, 1);
        Children.Add(canvas);

        agent.Runner.OnContextStringChanged += (_, _) =>
            Dispatcher.UIThread.Post(() =>
            {
                equationLabel.Text = agent.Runner.EquationText;
                equationLabel.IsVisible = !string.IsNullOrWhiteSpace(equationLabel.Text);
            });

        LoadPage(0);

        redrawTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
        redrawTimer.Tick += (_, _) => canvas.InvalidateVisual();
        redrawTimer.Start();
    }

    private void LoadPage(int requestedIndex)
    {
        pageIndex = requestedIndex < 0
            ? demos.Pages.Count - 1
            : requestedIndex >= demos.Pages.Count
                ? 0
                : requestedIndex;

        demos.LoadTest(pageIndex, agent);
        pageLabel.Text = $"Slide {pageIndex + 1} of {demos.Pages.Count}";
        canvas.Focus();
        canvas.InvalidateVisual();
    }

    private static void ConfigureImageLoading()
    {
        var assembly = typeof(Program).Assembly;
        SKImageMapper.BitmapLoader = imageName =>
        {
            using var stream = assembly.GetManifestResourceStream($"Foom.Browser.Images.{imageName}");
            return stream == null ? null : SKBitmap.Decode(stream);
        };
    }

    private static TextBlock CreateLabel(string text, double size, FontWeight weight) =>
        new()
        {
            Text = text,
            FontSize = size,
            FontWeight = weight,
            Foreground = new SolidColorBrush(Color.Parse("#28343A")),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(7, 0, 11, 0),
        };

    private static Button CreateButton(string text, Action action)
    {
        var button = new Button
        {
            Content = text,
            MinWidth = 64,
            MinHeight = 30,
            Padding = new Thickness(10, 4),
            Margin = new Thickness(3, 2),
            Background = new SolidColorBrush(Color.Parse("#FFFDF7")),
            BorderBrush = new SolidColorBrush(Color.Parse("#C9C3B6")),
            BorderThickness = new Thickness(1),
        };
        button.Click += (_, _) => action();
        return button;
    }
}
