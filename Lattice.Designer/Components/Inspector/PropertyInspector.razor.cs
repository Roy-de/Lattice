using System.Globalization;
using System.Text.Json;
using Lattice.Designer.History.Interfaces;
using Lattice.Designer.Operations;
using Lattice.Designer.Services;
using Lattice.Designer.State.Interface;
using Lattice.SDUI.Component;
using Lattice.SDUI.Definitions.Components;
using Lattice.SDUI.Registry.Models;
using Lattice.SDUI.Service;
using Microsoft.AspNetCore.Components;

namespace Lattice.Designer.Components.Inspector;

public partial class PropertyInspector : IDisposable
{
    [Inject]
    public IDesignerState DesignerState { get; set; } = null!;

    [Inject]
    public IDesignerHistory History { get; set; } = null!;
    
    [Inject]
    public ComponentTreeService ComponentTree { get; set; } = null!;

    [Inject]
    public ComponentRegistry Registry { get; set; } = null!;

    private ComponentNode? _selectedNode;
    private ComponentDescriptor? _selectedDescriptor;
    private string? _propertyError;
    private bool _isPropertiesExpanded = true;
    private bool _isMetadataExpanded;

    private IEnumerable<ComponentParameterDescriptor> EditableParameters =>
        _selectedDescriptor?.Parameters.Where(
            parameter => parameter.Kind == ComponentParameterKind.Property)
        ?? Enumerable.Empty<ComponentParameterDescriptor>();

    private void ToggleProperties() => _isPropertiesExpanded = !_isPropertiesExpanded;
    private void ToggleMetadata() => _isMetadataExpanded = !_isMetadataExpanded;

    protected override void OnInitialized()
    {
        DesignerState.StateChanged += HandleStateChanged;
        RefreshSelection();
    }

    private void HandleStateChanged()
    {
        _ = InvokeAsync(() =>
        {
            RefreshSelection();
            StateHasChanged();
        });
    }

    private void RefreshSelection()
    {
        _propertyError = null;
        _selectedNode = null;
        _selectedDescriptor = null;

        var screen = DesignerState.CurrentScreen;
        var selectedId = DesignerState.SelectedComponentId;

        if (screen is null || string.IsNullOrWhiteSpace(selectedId))
            return;

        _selectedNode = ComponentTree.FindNode(screen.Root, selectedId);

        if (_selectedNode is null)
            return;

        Registry.TryGet(_selectedNode.Component, out var descriptor);
        _selectedDescriptor = descriptor;
        
    }

    private void UpdateProperty(
        ComponentParameterDescriptor parameter,
        string? rawValue)
    {
        if (_selectedNode is null)
            return;

        try
        {
            var targetType =
                Nullable.GetUnderlyingType(parameter.ParameterType)
                ?? parameter.ParameterType;

            var convertedValue = ConvertValue(
                rawValue,
                parameter.ParameterType,
                targetType);

            var jsonValue = convertedValue is null
                ? null
                : JsonSerializer.SerializeToNode(
                    convertedValue,
                    targetType);

            History.Execute(new UpdateComponentPropertyOperation(
                DesignerState,
                _selectedNode.Id,
                parameter.Name,
                jsonValue,
                emptyContentSlotToClear: IsButtonLabel(parameter) ? "ChildContent" : null));
            _propertyError = null;
        }
        catch (Exception exception)
        {
            _propertyError = $"Could not update {parameter.Name}: {exception.Message}";
        }
    }

    private bool IsButtonLabel(ComponentParameterDescriptor parameter) =>
        string.Equals(_selectedDescriptor?.Name, "Button", StringComparison.OrdinalIgnoreCase) &&
        string.Equals(parameter.Name, "Label", StringComparison.OrdinalIgnoreCase);

