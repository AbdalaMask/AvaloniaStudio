using Dock.Model.Mvvm.Controls;

namespace AvaloniaStudio.ViewModels.Docks;

public class EditorDocumentViewModel : Document
{
    public string Content { get; set; } = "";
    public string FilePath { get; set; } = "";
}
