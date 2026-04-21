using Avalonia.Controls;
using AvaloniaStudio.ViewModels;

namespace AvaloniaStudio.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        var vm = new MainWindowViewModel();
        DataContext = vm;
        MainWindowViewModel.MainWindowRef = this;
    }
}
