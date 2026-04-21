using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using AvaloniaEdit;
using AvaloniaEdit.Folding;
using AvaloniaEdit.Highlighting;
using AvaloniaEdit.Highlighting.Xshd;
using AvaloniaEdit.Rendering;
using AvaloniaStudio.ViewModels;
using System;
using System.Reflection;
using System.Xml;

namespace AvaloniaStudio.Views;

public partial class XamlEditorView : UserControl
{
    private TextEditor? _editor;
    private MainWindowViewModel? _vm;
    private FoldingManager? _foldingManager;
    private XmlFoldingStrategy? _foldingStrategy;
    private DispatcherTimer? _foldingTimer;

    public XamlEditorView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged2;
    }

    protected override void OnAttachedToVisualTree(Avalonia.VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (_editor == null) CreateEditor();
    }

    private IHighlightingDefinition? LoadXamlHighlighting()
    {
        try
        {
            var asm = Assembly.GetExecutingAssembly();
            using var stream = asm.GetManifestResourceStream("AvaloniaStudio.Assets.XamlHighlighting.xshd");
            if (stream != null)
            {
                using var reader = new XmlTextReader(stream);
                return HighlightingLoader.Load(reader, HighlightingManager.Instance);
            }
        }
        catch { }
        return HighlightingManager.Instance.GetDefinitionByExtension(".xml");
    }

    private void CreateEditor()
    {
        _editor = new TextEditor
        {
            FontFamily = new FontFamily("Cascadia Code, Consolas, Courier New"),
            FontSize = 13,
            Background = new SolidColorBrush(Color.Parse("#FFFFFF")),
            Foreground = new SolidColorBrush(Color.Parse("#000000")),
            ShowLineNumbers = true,
            WordWrap = false,
            SyntaxHighlighting = LoadXamlHighlighting(),
            Options = new AvaloniaEdit.TextEditorOptions
            {
                ConvertTabsToSpaces = true,
                IndentationSize = 4,
                ShowBoxForControlCharacters = false,
                HighlightCurrentLine = true,
                EnableHyperlinks = false,
                EnableEmailHyperlinks = false,
            },
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
        };

        // Line numbers color - dim gray
        _editor.LineNumbersForeground = new SolidColorBrush(Color.Parse("#999999"));

        // Current line highlight
        _editor.TextArea.TextView.BackgroundRenderers.Add(
            new CurrentLineHighlightRenderer(_editor));

        // Indentation guides
        _editor.TextArea.TextView.BackgroundRenderers.Add(
            new IndentationHighlightRenderer(_editor));

        // Setup XML folding
        _foldingManager = FoldingManager.Install(_editor.TextArea);
        _foldingStrategy = new XmlFoldingStrategy();

        // Update folding on text change with debounce
        _foldingTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _foldingTimer.Tick += (_, _) =>
        {
            _foldingTimer.Stop();
            UpdateFolding();
        };

        _editor.TextChanged += (s, e) =>
        {
            _foldingTimer.Stop();
            _foldingTimer.Start();
            if (_vm != null) _vm.NotifyEditorTextChanged(_editor.Text);
        };

        var host = this.FindControl<ContentControl>("EditorHost");
        if (host != null) host.Content = _editor;

        if (_vm != null)
        {
            _editor.Text = _vm.EditorText;
            UpdateFolding();
        }
    }

    private void UpdateFolding()
    {
        if (_foldingManager != null && _foldingStrategy != null && _editor != null)
        {
            try { _foldingStrategy.UpdateFoldings(_foldingManager, _editor.Document); }
            catch { }
        }
    }

    private void OnDataContextChanged2(object? sender, EventArgs e)
    {
        if (_vm != null)
            _vm.EditorTextChanged -= OnExternalTextChange;

        _vm = DataContext as MainWindowViewModel;

        if (_vm != null)
        {
            _vm.EditorTextChanged += OnExternalTextChange;
            if (_editor != null)
            {
                _editor.Text = _vm.EditorText;
                UpdateFolding();
            }
        }
    }

    private void OnExternalTextChange(string text)
    {
        if (_editor != null && _editor.Text != text)
        {
            _editor.Text = text;
            UpdateFolding();
        }
    }
}

// ── Current Line Highlight ──────────────────────────────────────────
public class CurrentLineHighlightRenderer : IBackgroundRenderer
{
    private readonly TextEditor _editor;
    public KnownLayer Layer => KnownLayer.Background;

    public CurrentLineHighlightRenderer(TextEditor editor) => _editor = editor;

    public void Draw(TextView textView, DrawingContext drawingContext)
    {
        if (_editor.TextArea.Selection.IsEmpty)
        {
            var line = _editor.Document.GetLineByOffset(_editor.CaretOffset);
            var segment = BackgroundGeometryBuilder.GetRectsForSegment(textView, line);
            foreach (var rect in segment)
            {
                var fullRect = new Avalonia.Rect(0, rect.Y, textView.Bounds.Width, rect.Height);
                drawingContext.DrawRectangle(
                    new SolidColorBrush(Color.Parse("#E8F4FF")),
                    null,
                    fullRect);
            }
        }
    }
}

// ── Indentation Guides ──────────────────────────────────────────────
public class IndentationHighlightRenderer : IBackgroundRenderer
{
    private readonly TextEditor _editor;
    public KnownLayer Layer => KnownLayer.Background;

    public IndentationHighlightRenderer(TextEditor editor) => _editor = editor;

    public void Draw(TextView textView, DrawingContext drawingContext)
    {
        var pen = new Pen(new SolidColorBrush(Color.Parse("#D0D0D0")), 1)
        {
            DashStyle = new DashStyle(new double[] { 1, 3 }, 0)
        };

        foreach (var line in textView.VisualLines)
        {
            var docLine = line.FirstDocumentLine;
            var text = _editor.Document.GetText(docLine.Offset, docLine.Length);
            int indent = 0;
            foreach (char c in text)
            {
                if (c == ' ') indent++;
                else break;
            }

            int indentSize = _editor.Options.IndentationSize;
            double charWidth = textView.WideSpaceWidth;

            for (int i = indentSize; i < indent; i += indentSize)
            {
                double x = i * charWidth;
                double y1 = line.VisualTop - textView.ScrollOffset.Y;
                double y2 = y1 + line.Height;
                drawingContext.DrawLine(pen,
                    new Avalonia.Point(x, y1),
                    new Avalonia.Point(x, y2));
            }
        }
    }
}
