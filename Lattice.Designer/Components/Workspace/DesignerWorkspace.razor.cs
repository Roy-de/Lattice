using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using Lattice.Designer.Components.Canvas;
using Lattice.Designer.Devices.Services.Interfaces;
using Lattice.Designer.Documents.Interfaces;
using Lattice.Designer.History.Interfaces;
using Lattice.Designer.Operations;
using Lattice.Designer.Services;
using Lattice.Designer.State.Interface;
using Lattice.SDUI.Component;
using Lattice.SDUI.Definitions.Components;
using Lattice.SDUI.Registry.Models;
using Lattice.SDUI.Service;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Lattice.Designer.Components.Workspace;

public partial class DesignerWorkspace : IDisposable
{
    [Inject]
    public IDesignerDocumentService DocumentService { get; set; } = default!;

    [Inject]
    public IDesignerHistory History { get; set; } = default!;

    [Inject]
    public IDesignerState DesignerState { get; set; } = default!;

    [Inject]
    public ComponentRegistry Registry { get; set; } = default!;

    [Inject]
    public ComponentTreeService ComponentTree { get; set; } = default!;
    
    [Inject]
    public IDeviceProfileProvider DeviceProfiles { get; set; } = null!;

    private string? _workspaceMessage;
    private const int MinZoomPercent = 25;
    private const int MaxZoomPercent = 200;
    private int _zoomPercent = 100;
    private string _layoutHighlightMode = "automatic";
    private bool _isPaletteExpanded = true;
    private bool _isHierarchyExpanded = true;
    private bool _isInspectorExpanded = true;
    private ComponentDescriptor? _draggedComponent;
    private DesignerCanvas? _designerCanvas;

    private bool IsAnyDialogOpen =>
        _isScreenDialogOpen ||
        _isRenameDialogOpen ||
        _isExportDialogOpen ||
        _isReplaceConfirmationOpen;

    private string SelectedViewportProfileId =>
        DocumentService.CurrentDevice is { } device
            ? DeviceProfiles.GetAll().FirstOrDefault(profile =>
                string.Equals(profile.Id, device.ProfileId, StringComparison.Ordinal) ||
                (device.ProfileId is null && profile.Width == device.Width && profile.Height == device.Height))?.Id
              ?? string.Empty
            : string.Empty;

    private bool IsCustomViewport =>
        DocumentService.CurrentDevice is not null &&
        string.IsNullOrEmpty(SelectedViewportProfileId);

    private string CustomViewportLabel =>
        DocumentService.CurrentDevice is { } device
            ? $"Custom · {device.Width} × {device.Height}"
            : "Custom viewport";

    private void ChangeZoom(int delta)
    {
        SetZoom(_zoomPercent + delta);
    }

    private void SetZoom(int zoomPercent)
    {
        _zoomPercent = Math.Clamp(zoomPercent, MinZoomPercent, MaxZoomPercent);
    }

    private void SetLayoutHighlightMode(ChangeEventArgs args)
    {
        var value = args.Value?.ToString();
        if (value is "automatic" or "selected" or "always" or "off")
            _layoutHighlightMode = value;
    }

    private async Task FitCanvas()
    {
        if (_designerCanvas is not null)
            await _designerCanvas.FitToViewportAsync();
    }

    private void TogglePalette() => _isPaletteExpanded = !_isPaletteExpanded;

    private void ToggleHierarchy() => _isHierarchyExpanded = !_isHierarchyExpanded;

    private void ToggleInspector() => _isInspectorExpanded = !_isInspectorExpanded;

    private void SetDraggedComponent(ComponentDescriptor descriptor)
    {
        _draggedComponent = descriptor;
    }

    private void ClearDraggedComponent()
    {
        _draggedComponent = null;
    }

    private void ShowWorkspaceMessage(string message)
    {
        _workspaceMessage = message;
    }

