using Lattice.Designer.Documents.Interfaces;
using Lattice.Designer.Documents.Models;
using Lattice.Designer.Devices.Models;
using Lattice.Designer.History.Interfaces;
using Lattice.Designer.State.Interface;
using Lattice.SDUI.Definitions;
using Lattice.SDUI.Definitions.Components;
using Lattice.SDUI.Serialization;
using Lattice.SDUI.Validation;

namespace Lattice.Designer.Documents.Services;

public sealed class DesignerDocumentService : IDesignerDocumentService, IDisposable
{
    private readonly IDesignerState _state;
    private readonly IDesignerHistory _history;
    private readonly ScreenDefinitionValidator _validator;
    private readonly ScreenDefinitionSerializer _serializer;

    private DesignerDocument? _document;

    private string? _savedSnapshot;
    private bool _changingDocument;
    private bool _disposed;

    // Existing API: still exposes the SDUI screen.
    public ScreenDefinition? CurrentDocument =>
        _state.CurrentScreen;

    // New API: exposes the complete designer document.
    public DesignerDocument? CurrentDesignerDocument =>
        _document;

    public DeviceConfiguration? CurrentDevice =>
        _document?.Device;

    public bool HasDocument =>
        CurrentDocument is not null;

    public bool IsDirty =>
        HasDocument &&
        !string.Equals(
            CreateSnapshot(),
            _savedSnapshot,
            StringComparison.Ordinal);

    public event Action? DocumentChanged;
    public event Action? DirtyStateChanged;

