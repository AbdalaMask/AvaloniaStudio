using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using AvaloniaStudio.ViewModels;
using System;

namespace AvaloniaStudio.Views;

public partial class PreviewView : UserControl
{
    private MainWindowViewModel? _vm;

    // ── Canvas-level transform ──────────────────────────────────────
    private double _canvasScale = 1.0;
    private double _canvasRotation = 0.0;
    private bool _canvasFlipH = false;
    private bool _canvasFlipV = false;
    private const double ZoomStep = 0.25, ZoomMin = 0.1, ZoomMax = 5.0;

    // ── Selection state ─────────────────────────────────────────────
    private Control? _selectedVisual;
    private double _ctrlW, _ctrlH, _ctrlLeft, _ctrlTop;

    // ── Resize drag state ───────────────────────────────────────────
    private bool _dragging;
    private string _dragHandle = "";
    private Point _dragStart;
    private double _dragStartW, _dragStartH, _dragStartLeft, _dragStartTop;
    private const double H = 5.0;

    // ── Transform panel suppress flag ──────────────────────────────
    private bool _suppressSliders;

    private static readonly string[] AllHandles =
        { "HandleTL","HandleTM","HandleTR","HandleML","HandleMR","HandleBL","HandleBM","HandleBR" };

    public PreviewView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged2;
    }

    // ══ DataContext / Preview update ══════════════════════════════════

    private void OnDataContextChanged2(object? sender, EventArgs e)
    {
        if (_vm != null) _vm.PreviewUpdated -= UpdatePreview;
        _vm = DataContext as MainWindowViewModel;
        if (_vm != null) { _vm.PreviewUpdated += UpdatePreview; _vm.ForcePreviewRefresh(); }
    }

    private void UpdatePreview(Control? control, string? error)
    {
        Dispatcher.UIThread.Post(() =>
        {
            var host = this.FindControl<ContentControl>("PreviewHost");
            var scroll = this.FindControl<ScrollViewer>("PreviewScroll");
            var errOv = this.FindControl<Border>("ErrorOverlay");
            var errTxt = this.FindControl<TextBlock>("ErrorText");
            var clickOv = this.FindControl<Border>("ClickOverlay");

            ClearSelection();

            if (error != null)
            {
                if (errOv != null) errOv.IsVisible = true;
                if (errTxt != null) errTxt.Text = error;
                if (host != null) host.Content = null;
                if (clickOv != null) clickOv.IsVisible = false;
            }
            else
            {
                if (errOv != null) errOv.IsVisible = false;
                if (host != null)
                {
                    host.Content = control;
                    if (control != null && scroll != null)
                    {
                        control.Measure(Size.Infinity);
                        double w = double.IsNaN(control.Width) ? Math.Max(control.DesiredSize.Width, 300) : control.Width;
                        double h = double.IsNaN(control.Height) ? Math.Max(control.DesiredSize.Height, 300) : control.Height;

                        // Give PreviewHost explicit size so content renders fully
                        host.Width = w;
                        host.Height = h;

                        // ScrollViewer viewport: max 700x550, scrolls if content is larger
                        scroll.Width = Math.Min(w + 20, 700);
                        scroll.Height = Math.Min(h + 20, 550);

                        _ctrlLeft = 40; _ctrlTop = 40;

                        if (clickOv != null)
                        {
                            Canvas.SetLeft(clickOv, _ctrlLeft);
                            Canvas.SetTop(clickOv, _ctrlTop);
                            clickOv.Width = scroll.Width;
                            clickOv.Height = scroll.Height;
                        }
                    }
                }
            }
        });
    }

    // ══ Toolbar — canvas transforms ═══════════════════════════════════

    private void OnZoomIn(object? s, Avalonia.Interactivity.RoutedEventArgs e)
    { _canvasScale = Math.Min(_canvasScale + ZoomStep, ZoomMax); ApplyCanvasTransform(); }
    private void OnZoomOut(object? s, Avalonia.Interactivity.RoutedEventArgs e)
    { _canvasScale = Math.Max(_canvasScale - ZoomStep, ZoomMin); ApplyCanvasTransform(); }
    private void OnZoomReset(object? s, Avalonia.Interactivity.RoutedEventArgs e)
    { _canvasScale = 1.0; ApplyCanvasTransform(); }
    private void OnCanvasRotateLeft(object? s, Avalonia.Interactivity.RoutedEventArgs e)
    { _canvasRotation = (_canvasRotation - 90 + 360) % 360; ApplyCanvasTransform(); }
    private void OnCanvasRotateRight(object? s, Avalonia.Interactivity.RoutedEventArgs e)
    { _canvasRotation = (_canvasRotation + 90) % 360; ApplyCanvasTransform(); }
    private void OnCanvasFlipH(object? s, Avalonia.Interactivity.RoutedEventArgs e)
    { _canvasFlipH = !_canvasFlipH; ApplyCanvasTransform(); }
    private void OnCanvasFlipV(object? s, Avalonia.Interactivity.RoutedEventArgs e)
    { _canvasFlipV = !_canvasFlipV; ApplyCanvasTransform(); }
    private void OnCanvasResetAll(object? s, Avalonia.Interactivity.RoutedEventArgs e)
    {
        _canvasScale = 1; _canvasRotation = 0; _canvasFlipH = false; _canvasFlipV = false;
        ApplyCanvasTransform();
    }

    private void ApplyCanvasTransform()
    {
        var wrapper = this.FindControl<Border>("CanvasWrapper");
        if (wrapper == null) return;
        double sx = _canvasFlipH ? -_canvasScale : _canvasScale;
        double sy = _canvasFlipV ? -_canvasScale : _canvasScale;
        var g = new TransformGroup();
        g.Children.Add(new ScaleTransform(sx, sy));
        g.Children.Add(new RotateTransform(_canvasRotation));
        wrapper.RenderTransform = g;
        wrapper.RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative);

        var zl = this.FindControl<TextBlock>("ZoomLabel");
        var rl = this.FindControl<TextBlock>("CanvasRotateLabel");
        if (zl != null) zl.Text = $"{(int)(_canvasScale * 100)}%";
        if (rl != null) rl.Text = $"{(int)_canvasRotation}°";

        var bh = this.FindControl<Button>("BtnFlipH");
        var bv = this.FindControl<Button>("BtnFlipV");
        if (bh != null) bh.Opacity = _canvasFlipH ? 1.0 : 0.55;
        if (bv != null) bv.Opacity = _canvasFlipV ? 1.0 : 0.55;
    }

    // ══ Overlay click → hit-test → select ════════════════════════════

    // Called from ScrollViewer PointerPressed (left click)
    private void OnScrollPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;

        var host = this.FindControl<ContentControl>("PreviewHost");
        if (host?.Content is not Control rootCtrl) return;

        var posInRoot = e.GetPosition(rootCtrl);
        var hit = rootCtrl.InputHitTest(posInRoot) as Control;
        var target = (hit != null && hit != host && hit != rootCtrl) ? hit : rootCtrl;
        SelectVisualControl(target, rootCtrl);
        // Don't handle — let scroll still work for scrolling
    }

    private void OnOverlayPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;

        var host = this.FindControl<ContentControl>("PreviewHost");
        if (host?.Content is not Control rootCtrl) return;

        var posInRoot = e.GetPosition(rootCtrl);
        var hit = rootCtrl.InputHitTest(posInRoot) as Control;
        var target = (hit != null && hit != host && hit != rootCtrl) ? hit : rootCtrl;
        SelectVisualControl(target, rootCtrl);
        e.Handled = true;
    }

    private void OnOverlayContextRequested(object? sender, ContextRequestedEventArgs e)
    {
        var host = this.FindControl<ContentControl>("PreviewHost");
        if (host?.Content is not Control rootCtrl) return;

        var target = _selectedVisual ?? rootCtrl;
        SelectVisualControl(target, rootCtrl);
        e.Handled = true;
    }

    // ══ Select a visual control ═══════════════════════════════════════

    private void SelectVisualControl(Control target, Control root)
    {
        _selectedVisual = target;

        var canvas = this.FindControl<Canvas>("PreviewCanvas");
        if (canvas == null) return;

        // Wait for layout then compute bounds
        Dispatcher.UIThread.Post(() =>
        {
            if (_selectedVisual == null) return;
            var canvas2 = this.FindControl<Canvas>("PreviewCanvas");
            if (canvas2 == null) return;

            var origin = _selectedVisual.TranslatePoint(new Point(0, 0), canvas2);
            if (origin == null) return;

            _ctrlLeft = origin.Value.X;
            _ctrlTop = origin.Value.Y;
            _ctrlW = _selectedVisual.Bounds.Width > 0 ? _selectedVisual.Bounds.Width : (double.IsNaN(_selectedVisual.Width) ? 50 : _selectedVisual.Width);
            _ctrlH = _selectedVisual.Bounds.Height > 0 ? _selectedVisual.Bounds.Height : (double.IsNaN(_selectedVisual.Height) ? 50 : _selectedVisual.Height);

            ShowSelectionBorder();
            ShowTransformPanel(_selectedVisual);
        }, Avalonia.Threading.DispatcherPriority.Render);
    }

    // ══ Selection border + handles ════════════════════════════════════

    private void ShowSelectionBorder()
    {
        var sel = this.FindControl<Border>("SelectionBorder");
        if (sel == null) return;
        Canvas.SetLeft(sel, _ctrlLeft - 1.5);
        Canvas.SetTop(sel, _ctrlTop - 1.5);
        sel.Width = _ctrlW + 3;
        sel.Height = _ctrlH + 3;
        sel.IsVisible = true;
        PlaceHandles();
    }

    private void PlaceHandles()
    {
        double l = _ctrlLeft, t = _ctrlTop, w = _ctrlW, h = _ctrlH;
        Place("HandleTL", l - H, t - H);
        Place("HandleTM", l + w / 2 - H, t - H);
        Place("HandleTR", l + w - H, t - H);
        Place("HandleML", l - H, t + h / 2 - H);
        Place("HandleMR", l + w - H, t + h / 2 - H);
        Place("HandleBL", l - H, t + h - H);
        Place("HandleBM", l + w / 2 - H, t + h - H);
        Place("HandleBR", l + w - H, t + h - H);
        foreach (var n in AllHandles)
        {
            var el = this.FindControl<Ellipse>(n);
            if (el != null) el.IsVisible = true;
        }
    }

    private void Place(string name, double x, double y)
    {
        var el = this.FindControl<Ellipse>(name);
        if (el == null) return;
        Canvas.SetLeft(el, x); Canvas.SetTop(el, y);
    }

    private void ClearSelection()
    {
        _selectedVisual = null;
        var sel = this.FindControl<Border>("SelectionBorder");
        var panel = this.FindControl<Border>("TransformPanel");
        if (sel != null) sel.IsVisible = false;
        if (panel != null) panel.IsVisible = false;
        foreach (var n in AllHandles)
        {
            var el = this.FindControl<Ellipse>(n);
            if (el != null) el.IsVisible = false;
        }
    }

    // ══ Transform Panel ═══════════════════════════════════════════════

    private void ShowTransformPanel(Control target)
    {
        var panel = this.FindControl<Border>("TransformPanel");
        var nameLabel = this.FindControl<TextBlock>("SelectedName");
        if (panel == null) return;

        // Show control type name
        if (nameLabel != null)
            nameLabel.Text = target.GetType().Name;

        // Load current transform values
        _suppressSliders = true;
        double scaleX = 1, scaleY = 1, rotate = 0, skewX = 0, skewY = 0;
        if (target.RenderTransform is TransformGroup tg)
            foreach (var t in tg.Children)
            {
                if (t is ScaleTransform st) { scaleX = st.ScaleX; scaleY = st.ScaleY; }
                if (t is RotateTransform rt) { rotate = rt.Angle; }
                if (t is SkewTransform sk) { skewX = sk.AngleX; skewY = sk.AngleY; }
            }

        SetSlider("SliderScaleX", "LblScaleX", Math.Clamp(scaleX, -3, 3), $"{scaleX:F1}");
        SetSlider("SliderScaleY", "LblScaleY", Math.Clamp(scaleY, -3, 3), $"{scaleY:F1}");
        SetSlider("SliderRotate", "LblRotate", Math.Clamp(rotate, 0, 360), $"{rotate:F0}°");
        SetSlider("SliderSkewX", "LblSkewX", Math.Clamp(skewX, -80, 80), $"{skewX:F0}°");
        SetSlider("SliderSkewY", "LblSkewY", Math.Clamp(skewY, -80, 80), $"{skewY:F0}°");
        _suppressSliders = false;

        panel.IsVisible = true;
    }

    private void SetSlider(string sliderName, string lblName, double value, string text)
    {
        var s = this.FindControl<Slider>(sliderName);
        var l = this.FindControl<TextBlock>(lblName);
        if (s != null) s.Value = value;
        if (l != null) l.Text = text;
    }

    // Called when any transform slider changes
    private void OnTransformSliderChanged(object? sender, RangeBaseValueChangedEventArgs e)
    {
        if (_suppressSliders || _selectedVisual == null) return;

        double scaleX = GetSlider("SliderScaleX", 1);
        double scaleY = GetSlider("SliderScaleY", 1);
        double rotate = GetSlider("SliderRotate", 0);
        double skewX = GetSlider("SliderSkewX", 0);
        double skewY = GetSlider("SliderSkewY", 0);

        var g = new TransformGroup();
        g.Children.Add(new ScaleTransform(scaleX, scaleY));
        g.Children.Add(new SkewTransform(skewX, skewY));
        g.Children.Add(new RotateTransform(rotate));
        _selectedVisual.RenderTransform = g;
        _selectedVisual.RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative);

        // Update labels only
        _suppressSliders = true;
        UpdateLabel("LblScaleX", $"{scaleX:F1}");
        UpdateLabel("LblScaleY", $"{scaleY:F1}");
        UpdateLabel("LblRotate", $"{rotate:F0}°");
        UpdateLabel("LblSkewX", $"{skewX:F0}°");
        UpdateLabel("LblSkewY", $"{skewY:F0}°");
        _suppressSliders = false;
    }

    private void OnResetTransformClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (_selectedVisual == null) return;
        _selectedVisual.RenderTransform = null;
        _suppressSliders = true;
        SetSlider("SliderScaleX", "LblScaleX", 1, "1.0");
        SetSlider("SliderScaleY", "LblScaleY", 1, "1.0");
        SetSlider("SliderRotate", "LblRotate", 0, "0°");
        SetSlider("SliderSkewX", "LblSkewX", 0, "0°");
        SetSlider("SliderSkewY", "LblSkewY", 0, "0°");
        _suppressSliders = false;
    }

    private void OnClosePanelClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        => ClearSelection();

    private double GetSlider(string name, double fallback)
        => this.FindControl<Slider>(name)?.Value ?? fallback;

    private void UpdateLabel(string name, string text)
    {
        var l = this.FindControl<TextBlock>(name);
        if (l != null) l.Text = text;
    }

    // ══ Handle drag — resize ══════════════════════════════════════════

    private void OnHandlePressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Ellipse el || _selectedVisual == null) return;
        _dragging = true;
        _dragHandle = el.Name ?? "";
        _dragStart = e.GetPosition(this.FindControl<Canvas>("PreviewCanvas"));

        // Save current size of the selected control (not the host)
        _dragStartW = _selectedVisual.Bounds.Width > 0 ? _selectedVisual.Bounds.Width : (double.IsNaN(_selectedVisual.Width) ? _ctrlW : _selectedVisual.Width);
        _dragStartH = _selectedVisual.Bounds.Height > 0 ? _selectedVisual.Bounds.Height : (double.IsNaN(_selectedVisual.Height) ? _ctrlH : _selectedVisual.Height);
        _dragStartLeft = _ctrlLeft;
        _dragStartTop = _ctrlTop;

        e.Pointer.Capture(el);
        e.Handled = true;
    }

    private void OnHandleMoved(object? sender, PointerEventArgs e)
    {
        if (!_dragging || _selectedVisual == null) return;
        var canvas = this.FindControl<Canvas>("PreviewCanvas");
        if (canvas == null) return;

        var cur = e.GetPosition(canvas);
        double dx = cur.X - _dragStart.X;
        double dy = cur.Y - _dragStart.Y;

        double newW = _dragStartW, newH = _dragStartH;

        switch (_dragHandle)
        {
            case "HandleBR": newW = Math.Max(20, _dragStartW + dx); newH = Math.Max(20, _dragStartH + dy); break;
            case "HandleBM": newH = Math.Max(20, _dragStartH + dy); break;
            case "HandleBL": newW = Math.Max(20, _dragStartW - dx); newH = Math.Max(20, _dragStartH + dy); break;
            case "HandleTR": newW = Math.Max(20, _dragStartW + dx); newH = Math.Max(20, _dragStartH - dy); break;
            case "HandleTM": newH = Math.Max(20, _dragStartH - dy); break;
            case "HandleTL": newW = Math.Max(20, _dragStartW - dx); newH = Math.Max(20, _dragStartH - dy); break;
            case "HandleML": newW = Math.Max(20, _dragStartW - dx); break;
            case "HandleMR": newW = Math.Max(20, _dragStartW + dx); break;
        }

        // Resize the selected control only — NOT the host
        _selectedVisual.Width = newW;
        _selectedVisual.Height = newH;

        // Update tracked size and recalculate position from canvas
        Dispatcher.UIThread.Post(() =>
        {
            if (_selectedVisual == null) return;
            var host2 = this.FindControl<ContentControl>("PreviewHost");
            var canvas2 = this.FindControl<Canvas>("PreviewCanvas");
            if (host2 == null || canvas2 == null) return;

            var origin = _selectedVisual.TranslatePoint(new Point(0, 0), canvas2);
            if (origin == null) return;
            _ctrlLeft = origin.Value.X;
            _ctrlTop = origin.Value.Y;
            _ctrlW = _selectedVisual.Bounds.Width > 0 ? _selectedVisual.Bounds.Width : newW;
            _ctrlH = _selectedVisual.Bounds.Height > 0 ? _selectedVisual.Bounds.Height : newH;
            ShowSelectionBorder();
        }, Avalonia.Threading.DispatcherPriority.Render);

        e.Handled = true;
    }

    private void OnHandleReleased(object? sender, PointerReleasedEventArgs e)
    {
        _dragging = false;
        e.Pointer.Capture(null);
        e.Handled = true;
    }
}