    private void SelectViewport(ChangeEventArgs args)
    {
        var profileId = args.Value?.ToString();
        if (string.IsNullOrWhiteSpace(profileId))
            return;

        var profile = DeviceProfiles.GetById(profileId);
        if (profile is null)
            return;

        DocumentService.UpdateDevice(profile.ToConfiguration());
        _workspaceMessage = $"Viewport set to {profile.Name} ({profile.Width} × {profile.Height}).";
    }

    private bool CanDuplicateSelectedComponent => CanRemoveSelectedComponent;

    private bool CanRemoveSelectedComponent =>
        DesignerState.CurrentScreen is { } screen &&
        DesignerState.SelectedComponentId is { } selectedId &&
        !string.Equals(
            screen.Root.Id,
            selectedId,
            StringComparison.Ordinal);

    private void RemoveSelectedComponent()
    {
        if (!CanRemoveSelectedComponent ||
            DesignerState.SelectedComponentId is not { } selectedId)
        {
            return;
        }

        try
        {
            History.Execute(new RemoveComponentOperation(DesignerState, selectedId));
            _workspaceMessage = "Component removed.";
        }
        catch (Exception exception)
        {
            _workspaceMessage = $"Could not remove the component: {exception.Message}";
        }
    }

    private void DuplicateSelectedComponent()
    {
        var screen = DesignerState.CurrentScreen;
        var selectedId = DesignerState.SelectedComponentId;

        if (screen is null ||
            selectedId is null ||
            !CanDuplicateSelectedComponent)
        {
            return;
        }

        var location = ComponentTree.FindLocation(screen.Root, selectedId);
        if (location is null || location.Parent is null || location.SlotName is null)
        {
            _workspaceMessage = "Select a nested component to duplicate it.";
            return;
        }

        try
        {
            var duplicate = CloneComponentNode(location.Node);
            var operation = new AddComponentOperation(
                DesignerState,
                Registry,
                location.Parent.Id,
                location.SlotName,
                duplicate,
                location.Index + 1,
                $"Duplicate {location.Node.Component}");

            History.Execute(operation);
            DesignerState.SelectComponent(duplicate.Id);
            _workspaceMessage = "Component duplicated.";
        }
        catch (Exception exception)
        {
            _workspaceMessage = $"Could not duplicate the component: {exception.Message}";
        }
    }

    private static ComponentNode CloneComponentNode(ComponentNode node)
    {
        return new ComponentNode
        {
            Id = Guid.NewGuid().ToString("N"),
            Component = node.Component,
            Properties = node.Properties.ToDictionary(
                property => property.Key,
                property => property.Value?.DeepClone()),
            Slots = node.Slots.ToDictionary(
                slot => slot.Key,
                slot => new ComponentSlot
                {
                    TextContent = slot.Value.TextContent,
                    Children = slot.Value.Children
                        .Select(CloneComponentNode)
                        .ToList()
                }),
            Events = node.Events.ToDictionary(
                componentEvent => componentEvent.Key,
                componentEvent => new ComponentEventDefinition
                {
                    Action = componentEvent.Value.Action,
                    Parameters = (JsonObject)componentEvent.Value.Parameters.DeepClone()
                })
        };
    }
    private void AddComponent(ComponentDescriptor descriptor)
    {
        var screen = DesignerState.CurrentScreen;

        if (screen is null)
        {
            _workspaceMessage = "Create a screen before adding components.";
            return;
        }

        var root = screen.Root;
        var targetParent = root;
        var targetSlot = GetPreferredContentSlot(Registry.Get(root.Component));

        var selectedComponentId = DesignerState.SelectedComponentId;
        if (!string.IsNullOrWhiteSpace(selectedComponentId))
        {
            var selectedNode = ComponentTree.FindNode(
                root,
                selectedComponentId);

            if (selectedNode is not null)
            {
                var selectedSlot = GetPreferredContentSlot(
                    Registry.Get(selectedNode.Component));

                if (selectedSlot is not null)
                {
                    targetParent = selectedNode;
                    targetSlot = selectedSlot;
                }
            }
        }

        if (targetSlot is null)
        {
            _workspaceMessage =
                $"'{root.Component}' does not expose a suitable content slot for new components.";
            return;
        }

        var component = new ComponentNode
        {
            Id = Guid.NewGuid().ToString("N"),
            Component = descriptor.Name
        };

        try
        {
            var operation = new AddComponentOperation(
                DesignerState,
                Registry,
                targetParent.Id,
                targetSlot.Name,
                component);

            History.Execute(operation);
            DesignerState.SelectComponent(component.Id);
            _workspaceMessage = null;
        }
        catch (Exception exception)
        {
            _workspaceMessage =
                $"Could not add '{descriptor.Name}': {exception.Message}";
        }
    }