    public DesignerDocumentService(
        IDesignerState state,
        IDesignerHistory history,
        ScreenDefinitionValidator validator,
        ScreenDefinitionSerializer serializer)
    {
        _state = state ?? throw new ArgumentNullException(nameof(state));
        _history = history ?? throw new ArgumentNullException(nameof(history));
        _validator = validator ?? throw new ArgumentNullException(nameof(validator));
        _serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));

        _state.StateChanged += OnStateChanged;
    }

    // --------------------------------------------------
    // Document creation
    // --------------------------------------------------

    public void CreateNew(
        string name,
        ComponentNode root,
        DeviceConfiguration? device = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(root);

        var screen = new ScreenDefinition
        {
            Id = Guid.NewGuid().ToString("N"),
            Name = name,
            Root = root
        };

        var document = new DesignerDocument
        {
            Screen = screen,
            Device = device ?? new DeviceConfiguration()
        };

        Open(document);
    }

    // --------------------------------------------------
    // Document opening
    // --------------------------------------------------

    // Maintains compatibility with existing callers.
    public void Open(ScreenDefinition screen)
    {
        ArgumentNullException.ThrowIfNull(screen);

        Open(new DesignerDocument
        {
            Screen = screen,
            Device = new DeviceConfiguration()
        });
    }

    public void Open(DesignerDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(document.Screen);
        ArgumentNullException.ThrowIfNull(document.Device);

        ValidateOrThrow(document.Screen);
        ValidateDevice(document.Device);

        ChangeDocument(() =>
        {
            _document = document;

            _state.SetScreen(document.Screen);

            _history.Clear();
        });

        DocumentChanged?.Invoke();
    }

    // --------------------------------------------------
    // Document replacement
    // --------------------------------------------------

    public void Replace(ScreenDefinition screen)
    {
        ArgumentNullException.ThrowIfNull(screen);

        if (!HasDocument)
        {
            throw new InvalidOperationException(
                "There is no active document to replace.");
        }

        // Preserve the active device configuration.
        Open(new DesignerDocument
        {
            Screen = screen,
            Device = CurrentDevice!
        });
    }

    public void RenameScreen(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (_document is null)
            throw new InvalidOperationException("There is no active document.");

        var trimmedName = name.Trim();
        var currentScreen = _document.Screen;
        if (string.Equals(currentScreen.Name, trimmedName, StringComparison.Ordinal))
            return;

        var renamedScreen = new ScreenDefinition
        {
            Id = currentScreen.Id,
            Name = trimmedName,
            Root = currentScreen.Root,
            SchemaVersion = currentScreen.SchemaVersion
        };

        ValidateOrThrow(renamedScreen);

        var selectedComponentId = _state.SelectedComponentId;
        _document = new DesignerDocument
        {
            Screen = renamedScreen,
            Device = _document.Device
        };

        _state.SetScreen(renamedScreen);
        if (selectedComponentId is not null)
            _state.SelectComponent(selectedComponentId);

        DocumentChanged?.Invoke();
    }

    // --------------------------------------------------
    // Device configuration
    // --------------------------------------------------

    public void UpdateDevice(DeviceConfiguration device)
    {
        ArgumentNullException.ThrowIfNull(device);

        if (_document is null)
        {
            throw new InvalidOperationException(
                "There is no active document.");
        }

        ValidateDevice(device);

        var wasDirty = IsDirty;

        _document.Device = device;

        if (wasDirty != IsDirty)
        {
            DirtyStateChanged?.Invoke();
        }

        DocumentChanged?.Invoke();
    }

    private static void ValidateDevice(DeviceConfiguration device)
    {
        if (device.Width <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(device.Width),
                "Device width must be greater than zero.");
        }

        if (device.Height <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(device.Height),
                "Device height must be greater than zero.");
        }
    }

    // --------------------------------------------------
    // Serialization
    // --------------------------------------------------

    public void OpenJson(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);

        var screen = _serializer.Deserialize(json);

        Open(screen);
    }

    public string ExportJson()
    {
        var screen = CurrentDocument
            ?? throw new InvalidOperationException(
                "There is no active document to export.");

        return _serializer.Serialize(screen);
    }

    // --------------------------------------------------
    // Save tracking
    // --------------------------------------------------

    public void MarkSaved()
    {
        if (!HasDocument)
        {
            throw new InvalidOperationException(
                "There is no active document to save.");
        }

        var wasDirty = IsDirty;

        _savedSnapshot = CreateSnapshot();

        if (wasDirty)
        {
            DirtyStateChanged?.Invoke();
        }
    }

    // --------------------------------------------------
    // Closing
    // --------------------------------------------------

    public void Close()
    {
        if (!HasDocument)
            return;

        ChangeDocument(() =>
        {
            _document = null;

            _state.ClearScreen();

            _history.Clear();
        });

        DocumentChanged?.Invoke();
    }

    // --------------------------------------------------
    // Validation
    // --------------------------------------------------

    private void ValidateOrThrow(ScreenDefinition screen)
    {
        var result = _validator.Validate(screen);

        if (!result.IsValid)
        {
            throw new InvalidOperationException(
                "The screen definition is invalid. " +
                "Correct its validation errors before opening it.");
        }
    }

    // --------------------------------------------------
    // Internal document management
    // --------------------------------------------------

    private void ChangeDocument(Action action)
    {
        _changingDocument = true;

        try
        {
            action();

            _savedSnapshot = HasDocument
                ? CreateSnapshot()
                : null;
        }
        finally
        {
            _changingDocument = false;
        }

        DirtyStateChanged?.Invoke();
    }

    private void OnStateChanged()
    {
        if (_changingDocument || _disposed)
            return;

        DirtyStateChanged?.Invoke();
    }

    private string CreateSnapshot()
    {
        var screen = CurrentDocument
            ?? throw new InvalidOperationException(
                "Cannot create a snapshot without an active screen.");

        var device = CurrentDevice
            ?? throw new InvalidOperationException(
                "Cannot create a snapshot without device configuration.");

        // Both the SDUI screen and device configuration
        // participate in dirty-state tracking.
        return string.Concat(
            _serializer.Serialize(screen),
            Environment.NewLine,
            System.Text.Json.JsonSerializer.Serialize(device));
    }

    // --------------------------------------------------
    // Disposal
    // --------------------------------------------------

    public void Dispose()
    {
        if (_disposed)
            return;

        _state.StateChanged -= OnStateChanged;

        _disposed = true;
    }
}
