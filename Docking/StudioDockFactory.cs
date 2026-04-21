using Dock.Avalonia.Controls;
using Dock.Model.Controls;
using Dock.Model.Core;
using Dock.Model.Mvvm;
using Dock.Model.Mvvm.Controls;
using AvaloniaStudio.ViewModels.Docks;
using System.Collections.Generic;
using System;

namespace AvaloniaStudio.Docking;

public class StudioDockFactory : Factory
{
    public override IRootDock CreateLayout()
    {
        // ── Documents (center) ──
        var editorDoc = new EditorDocumentViewModel { Id = "Editor", Title = "DrillView.axaml" };
        var documentDock = new DocumentDock
        {
            Id = "DocumentDock",
            Title = "Documents",
            IsCollapsable = false,
            VisibleDockables = CreateList<IDockable>(editorDoc),
            ActiveDockable = editorDoc,
            CanCreateDocument = false,
        };

        // ── Solution Explorer (left) ──
        var solutionTool = new SolutionToolViewModel { Id = "Solution", Title = "Solution" };
        var leftDock = new ToolDock
        {
            Id = "LeftDock",
            Title = "Left",
            Proportion = 0.20,
            VisibleDockables = CreateList<IDockable>(solutionTool),
            ActiveDockable = solutionTool,
            Alignment = Alignment.Left,
        };

        // ── Preview (right) ──
        var previewTool = new PreviewToolViewModel { Id = "Preview", Title = "Preview" };
        var rightDock = new ToolDock
        {
            Id = "RightDock",
            Title = "Right",
            Proportion = 0.30,
            VisibleDockables = CreateList<IDockable>(previewTool),
            ActiveDockable = previewTool,
            Alignment = Alignment.Right,
        };

        // ── Error List (bottom) ──
        var errorTool = new ErrorListToolViewModel { Id = "ErrorList", Title = "Error List" };
        var bottomDock = new ToolDock
        {
            Id = "BottomDock",
            Title = "Bottom",
            Proportion = 0.20,
            VisibleDockables = CreateList<IDockable>(errorTool),
            ActiveDockable = errorTool,
            Alignment = Alignment.Bottom,
        };

        // ── Layout ──
        var mainLayout = new ProportionalDock
        {
            Id = "MainLayout",
            Orientation = Orientation.Horizontal,
            VisibleDockables = CreateList<IDockable>(
                leftDock,
                new ProportionalDockSplitter { Id = "LS" },
                new ProportionalDock
                {
                    Id = "CenterLayout",
                    Orientation = Orientation.Vertical,
                    VisibleDockables = CreateList<IDockable>(
                        documentDock,
                        new ProportionalDockSplitter { Id = "BS" },
                        bottomDock
                    )
                },
                new ProportionalDockSplitter { Id = "RS" },
                rightDock
            )
        };

        var root = CreateRootDock();
        root.Id = "Root";
        root.Title = "Root";
        root.VisibleDockables = CreateList<IDockable>(mainLayout);
        root.ActiveDockable = mainLayout;
        root.DefaultDockable = mainLayout;
        return root;
    }

    public override void InitLayout(IDockable layout)
    {
        ContextLocator = new Dictionary<string, Func<object?>>
        {
            ["Editor"]    = () => null,
            ["Solution"]  = () => null,
            ["Preview"]   = () => null,
            ["ErrorList"] = () => null,
        };
        HostWindowLocator = new Dictionary<string, Func<IHostWindow?>>
        {
            [nameof(IDockWindow)] = () => new HostWindow()
        };
        DockableLocator = new Dictionary<string, Func<IDockable?>> { };
        base.InitLayout(layout);
    }
}