    private static ComponentParameterDescriptor? GetPreferredContentSlot(
        ComponentDescriptor descriptor)
    {
        var contentSlots = descriptor.Parameters
            .Where(parameter => parameter.Kind == ComponentParameterKind.Content)
            .ToArray();

        return contentSlots.FirstOrDefault(parameter =>
                   string.Equals(
                       parameter.Name,
                       "ChildContent",
                       StringComparison.OrdinalIgnoreCase))
               ?? (contentSlots.Length == 1 ? contentSlots[0] : null);
    }
    private bool _isScreenDialogOpen;
    private bool _isRenameDialogOpen;
    private bool _isExportDialogOpen;
    private bool _isReplaceConfirmationOpen;
    private string? _exportJson;
    private bool _focusExportJson;
    private bool _restoreExportButtonFocus;
    private string _newScreenName = "Untitled Screen";
    private string _renameScreenName = string.Empty;
    private string _selectedRootComponent = string.Empty;
    private string? _screenCreationError;
    private string? _screenRenameError;
    private ElementReference _newScreenButton;
    private ElementReference _renameScreenButton;
    private ElementReference _exportButton;
    private ElementReference _exportJsonInput;
    private ElementReference _screenNameInput;
    private ElementReference _renameScreenNameInput;
    private ElementReference _confirmNewScreenButton;
    private bool _focusScreenNameInput;
    private bool _focusRenameScreenNameInput;
    private bool _focusNewScreenConfirmation;
    private bool _restoreNewScreenButtonFocus;
    private bool _restoreRenameScreenButtonFocus;

    private void OpenRenameScreenDialog()
    {
        var currentName = DocumentService.CurrentDesignerDocument?.Screen.Name;
        if (currentName is null)
            return;

        _renameScreenName = currentName;
        _screenRenameError = null;
        _isRenameDialogOpen = true;
        _focusRenameScreenNameInput = true;
    }

    private void CloseRenameScreenDialog()
    {
        _isRenameDialogOpen = false;
        _screenRenameError = null;
        _restoreRenameScreenButtonFocus = true;
    }

    private void HandleRenameDialogKeyDown(KeyboardEventArgs args)
    {
        if (args.Key == "Escape")
            CloseRenameScreenDialog();
    }

    private void OpenExportDialog()
    {
        try
        {
            _exportJson = DocumentService.ExportJson();
            _isExportDialogOpen = true;
            _focusExportJson = true;
        }
        catch (Exception exception)
        {
            _workspaceMessage = $"The screen could not be exported: {exception.Message}";
        }
    }

    private void CloseExportDialog()
    {
        _isExportDialogOpen = false;
        _restoreExportButtonFocus = true;
    }

    private void HandleExportDialogKeyDown(KeyboardEventArgs args)
    {
        if (args.Key == "Escape")
            CloseExportDialog();
    }

    private void RenameCurrentScreen()
    {
        try
        {
            DocumentService.RenameScreen(_renameScreenName);
            CloseRenameScreenDialog();
        }
        catch (Exception exception)
        {
            _screenRenameError = $"The screen could not be renamed: {exception.Message}";
        }
    }

