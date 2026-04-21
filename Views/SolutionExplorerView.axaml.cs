using Avalonia.Controls;
using AvaloniaStudio.ViewModels;

namespace AvaloniaStudio.Views;

public partial class SolutionExplorerView : UserControl
{
    public SolutionExplorerView()
    {
        InitializeComponent();
    }

    private void OnTreeSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (sender is TreeView tree &&
            tree.SelectedItem is SolutionNode node &&
            node.IsFile &&
            DataContext is MainWindowViewModel vm)
        {
            vm.OpenSolutionFile(node);
        }
    }
}
