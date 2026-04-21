using Avalonia.Controls;
using Avalonia.VisualTree;
using AvaloniaStudio.ViewModels;
using AvaloniaStudio.ViewModels.Docks;
using System;

namespace AvaloniaStudio.Views.Docks;

public partial class EditorDocumentView : UserControl
{
    private MainWindowViewModel? _mainVm;
    private EditorDocumentViewModel? _docVm;

    public EditorDocumentView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        AttachedToVisualTree += OnAttached;
    }

    private void OnAttached(object? sender, Avalonia.VisualTreeAttachmentEventArgs e)
    {
        _mainVm = this.FindAncestorOfType<Window>()?.DataContext as MainWindowViewModel;
        if (_mainVm != null)
        {
            var editorView = this.FindControl<Views.XamlEditorView>("EditorView");
            if (editorView != null)
                editorView.DataContext = _mainVm;

            // Keep doc content in sync when user types
            _mainVm.EditorTextChanged += OnEditorTextChanged;
        }
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        _docVm = DataContext as EditorDocumentViewModel;
    }

    private void OnEditorTextChanged(string text)
    {
        if (_docVm != null && _mainVm?.ActiveFilePath == _docVm.FilePath)
            _docVm.Content = text;
    }

    protected override void OnDetachedFromVisualTree(Avalonia.VisualTreeAttachmentEventArgs e)
    {
        if (_mainVm != null)
            _mainVm.EditorTextChanged -= OnEditorTextChanged;
        base.OnDetachedFromVisualTree(e);
    }
}
