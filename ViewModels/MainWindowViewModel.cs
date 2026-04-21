using Avalonia.Controls;
using Avalonia.Platform.Storage;
using AvaloniaStudio.Docking;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dock.Model.Controls;
using Dock.Model.Core;
using Dock.Model.Mvvm.Controls;
using AvaloniaStudio.ViewModels.Docks;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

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
    private DocumentDock? _documentDock;

    // Reference to the main window for file dialogs
    public static Window? MainWindowRef { get; set; }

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

        // Find the DocumentDock
        _documentDock = FindDocumentDock(DockLayout);

        // Listen for active tab changes
        if (_documentDock != null)
            _documentDock.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(DocumentDock.ActiveDockable) &&
                    _documentDock.ActiveDockable is EditorDocumentViewModel activeDoc)
                {
                    SwitchToDocument(activeDoc);
                }
            };

        OpenFile("DrillView.axaml", GetDrillViewXaml());
    }

    private DocumentDock? FindDocumentDock(IDockable? dockable)
    {
        if (dockable is DocumentDock dd) return dd;
        if (dockable is IDock dock)
            foreach (var child in dock.VisibleDockables ?? Enumerable.Empty<IDockable>())
            {
                var found = FindDocumentDock(child);
                if (found != null) return found;
            }
        return null;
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

    [RelayCommand]
    private async Task OpenFilePicker()
    {
        if (MainWindowRef == null) return;
        var files = await MainWindowRef.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "فتح صفحة XAML",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("XAML Files") { Patterns = new[] { "*.axaml", "*.xaml" } },
                new FilePickerFileType("All Files")  { Patterns = new[] { "*.*" } }
            }
        });

        if (files.Count > 0)
        {
            var path = files[0].TryGetLocalPath();
            if (path != null)
            {
                var content = await File.ReadAllTextAsync(path);
                OpenFile(Path.GetFileName(path), content);
            }
        }
    }

    [RelayCommand]
    private async Task OpenProject()
    {
        if (MainWindowRef == null) return;
        var folders = await MainWindowRef.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "فتح مشروع",
            AllowMultiple = false
        });

        if (folders.Count > 0)
        {
            var folderPath = folders[0].TryGetLocalPath();
            if (folderPath != null)
                LoadProjectFromFolder(folderPath);
        }
    }

    public void OpenSolutionFile(SolutionNode node)
    {
        if (node.FilePath != null && File.Exists(node.FilePath))
        {
            var content = File.ReadAllText(node.FilePath);
            OpenFile(node.Name, content);
        }
    }

    private void LoadProjectFromFolder(string folderPath)
    {
        SolutionTree.Clear();
        var dirInfo = new DirectoryInfo(folderPath);
        var root = new SolutionNode
        {
            Name = dirInfo.Name,
            Icon = "⊞",
            Badge = "(project)",
            Children = BuildTree(dirInfo)
        };
        SolutionTree.Add(root);
    }

    private ObservableCollection<SolutionNode> BuildTree(DirectoryInfo dir)
    {
        var nodes = new ObservableCollection<SolutionNode>();

        // Folders first
        foreach (var sub in dir.GetDirectories().OrderBy(d => d.Name))
        {
            if (sub.Name.StartsWith(".") || sub.Name == "bin" || sub.Name == "obj") continue;
            nodes.Add(new SolutionNode
            {
                Name = sub.Name,
                Icon = "📁",
                Children = BuildTree(sub)
            });
        }

        // Files
        foreach (var file in dir.GetFiles().OrderBy(f => f.Name))
        {
            nodes.Add(new SolutionNode
            {
                Name = file.Name,
                Icon = GetFileIcon(file.Extension),
                FilePath = file.FullName
            });
        }

        return nodes;
    }

    private static string GetFileIcon(string ext) => ext.ToLower() switch
    {
        ".axaml" or ".xaml" => "📄",
        ".cs"               => "📝",
        ".csproj" or ".slnx" or ".sln" => "⚙",
        ".json"             => "{}",
        ".md"               => "📋",
        _                   => "📄"
    };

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

        // Check if already open in dock
        if (_documentDock?.VisibleDockables != null)
        {
            var existing = _documentDock.VisibleDockables
                .OfType<EditorDocumentViewModel>()
                .FirstOrDefault(d => d.Title == name);

            if (existing != null)
            {
                // Just activate it and load content
                _documentDock.ActiveDockable = existing;
                existing.Content = content;
                EditorText = content;
                EditorTextChanged?.Invoke(content);
                UpdatePreview(content);
                return;
            }
        }

        // Create new document tab
        var doc = new EditorDocumentViewModel
        {
            Id = Guid.NewGuid().ToString(),
            Title = name,
            Content = content,
            FilePath = name
        };

        if (_documentDock != null)
        {
            _dockFactory.AddDockable(_documentDock, doc);
            _dockFactory.SetActiveDockable(doc);
            _dockFactory.SetFocusedDockable(_documentDock, doc);
        }

        // Update shared editor state
        EditorText = content;
        EditorTextChanged?.Invoke(content);
        UpdatePreview(content);

        // Track in OpenTabs
        var existing2 = OpenTabs.FirstOrDefault(t => t.Name == name);
        if (existing2 == null)
        {
            foreach (var t in OpenTabs) t.IsActive = false;
            OpenTabs.Add(new TabItem { Name = name, IsActive = true });
        }
        else
        {
            foreach (var t in OpenTabs) t.IsActive = false;
            existing2.IsActive = true;
        }
    }

    // Called when a document tab becomes active — loads its content into the editor
    public void LoadDocumentContent(EditorDocumentViewModel doc)
    {
        if (EditorText == doc.Content) return;
        ActiveFilePath = doc.FilePath;
        EditorText = doc.Content;
        EditorTextChanged?.Invoke(doc.Content);
        UpdatePreview(doc.Content);
    }

    private void SwitchToDocument(EditorDocumentViewModel doc)
    {
        ActiveFilePath = doc.FilePath;
        EditorText = doc.Content;
        EditorTextChanged?.Invoke(doc.Content);
        UpdatePreview(doc.Content);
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
    public string? FilePath { get; set; }
    public bool HasBadge => !string.IsNullOrEmpty(Badge);
    public bool IsFile => FilePath != null;
    public ObservableCollection<SolutionNode> Children { get; set; } = new();
}
