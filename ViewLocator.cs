using System;
using System.Diagnostics.CodeAnalysis;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using AvaloniaStudio.ViewModels;
using AvaloniaStudio.ViewModels.Docks;
using AvaloniaStudio.Views.Docks;

namespace AvaloniaStudio;

[RequiresUnreferencedCode("ViewLocator uses reflection")]
public class ViewLocator : IDataTemplate
{
    public Control? Build(object? param)
    {
        if (param is null) return null;

        // Explicit dock view mappings
        return param switch
        {
            EditorDocumentViewModel  => new EditorDocumentView(),
            SolutionToolViewModel    => new SolutionToolView(),
            PreviewToolViewModel     => new PreviewToolView(),
            ErrorListToolViewModel   => new ErrorListToolView(),
            _ => BuildByConvention(param)
        };
    }

    private Control? BuildByConvention(object param)
    {
        var name = param.GetType().FullName!
            .Replace("ViewModel", "View", StringComparison.Ordinal)
            .Replace(".Docks.", ".", StringComparison.Ordinal);
        var type = Type.GetType(name);
        if (type != null)
            return (Control)Activator.CreateInstance(type)!;
        return new TextBlock { Text = "Not Found: " + name };
    }

    public bool Match(object? data) => data is ViewModelBase || data is Dock.Model.Core.IDockable;
}
