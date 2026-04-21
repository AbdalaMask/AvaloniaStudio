using Avalonia.Controls;
using System;

namespace AvaloniaStudio;

public class XamlPreviewService
{
    public (Control? control, string? error) Render(string xaml)
    {
        if (string.IsNullOrWhiteSpace(xaml))
            return (null, null);
        try
        {
            var trimmed = xaml.TrimStart();

            // If it's a Window, extract its Content
            if (trimmed.StartsWith("<Window"))
            {
                var win = Avalonia.Markup.Xaml.AvaloniaRuntimeXamlLoader.Parse<Window>(xaml);
                var content = win.Content as Control ?? new TextBlock { Text = "(Window has no content)" };
                win.Content = null; // detach from window
                return (content, null);
            }

            // If it's a UserControl, return directly
            if (trimmed.StartsWith("<UserControl"))
            {
                var uc = Avalonia.Markup.Xaml.AvaloniaRuntimeXamlLoader.Parse<UserControl>(xaml);
                return (uc, null);
            }

            // Otherwise wrap in UserControl
            var wrapped = $"<UserControl xmlns=\"https://github.com/avaloniaui\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\">{xaml}</UserControl>";
            var control = Avalonia.Markup.Xaml.AvaloniaRuntimeXamlLoader.Parse<UserControl>(wrapped);
            return (control, null);
        }
        catch (Exception ex)
        {
            return (null, ex.Message);
        }
    }
}
