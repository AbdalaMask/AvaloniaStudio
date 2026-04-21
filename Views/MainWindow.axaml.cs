using Avalonia.Controls;
using AvaloniaStudio.ViewModels;

namespace AvaloniaStudio.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainWindowViewModel();
    }
}
