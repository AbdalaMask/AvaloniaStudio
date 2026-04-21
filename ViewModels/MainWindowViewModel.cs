using Avalonia.Controls;
using AvaloniaStudio.Docking;
using CommunityToolkit.Mvvm.ComponentModel;
using Dock.Model.Controls;
using Dock.Model.Core;
using Dock.Model.Mvvm.Controls;
using System;
using System.Collections.ObjectModel;
using System.Linq;

namespace AvaloniaStudio.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    [ObservableProperty] private string _editorText = "";
    [ObservableProperty] private string _activeFilePath = "";
    [ObservableProperty] private string _previewStatus = "OK";

    public ObservableCollection<ErrorItem> Errors { get; } = new();
    public ObservableCollection<TabItem> OpenTabs { get; } = new();
    public ObservableCollection<SolutionNode> SolutionTree { get; } = new();

    public event Action<string>? EditorTextChanged;
    public event Action<Control?, string?>? PreviewUpdated;

    private readonly XamlPreviewService _previewService = new();
    private readonly StudioDockFactory _dockFactory = new();

    [ObservableProperty] private IRootDock? _dockLayout;

    public MainWindowViewModel()
    {
        LoadSampleSolution();
        Errors.Add(new ErrorItem
        {
            Code = "CS0618",
            Message = "'Avalonia.Controls.TextBox.Watermark' is obsolete: 'Use PlaceholderText instead.'.",
            Location = "AvaloniaChess.csproj  /Users/michaeljames/Documents/Github/AvaloniaChess/AvaloniaChess/Views/DrillView.axaml (73,24)"
        });

        // Initialize dock layout
        DockLayout = _dockFactory.CreateLayout();
        _dockFactory.InitLayout(DockLayout);

        OpenFile("DrillView.axaml", GetDrillViewXaml());
    }

    private string GetDrillViewXaml() => """
        <UserControl xmlns="https://github.com/avaloniaui"
                     xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                     Background="#05081E">
            <Grid Background="#05081E">
                <Grid.RowDefinitions>
                    <RowDefinition Height="Auto"/>
                    <RowDefinition Height="*"/>
                    <RowDefinition Height="Auto"/>
                </Grid.RowDefinitions>
                <StackPanel Grid.Row="0" Margin="32,32,32,0">
                    <StackPanel Orientation="Horizontal" Spacing="8" Margin="0,0,0,16">
                        <Border Width="28" Height="28" CornerRadius="6" Background="#2563EB"/>
                        <Border Width="28" Height="28" CornerRadius="6" Background="#1E3A5F"/>
                    </StackPanel>
                    <TextBlock Text="DrillView.axaml" FontSize="26" FontWeight="Bold" Foreground="#FFFFFF" Margin="0,0,0,32"/>
                </StackPanel>
                <ScrollViewer Grid.Row="1" Margin="32,0">
                    <StackPanel Spacing="16">
                        <Border Background="#0D1B3E" CornerRadius="12" Padding="20,16" MinHeight="80">
                            <TextBlock Text="Position" Foreground="#8899BB" FontSize="14"/>
                        </Border>
                        <StackPanel Spacing="8">
                            <TextBlock Text="Your candidate moves:" Foreground="#FFFFFF" FontSize="14" FontWeight="SemiBold"/>
                            <Border Background="#0D1B3E" CornerRadius="10" Padding="16,12">
                                <TextBlock Text="Type your candidate moves here..." Foreground="#4A5A7A" FontSize="13" FontStyle="Italic"/>
                            </Border>
                        </StackPanel>
                        <Button Content="Reveal Solution" Background="#FFFFFF" Foreground="#555555"
                                Padding="20,10" CornerRadius="8" FontSize="13" HorizontalAlignment="Left" BorderThickness="0"/>
                        <Border Background="#0D3320" CornerRadius="12" Padding="20,16" MinHeight="100">
                            <TextBlock Text="Solution" Foreground="#4ADE80" FontSize="14" FontWeight="SemiBold"/>
                        </Border>
                        <Border Background="#1A0A2E" CornerRadius="10" Padding="16,12">
                            <TextBlock Text="Practice this habit in your next game. Small, repeated effort builds lasting improvement."
                                       Foreground="#A78BFA" FontSize="12" FontStyle="Italic" TextWrapping="Wrap"/>
                        </Border>
                    </StackPanel>
                </ScrollViewer>
                <StackPanel Grid.Row="2" Orientation="Horizontal" HorizontalAlignment="Center" Spacing="16" Margin="32,24,32,32">
                    <Button Content="Back" Background="#FFFFFF" Foreground="#555555" Padding="28,10" CornerRadius="8" FontSize="13" BorderThickness="0" MinWidth="100"/>
                    <Button Content="Next Drill" Background="#FFFFFF" Foreground="#AAAAAA" Padding="28,10" CornerRadius="8" FontSize="13" BorderThickness="0" MinWidth="100"/>
                </StackPanel>
            </Grid>
        </UserControl>
        """;

    public void NotifyEditorTextChanged(string text)
    {
        EditorText = text;
        UpdatePreview(text);
    }

    public void ForcePreviewRefresh()
    {
        UpdatePreview(EditorText);
    }

    private void UpdatePreview(string xaml)
    {
        var (control, error) = _previewService.Render(xaml);
        Errors.Clear();
        if (error != null)
        {
            PreviewStatus = "Error";
            Errors.Add(new ErrorItem { Code = "XAML", Message = error, Location = ActiveFilePath });
        }
        else
        {
            PreviewStatus = "OK";
        }
        PreviewUpdated?.Invoke(control, error);
    }

    public void OpenFile(string name, string content)
    {
        ActiveFilePath = name;
        var existing = OpenTabs.FirstOrDefault(t => t.Name == name);
        if (existing == null)
        {
            foreach (var t in OpenTabs) t.IsActive = false;
            OpenTabs.Add(new TabItem { Name = name, IsActive = true });
        }
        else
        {
            foreach (var t in OpenTabs) t.IsActive = false;
            existing.IsActive = true;
        }
        EditorText = content;
        EditorTextChanged?.Invoke(content);
        UpdatePreview(content);
    }

    private void LoadSampleSolution()
    {
        SolutionTree.Add(new SolutionNode
        {
            Name = "AvaloniaChess", Icon = "⊞", Badge = "(1 project)",
            Children = new ObservableCollection<SolutionNode>
            {
                new SolutionNode { Name = "AvaloniaChess", Icon = "◻", Badge = "net10.0",
                    Children = new ObservableCollection<SolutionNode>
                    {
                        new SolutionNode { Name = "Dependencies", Icon = "⚙" },
                        new SolutionNode { Name = "Assets",       Icon = "📁" },
                        new SolutionNode { Name = "Controls",     Icon = "📁" },
                        new SolutionNode { Name = "Converters",   Icon = "📁" },
                        new SolutionNode { Name = "Mcp",          Icon = "📁" },
                        new SolutionNode { Name = "Models",       Icon = "📁" },
                        new SolutionNode { Name = "Services",     Icon = "📁" },
                        new SolutionNode { Name = "ViewModels",   Icon = "📁" },
                        new SolutionNode { Name = "Views", Icon = "📁",
                            Children = new ObservableCollection<SolutionNode>
                            {
                                new SolutionNode { Name = "AboutWindow.axaml",    Icon = "📄" },
                                new SolutionNode { Name = "DebriefView.axaml",    Icon = "📄" },
                                new SolutionNode { Name = "DrillBrowserView.axaml", Icon = "📄" },
                                new SolutionNode { Name = "DrillView.axaml",      Icon = "📄" },
                                new SolutionNode { Name = "FenDialog.axaml",      Icon = "📄" },
                                new SolutionNode { Name = "GameView.axaml",       Icon = "📄" },
                                new SolutionNode { Name = "MainWindow.axaml",     Icon = "📄" },
                                new SolutionNode { Name = "NewGameView.axaml",    Icon = "📄" },
                                new SolutionNode { Name = "SettingsView.axaml",   Icon = "📄" },
                                new SolutionNode { Name = "SkillProfileView.axaml", Icon = "📄" },
                            }
                        },
                        new SolutionNode { Name = "App.axaml",              Icon = "📄" },
                        new SolutionNode { Name = "app.manifest",           Icon = "📄" },
                        new SolutionNode { Name = "AvaloniaChess.csproj",   Icon = "⚙" },
                        new SolutionNode { Name = "AvaloniaChess.parcel",   Icon = "📄" },
                        new SolutionNode { Name = "Program.cs",             Icon = "📄" },
                        new SolutionNode { Name = "ViewLocator.cs",         Icon = "📄" },
                    }
                }
            }
        });
    }
}

public partial class TabItem : ObservableObject
{
    [ObservableProperty] private string _name = "";
    [ObservableProperty] private bool _isActive;
}

public class ErrorItem
{
    public string Code { get; set; } = "";
    public string Message { get; set; } = "";
    public string Location { get; set; } = "";
}

public class SolutionNode
{
    public string Name { get; set; } = "";
    public string Icon { get; set; } = "";
    public string Badge { get; set; } = "";
    public bool HasBadge => !string.IsNullOrEmpty(Badge);
    public ObservableCollection<SolutionNode> Children { get; set; } = new();
}
