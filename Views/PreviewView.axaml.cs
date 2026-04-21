using Avalonia.Controls;
using Avalonia.Threading;
using AvaloniaStudio.ViewModels;

namespace AvaloniaStudio.Views;

public partial class PreviewView : UserControl
{
    private MainWindowViewModel? _vm;

    public PreviewView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged2;
    }

    private void OnDataContextChanged2(object? sender, System.EventArgs e)
    {
        if (_vm != null)
            _vm.PreviewUpdated -= UpdatePreview;

        _vm = DataContext as MainWindowViewModel;

        if (_vm != null)
        {
            _vm.PreviewUpdated += UpdatePreview;
            // Trigger initial preview
            _vm.ForcePreviewRefresh();
        }
    }

    private void UpdatePreview(Control? control, string? error)
    {
        Dispatcher.UIThread.Post(() =>
        {
            var host = this.FindControl<ContentControl>("PreviewHost");
            var overlay = this.FindControl<Border>("ErrorOverlay");
            var errorText = this.FindControl<TextBlock>("ErrorText");

            if (error != null)
            {
                if (overlay != null) overlay.IsVisible = true;
                if (errorText != null) errorText.Text = error;
                if (host != null) host.Content = null;
            }
            else
            {
                if (overlay != null) overlay.IsVisible = false;
                if (host != null) host.Content = control;
            }
        });
    }
}