    private IReadOnlyList<ComponentDescriptor> RootLayoutOptions =>
        Registry.GetAll()
            .Where(component =>
                (string.Equals(component.Category, "Layout", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(component.Category, "Overlays", StringComparison.OrdinalIgnoreCase)) &&
                !component.Name.EndsWith("Item", StringComparison.OrdinalIgnoreCase) &&
                component.Parameters.Any(parameter =>
                    parameter.Kind == ComponentParameterKind.Content &&
                    !parameter.IsRequired) &&
                component.Parameters.All(parameter => !parameter.IsRequired))
            .OrderBy(component => component.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

    private string? SelectedRootLayoutDescription =>
        RootLayoutOptions.FirstOrDefault(rootOption =>
            string.Equals(
                rootOption.Name,
                _selectedRootComponent,
                StringComparison.Ordinal))?.Description;

    private void OpenNewScreenDialog()
    {
        if (DocumentService.HasDocument && DocumentService.IsDirty)
        {
            _isReplaceConfirmationOpen = true;
            _focusNewScreenConfirmation = true;
            return;
        }

        OpenNewScreenDialogCore();
    }

    private void OpenNewScreenDialogCore()
    {
        _newScreenName = "Untitled Screen";
        _screenCreationError = null;

        var layouts = RootLayoutOptions;
        _selectedRootComponent = string.Empty;

        _isScreenDialogOpen = true;
        _focusScreenNameInput = true;
    }

    private void CloseScreenDialog()
    {
        _isScreenDialogOpen = false;
        _screenCreationError = null;
        _restoreNewScreenButtonFocus = true;
    }

    private void HandleScreenDialogKeyDown(KeyboardEventArgs args)
    {
        if (args.Key == "Escape")
            CloseScreenDialog();
    }

    private void ConfirmNewScreenReplacement()
    {
        _isReplaceConfirmationOpen = false;
        OpenNewScreenDialogCore();
    }

    private void CancelNewScreenReplacement()
    {
        _isReplaceConfirmationOpen = false;
        _restoreNewScreenButtonFocus = true;
    }

    private void HandleNewScreenConfirmationKeyDown(KeyboardEventArgs args)
    {
        if (args.Key == "Escape")
            CancelNewScreenReplacement();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_focusScreenNameInput)
        {
            _focusScreenNameInput = false;
            await _screenNameInput.FocusAsync();
            return;
        }

        if (_focusRenameScreenNameInput)
        {
            _focusRenameScreenNameInput = false;
            await _renameScreenNameInput.FocusAsync();
            return;
        }

        if (_focusNewScreenConfirmation)
        {
            _focusNewScreenConfirmation = false;
            await _confirmNewScreenButton.FocusAsync();
            return;
        }

        if (_focusExportJson)
        {
            _focusExportJson = false;
            await _exportJsonInput.FocusAsync();
            return;
        }

        if (_restoreNewScreenButtonFocus)
        {
            _restoreNewScreenButtonFocus = false;
            await _newScreenButton.FocusAsync();
        }

        if (_restoreRenameScreenButtonFocus)
        {
            _restoreRenameScreenButtonFocus = false;
            await _renameScreenButton.FocusAsync();
        }

        if (_restoreExportButtonFocus)
        {
            _restoreExportButtonFocus = false;
            await _exportButton.FocusAsync();
        }
    }
    private void CreateNewScreen()
    {
        var rootDescriptor = RootLayoutOptions.FirstOrDefault(layout =>
            string.Equals(
                layout.Name,
                _selectedRootComponent,
                StringComparison.Ordinal));

        if (rootDescriptor is null)
        {
            _screenCreationError = "Choose an available root layout before creating the screen.";
            return;
        }

        try
        {
            var root = new ComponentNode
            {
                Id = Guid.NewGuid().ToString("N"),
                Component = rootDescriptor.Name
            };

            DocumentService.CreateNew(_newScreenName.Trim(), root);
            CloseScreenDialog();
        }
        catch (Exception exception)
        {
            _screenCreationError = $"The screen could not be created: {exception.Message}";
        }
    }
    private void Export()
    {
        OpenExportDialog();
    }
    
    protected override void OnInitialized()
    {
        DesignerState.StateChanged += HandleDesignerStateChanged;
    }
    private void HandleDesignerStateChanged()
    {
        _ = InvokeAsync(StateHasChanged);
    }

    public void Dispose()
    {
        DesignerState.StateChanged -= HandleDesignerStateChanged;
    }
}
