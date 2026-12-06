using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using Avalonia.Threading;
using TitanControl.ViewModels;
using TitanControl.WebAPI;

namespace TitanControl.Views.Windows;

public partial class DiagnosticsWindow : Window
{
    private readonly DiagnosticsWindowModel _model;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private static readonly IBrush Blue = Brushes.DeepSkyBlue, Green = Brushes.MediumSeaGreen, Amber = Brushes.Orange;

    public DiagnosticsWindow() : this(() => null) { }

    public DiagnosticsWindow(Func<Titan?> getApi)
    {
        InitializeComponent();
        _model = new DiagnosticsWindowModel(getApi);
        DataContext = _model;
        _timer.Tick += OnTick;
        Opened += (_, _) => { Refresh(); _timer.Start(); };
        Closed += (_, _) => { _timer.Stop(); _timer.Tick -= OnTick; };
        SizeChanged += (_, _) => Redraw();
    }

    private void OnTick(object? sender, EventArgs e) => Refresh();
    private void Refresh() { _model.Refresh(); Redraw(); }
    private void Redraw()
    {
        if (_model is null) return;
        var now = DateTimeOffset.UtcNow;
        Draw(LatencyGraph, now, "ms", (s => s.Total, Blue), (s => s.Http, Green), (s => s.Queue, Amber));
        Draw(QueueGraph, now, "items", (s => s.Control, Blue), (s => s.Background, Green));
    }

    private void Draw(Canvas canvas, DateTimeOffset now, string unit, params (Func<DiagnosticsWindowModel.Sample, double?> Read, IBrush Color)[] series)
    {
        canvas.Children.Clear();
        double w = canvas.Bounds.Width, h = canvas.Bounds.Height;
        if (w < 100 || h < 50) return;
        const double left = 58, top = 12, bottom = 23;
        double plotW = w - left - 12, plotH = h - top - bottom;
        var samples = _model.History;
        double max = Math.Max(1, series.SelectMany(s => samples.Select(s.Read)).Where(v => v.HasValue).Select(v => v!.Value).DefaultIfEmpty(0).Max());
        max = Math.Ceiling(max * 1.1);
        for (int i = 0; i <= 4; i++)
        {
            double y = top + plotH * i / 4;
            canvas.Children.Add(new Line { StartPoint = new Point(left, y), EndPoint = new Point(w - 12, y), Stroke = Brushes.SlateGray, Opacity = .35 });
            Label(canvas, $"{max * (4-i)/4:0.#}", 4, y - 8);
        }
        Label(canvas, unit, 4, h - 18); Label(canvas, "-60s", left, h - 19); Label(canvas, "now", w - 35, h - 19);
        foreach (var s in series)
        {
            Point? previous = null;
            foreach (var sample in samples)
            {
                var value = s.Read(sample);
                if (!value.HasValue) { previous = null; continue; }
                double x = left + plotW * Math.Clamp(1 - (now - sample.At).TotalSeconds / 60, 0, 1);
                double y = top + plotH * (1 - Math.Clamp(value.Value / max, 0, 1));
                var point = new Point(x, y);
                if (previous is Point p) canvas.Children.Add(new Line { StartPoint = p, EndPoint = point, Stroke = s.Color, StrokeThickness = 2 });
                previous = point;
                var dot = new Ellipse { Width = 3, Height = 3, Fill = s.Color }; Canvas.SetLeft(dot, x-1.5); Canvas.SetTop(dot, y-1.5); canvas.Children.Add(dot);
            }
        }
    }
    private static void Label(Canvas c, string text, double x, double y)
    {
        var t = new TextBlock { Text = text, FontSize = 10, Foreground = Brushes.LightSlateGray }; Canvas.SetLeft(t,x); Canvas.SetTop(t,y); c.Children.Add(t);
    }
}