    private bool CanResetProperty(ComponentParameterDescriptor parameter) =>
        _selectedNode is not null &&
        parameter.DefaultValue is not null &&
        _selectedNode.Properties.ContainsKey(parameter.Name) &&
        !string.Equals(
            GetPropertyText(parameter),
            Convert.ToString(parameter.DefaultValue, CultureInfo.InvariantCulture),
            StringComparison.Ordinal);

    private void ResetProperty(ComponentParameterDescriptor parameter)
    {
        if (parameter.DefaultValue is null)
            return;
        UpdateProperty(
            parameter,
            Convert.ToString(parameter.DefaultValue, CultureInfo.InvariantCulture));
    }

    private static string GetPropertyId(string name) =>
        "designer-property-" + new string(name
            .Select(character => char.IsLetterOrDigit(character) || character == '-'
                ? character
                : '-')
            .ToArray());

    private static object? ConvertValue(
        string? rawValue,
        Type declaredType,
        Type targetType)
    {
        if (string.IsNullOrEmpty(rawValue))
        {
            if (Nullable.GetUnderlyingType(declaredType) is not null)
                return null;

            if (declaredType == typeof(string))
                return string.Empty;

            return null;
        }

        if (targetType == typeof(string))
            return rawValue;

        if (targetType == typeof(bool))
            return bool.Parse(rawValue);

        if (targetType.IsEnum)
            return Enum.Parse(targetType, rawValue, ignoreCase: true);

        if (IsNumericType(targetType))
        {
            return Convert.ChangeType(
                rawValue,
                targetType,
                CultureInfo.InvariantCulture);
        }

        throw new NotSupportedException(
            $"Property type '{targetType.Name}' is not supported yet.");
    }

    private string GetPropertyText(ComponentParameterDescriptor parameter)
    {
        if (_selectedNode is null)
            return string.Empty;

        if (_selectedNode.Properties.TryGetValue(
                parameter.Name,
                out var value))
        {
            return value?.ToString() ?? string.Empty;
        }

        return parameter.DefaultValue?.ToString() ?? string.Empty;
    }

    private bool GetBooleanValue(ComponentParameterDescriptor parameter)
    {
        var value = GetPropertyText(parameter);

        return bool.TryParse(value, out var result) && result;
    }

    private static bool IsBoolean(ComponentParameterDescriptor parameter)
    {
        var type = Nullable.GetUnderlyingType(parameter.ParameterType)
                   ?? parameter.ParameterType;

        return type == typeof(bool);
    }

    private static bool IsNumeric(ComponentParameterDescriptor parameter)
    {
        var type = Nullable.GetUnderlyingType(parameter.ParameterType)
                   ?? parameter.ParameterType;

        return IsNumericType(type);
    }

    private static bool IsString(ComponentParameterDescriptor parameter)
    {
        var type = Nullable.GetUnderlyingType(parameter.ParameterType)
                   ?? parameter.ParameterType;

        return type == typeof(string);
    }

    private static bool IsSupportedInspectorParameter(ComponentParameterDescriptor parameter) =>
        IsBoolean(parameter) || parameter.IsEnum || IsNumeric(parameter) || IsString(parameter);

    private static bool IsNumericType(Type type)
    {
        return Type.GetTypeCode(type) switch
        {
            TypeCode.Byte => true,
            TypeCode.SByte => true,
            TypeCode.Int16 => true,
            TypeCode.UInt16 => true,
            TypeCode.Int32 => true,
            TypeCode.UInt32 => true,
            TypeCode.Int64 => true,
            TypeCode.UInt64 => true,
            TypeCode.Single => true,
            TypeCode.Double => true,
            TypeCode.Decimal => true,
            _ => false
        };
    }

    private static string GetInitials(string name)
    {
        return name.Length <= 2
            ? name.ToUpperInvariant()
            : name[..2].ToUpperInvariant();
    }

    private static string ShortenId(string id)
    {
        return id.Length > 12
            ? $"{id[..8]}..."
            : id;
    }

    public void Dispose()
    {
        DesignerState.StateChanged -= HandleStateChanged;
    }
}
