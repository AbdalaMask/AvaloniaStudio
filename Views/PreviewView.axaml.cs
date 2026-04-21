using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using AvaloniaStudio.ViewModels;

namespace AvaloniaStudio.Views;

public partial class PreviewView : UserControl
{
    private MainWindowViewModel? _vm;

    // Transform state
    private double _scale    = 1.0;
    private double _rotation = 0.0;
    private bool   _flipH    = false;
    private bool   _flipV    = false;

    private const double ZoomStep = 0.25;
    private const double ZoomMin  = 0.1;
    private const double ZoomMax  = 5.0;

    public PreviewView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged2;
    }

    // ── DataContext ─────────────────────────────────────────────────
    private void OnDataContextChanged2(object? sender, System.EventArgs e)
    {
        if (_vm != null)
            _vm.PreviewUpdated -= UpdatePreview;

        _vm = DataContext as MainWindowViewModel;

        if (_vm != null)
        {
            _vm.PreviewUpdated += UpdatePreview;
            _vm.ForcePreviewRefresh();
        }
    }

    private void UpdatePreview(Control? control, string? error)
    {
        Dispatcher.UIThread.Post(() =>
        {
            var host    = this.FindControl<ContentControl>("PreviewHost");
            var overlay = this.FindControl<Border>("ErrorOverlay");
            var errTxt  = this.FindControl<TextBlock>("ErrorText");

            if (error != null)
            {
                if (overlay != null) overlay.IsVisible = true;
                if (errTxt  != null) errTxt.Text = error;
                if (host    != null) host.Content = null;
            }
            else
            {
                if (overlay != null) overlay.IsVisible = false;
                if (host    != null) host.Content = control;
            }
        });
    }

    // ── Zoom ────────────────────────────────────────────────────────
    private void OnZoomIn(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        _scale = System.Math.Min(_scale + ZoomStep, ZoomMax);
        ApplyTransform();
    }

    private void OnZoomOut(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        _scale = System.Math.Max(_scale - ZoomStep, ZoomMin);
        ApplyTransform();
    }

    private void OnZoomReset(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        _scale = 1.0;
        ApplyTransform();
    }

    // ── Rotation ────────────────────────────────────────────────────
    private void OnRotateLeft(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        _rotation = (_rotation - 90 + 360) % 360;
        ApplyTransform();
    }

    private void OnRotateRight(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        _rotation = (_rotation + 90) % 360;
        ApplyTransform();
    }

    // ── Flip ────────────────────────────────────────────────────────
    private void OnFlipH(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        _flipH = !_flipH;
        ApplyTransform();
    }

    private void OnFlipV(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        _flipV = !_flipV;
        ApplyTransform();
    }

    // ── Reset All ───────────────────────────────────────────────────
    private void OnResetAll(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        _scale    = 1.0;
        _rotation = 0.0;
        _flipH    = false;
        _flipV    = false;
        ApplyTransform();
    }

    // ── Apply combined transform ────────────────────────────────────
    private void ApplyTransform()
    {
        var wrapper = this.FindControl<Border>("TransformWrapper");
        if (wrapper == null) return;

        var group = new TransformGroup();

        // Scale (zoom + flip)
        double sx = _flipH ? -_scale : _scale;
        double sy = _flipV ? -_scale : _scale;
        group.Children.Add(new ScaleTransform(sx, sy));

        // Rotation
        group.Children.Add(new RotateTransform(_rotation));

        wrapper.RenderTransform = group;
        wrapper.RenderTransformOrigin = new Avalonia.RelativePoint(0.5, 0.5,
            Avalonia.RelativeUnit.Relative);

        // Update labels
        var zoomLabel   = this.FindControl<TextBlock>("ZoomLabel");
        var rotateLabel = this.FindControl<TextBlock>("RotateLabel");

        if (zoomLabel   != null) zoomLabel.Text   = $"{(int)(_scale * 100)}%";
        if (rotateLabel != null) rotateLabel.Text = $"{(int)_rotation}°";

        // Highlight active flip buttons
        var btnFlipH = this.FindControl<Button>("BtnFlipH");
        var btnFlipV = this.FindControl<Button>("BtnFlipV");
        if (btnFlipH != null) btnFlipH.Opacity = _flipH ? 1.0 : 0.5;
        if (btnFlipV != null) btnFlipV.Opacity = _flipV ? 1.0 : 0.5;
    }
}
