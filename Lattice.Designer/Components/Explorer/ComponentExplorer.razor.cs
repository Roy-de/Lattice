using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Lattice.SDUI.Component;
using Lattice.SDUI.Definitions.Components;
using Lattice.SDUI.Registry.Models;
using Lattice.SDUI.Service;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Rendering;
using Lattice.Shared.Rendering;
using Lattice.Shared.DesignSystem.Components.Select.Models;
using System.Threading;
using Lattice.Shared.DesignSystem.Components.Accordion.Models;
using Lattice.Shared.DesignSystem.Components.Accordion.States;
using Lattice.Shared.DesignSystem.Components.Buttons;
using Lattice.Shared.DesignSystem.Components.Paragraph;
using Lattice.Shared.DesignSystem.Components.Input.Model;

namespace Lattice.Designer.Components.Explorer;

public partial class ComponentExplorer : IDisposable
{
    private static readonly JsonSerializerOptions ExplorerJsonOptions = CreateJsonOptions();
    [Inject] public ComponentRegistry Registry { get; set; } = default!;
    [Inject] public ComponentTypeResolver TypeResolver { get; set; } = default!;
    [Inject] public ComponentParameterConverter ParameterConverter { get; set; } = default!;
    [Inject] public ComponentSlotRenderer SlotRenderer { get; set; } = default!;

    private IReadOnlyList<ComponentDescriptor> AllComponents { get; set; } = [];
    private ComponentDescriptor? SelectedDescriptor { get; set; }
    private ComponentNode? PreviewNode { get; set; }
    private ErrorBoundary? _previewErrorBoundary;
    private AccordionState? _previewAccordionState;
    private Type PreviewComponentType { get; set; } = typeof(ComponentExplorer);
    private IDictionary<string, object> PreviewParameters { get; set; } = new Dictionary<string, object>();
    private readonly Dictionary<Type, object> _previewValueHolders = new();
    private ComponentExplorerState State { get; } = new();
    private string _search = string.Empty;
    private string _category = string.Empty;
    private string? _interactionMessage;
    private string? _previewError;
    private bool IsFullScreen => State.IsFullScreen;
    private long _selectionGeneration;
    private long _previewRenderGeneration;
    private long _animationPlaybackGeneration;
    private CancellationTokenSource? _animationLoopCancellation;
    private bool _isAnimationLooping;
    private bool _isDisposed;
    private string PreviewKey => $"{SelectedDescriptor?.Name}:{_selectionGeneration}";
    private string AnimationPreviewKey => $"{PreviewKey}:{_animationPlaybackGeneration}:{_previewRenderGeneration}";
    private bool HasAnimationSupport => SelectedDescriptor?.Parameters.Any(IsAnimationAwareParameter) == true;
    private bool IsAnimationLooping => _isAnimationLooping;

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions();
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }

    protected override void OnInitialized()
    {
        AllComponents = Registry.GetAll();
    }

    private IReadOnlyList<string> Categories => AllComponents
        .Select(component => component.Category)
        .Where(category => !string.IsNullOrWhiteSpace(category))
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .OrderBy(category => category, StringComparer.OrdinalIgnoreCase)
        .ToArray();

    private IReadOnlyList<ComponentDescriptor> FilteredComponents => AllComponents
        .Where(component => string.IsNullOrWhiteSpace(_category) ||
                            string.Equals(component.Category, _category, StringComparison.OrdinalIgnoreCase))
        .Where(component => string.IsNullOrWhiteSpace(_search) ||
                            component.Name.Contains(_search, StringComparison.OrdinalIgnoreCase) ||
                            component.Description.Contains(_search, StringComparison.OrdinalIgnoreCase) ||
                            component.Category.Contains(_search, StringComparison.OrdinalIgnoreCase))
        .ToArray();

    private IReadOnlyList<ComponentParameterDescriptor> EditableParameters => SelectedDescriptor?.Parameters
        .Where(parameter => parameter.Kind is ComponentParameterKind.Property or ComponentParameterKind.Binding)
        .Where(parameter => !IsRuntimeParameter(parameter.Name))
        .Where(parameter => !IsAccordionComponent || !parameter.Name.Equals("State", StringComparison.OrdinalIgnoreCase))
        .ToArray() ?? [];

    private IReadOnlyList<ComponentParameterDescriptor> ContentParameters => SelectedDescriptor?.Parameters
        .Where(parameter => parameter.Kind == ComponentParameterKind.Content)
        .Where(parameter => !IsAccordionComponent ||
                            (!parameter.Name.Equals("ItemContent", StringComparison.OrdinalIgnoreCase) &&
                             !parameter.Name.Equals("ItemActions", StringComparison.OrdinalIgnoreCase)))
        .ToArray() ?? [];

    private bool IsAccordionComponent => SelectedDescriptor?.ComponentType == typeof(Lattice.Shared.DesignSystem.Components.Accordion.Accordion);

    private IReadOnlyList<ComponentParameterDescriptor> NonEditableParameters => SelectedDescriptor?.Parameters
        .Where(parameter => (parameter.Kind is ComponentParameterKind.Event or ComponentParameterKind.UnmatchedAttributes) || IsRuntimeParameter(parameter.Name))
        .ToArray() ?? [];

    private ComponentNode? SelectedSampleChild => State.SelectedSampleChildId is null
        ? null
        : State.SampleChildren.Values.SelectMany(children => children.SelectMany(EnumerateComponentTree))
            .Concat(State.AccordionItems.SelectMany(item => item.ChildComponents.SelectMany(EnumerateComponentTree)))
            .FirstOrDefault(child => child.Id == State.SelectedSampleChildId);

    private static IEnumerable<ComponentNode> EnumerateComponentTree(ComponentNode node)
    {
        yield return node;
        foreach (var child in node.Slots.Values.SelectMany(slot => slot.Children))
        {
            foreach (var descendant in EnumerateComponentTree(child))
                yield return descendant;
        }
    }

    private ComponentDescriptor? SelectedSampleChildDescriptor
    {
        get
        {
            var child = SelectedSampleChild;
            return child is not null && Registry.TryGet(child.Component, out var descriptor)
                ? descriptor
                : null;
        }
    }

    private ComponentDescriptor? GetSampleComponentDescriptor(ComponentNode child) =>
        Registry.TryGet(child.Component, out var descriptor) ? descriptor : null;

    private Type? GetSampleComponentType(ComponentNode child)
    {
        var descriptor = GetSampleComponentDescriptor(child);
        if (descriptor is null)
            return null;

        try { return TypeResolver.Resolve(descriptor, child); }
        catch (Exception) { return null; }
    }

    private Type? SelectedSampleChildComponentType
    {
        get
        {
            var child = SelectedSampleChild;
            var descriptor = SelectedSampleChildDescriptor;
            if (child is null || descriptor is null)
                return null;
            try { return TypeResolver.Resolve(descriptor, child); }
            catch (Exception) { return null; }
        }
    }

    private IReadOnlyList<ComponentParameterDescriptor> SelectedSampleChildEditableParameters =>
        SelectedSampleChildDescriptor?.Parameters
            .Where(parameter => parameter.Kind is ComponentParameterKind.Property or ComponentParameterKind.Binding)
            .Where(parameter => !IsRuntimeParameter(parameter.Name))
            .ToArray() ?? [];

    private IReadOnlyList<ComponentParameterDescriptor> SelectedSampleChildContentParameters =>
        SelectedSampleChildDescriptor?.Parameters
            .Where(parameter => parameter.Kind == ComponentParameterKind.Content)
            .ToArray() ?? [];

    private bool IsSampleChildInSlot(string slotName, ComponentNode child) =>
        State.SampleChildren.TryGetValue(slotName, out var roots) &&
        roots.Any(root => EnumerateComponentTree(root).Any(candidate => candidate.Id == child.Id));

    private void SelectComponent(ComponentDescriptor descriptor)
    {
        StopAnimationLoop();
        SelectedDescriptor = descriptor;
        _selectionGeneration++;
        State.SelectedComponentName = descriptor.Name;
        State.ParameterValues.Clear();
        State.ContentValues.Clear();
        State.SampleChildren.Clear();
        State.SampleComponentChoices.Clear();
        State.EditedSampleChildProperties.Clear();
        State.NestedSampleComponentChoices.Clear();
        State.SelectedSampleChildId = null;
        State.EditedParameters.Clear();
        _interactionMessage = null;
        foreach (var parameter in descriptor.Parameters)
        {
            if ((parameter.Kind is ComponentParameterKind.Property or ComponentParameterKind.Binding) &&
                !parameter.ParameterType.ContainsGenericParameters &&
                !IsRuntimeParameter(parameter.Name) && parameter.DefaultValue is not null)
            {
                try
                {
                    State.ParameterValues[parameter.Name] = JsonSerializer.SerializeToNode(parameter.DefaultValue, Nullable.GetUnderlyingType(parameter.ParameterType) ?? parameter.ParameterType, ExplorerJsonOptions);
                }
                catch (NotSupportedException)
                {
                    // The control will explain unsupported parameter types; their CLR defaults remain intact.
                }
            }
            else if (parameter.Kind == ComponentParameterKind.Content &&
                     parameter.ParameterType == typeof(RenderFragment))
            {
                State.ContentValues[parameter.Name] = null;
                State.SampleChildren[parameter.Name] = [];
                State.SampleComponentChoices[parameter.Name] = string.Empty;
            }
        }
        RebuildPreviewNode();
    }

    private void UpdateParameter(ComponentParameterDescriptor parameter, string? rawValue)
    {
        try
        {
            var declaredType = GetParameterType(parameter);
            var targetType = Nullable.GetUnderlyingType(declaredType) ?? declaredType;
            object? value;
            if (string.IsNullOrEmpty(rawValue) && IsNullable(parameter))
            {
                value = null;
            }
            else if (targetType == typeof(string))
            {
                value = rawValue ?? string.Empty;
            }
            else if (targetType == typeof(bool))
            {
                value = bool.Parse(rawValue ?? "false");
            }
            else if (targetType.IsEnum)
            {
                value = Enum.Parse(targetType, rawValue ?? string.Empty, ignoreCase: true);
            }
            else if (IsNumericType(targetType))
            {
                value = Convert.ChangeType(rawValue, targetType, CultureInfo.InvariantCulture);
            }
            else
            {
                return;
            }

            State.ParameterValues[parameter.Name] = value is null
                ? null
                : JsonSerializer.SerializeToNode(value, targetType, ExplorerJsonOptions);
            State.EditedParameters.Add(parameter.Name);
            if (string.Equals(parameter.Name, "Type", StringComparison.OrdinalIgnoreCase))
                NormalizeGenericInputValue(value?.ToString());
            RebuildPreviewNode();
        }
        catch (Exception exception) when (exception is FormatException or OverflowException or ArgumentException)
        {
            // Invalid text is not committed to the isolated preview configuration.
        }
    }

    private void UpdateContent(ComponentParameterDescriptor parameter, string? value)
    {
        State.ContentValues[parameter.Name] = value;
        State.EditedParameters.Add(parameter.Name);
        RebuildPreviewNode();
    }

    private bool IsInputRequirementsParameter(ComponentParameterDescriptor parameter) =>
        string.Equals(SelectedDescriptor?.Name, "InputC", StringComparison.OrdinalIgnoreCase) &&
        string.Equals(parameter.Name, "Requirements", StringComparison.OrdinalIgnoreCase);

    private IReadOnlyList<InputRequirement> GetInputRequirements(ComponentParameterDescriptor parameter)
    {
        if (!State.ParameterValues.TryGetValue(parameter.Name, out var value) || value is null)
            return Array.Empty<InputRequirement>();

        try
        {
            return value.Deserialize<List<InputRequirement>>(ExplorerJsonOptions) ?? (IReadOnlyList<InputRequirement>)Array.Empty<InputRequirement>();
        }
        catch (JsonException)
        {
            return Array.Empty<InputRequirement>();
        }
    }

    private void AddInputRequirement(ComponentParameterDescriptor parameter)
    {
        var requirements = GetInputRequirements(parameter).ToList();
        requirements.Add(new InputRequirement
        {
            Id = $"requirement-{Guid.NewGuid():N}",
            Label = "New requirement",
            Pattern = ".+",
            IgnoreCase = false
        });
        SaveInputRequirements(parameter, requirements);
    }

    private void UpdateInputRequirement(ComponentParameterDescriptor parameter, int index, string property, string? value)
    {
        var requirements = GetInputRequirements(parameter).ToList();
        if (index < 0 || index >= requirements.Count)
            return;

        var requirement = requirements[index];
        requirements[index] = property switch
        {
            nameof(InputRequirement.Label) => requirement with { Label = value ?? string.Empty },
            nameof(InputRequirement.Pattern) => requirement with { Pattern = value ?? string.Empty },
            nameof(InputRequirement.IgnoreCase) => requirement with { IgnoreCase = bool.TryParse(value, out var ignoreCase) && ignoreCase },
            _ => requirement
        };
        SaveInputRequirements(parameter, requirements);
    }

    private void RemoveInputRequirement(ComponentParameterDescriptor parameter, int index)
    {
        var requirements = GetInputRequirements(parameter).ToList();
        if (index < 0 || index >= requirements.Count)
            return;

        requirements.RemoveAt(index);
        SaveInputRequirements(parameter, requirements);
    }

    private void SaveInputRequirements(ComponentParameterDescriptor parameter, IReadOnlyList<InputRequirement> requirements)
    {
        State.ParameterValues[parameter.Name] = JsonSerializer.SerializeToNode(requirements, ExplorerJsonOptions);
        State.EditedParameters.Add(parameter.Name);
        RebuildPreviewNode();
    }

    private void ResetParameter(ComponentParameterDescriptor parameter)
    {
        if (parameter.DefaultValue is null)
            State.ParameterValues.Remove(parameter.Name);
        else
            State.ParameterValues[parameter.Name] = JsonSerializer.SerializeToNode(parameter.DefaultValue, GetParameterType(parameter), ExplorerJsonOptions);
        State.EditedParameters.Remove(parameter.Name);
        RebuildPreviewNode();
    }

    private void ResetContent(ComponentParameterDescriptor parameter)
    {
        State.ContentValues[parameter.Name] = null;
        var children = State.SampleChildren[parameter.Name].ToArray();
        foreach (var child in children)
            RemoveSampleNodeState(child);
        if (children.SelectMany(EnumerateComponentTree).Any(child => child.Id == State.SelectedSampleChildId))
            State.SelectedSampleChildId = null;
        State.SampleChildren[parameter.Name].Clear();
        State.EditedParameters.Remove(parameter.Name);
        RebuildPreviewNode();
    }

    private void AddSampleChild(ComponentParameterDescriptor contentParameter)
    {
        if (!State.SampleComponentChoices.TryGetValue(contentParameter.Name, out var componentName) ||
            !Registry.TryGet(componentName, out var descriptor) || descriptor is null)
            return;

        var child = CreateSampleNode(descriptor);
        State.SampleChildren[contentParameter.Name].Add(child);
        State.EditedSampleChildProperties[child.Id] = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        State.SelectedSampleChildId = child.Id;
        State.EditedParameters.Add(contentParameter.Name);
        RebuildPreviewNode();
    }

    private ComponentNode CreateSampleNode(ComponentDescriptor descriptor)
    {
        var properties = new Dictionary<string, JsonNode?>(StringComparer.OrdinalIgnoreCase);
        foreach (var parameter in descriptor.Parameters.Where(parameter =>
                     parameter.Kind is ComponentParameterKind.Property or ComponentParameterKind.Binding))
        {
            if (parameter.ParameterType.ContainsGenericParameters || IsRuntimeParameter(parameter.Name))
                continue;

            var type = Nullable.GetUnderlyingType(parameter.ParameterType) ?? parameter.ParameterType;
            object? value = parameter.DefaultValue;
            if (value is null && type == typeof(string) &&
                (parameter.Name.Equals("Value", StringComparison.OrdinalIgnoreCase) ||
                 parameter.Name.Equals("Label", StringComparison.OrdinalIgnoreCase) ||
                 parameter.Name.Equals("Text", StringComparison.OrdinalIgnoreCase) ||
                 parameter.Name.Equals("Title", StringComparison.OrdinalIgnoreCase)))
                value = $"Sample {descriptor.Name}";

            if (value is not null)
                properties[parameter.Name] = JsonSerializer.SerializeToNode(value, type, ExplorerJsonOptions);
        }

        return new ComponentNode
        {
            Id = $"explorer-sample-{Guid.NewGuid():N}",
            Component = descriptor.Name,
            Properties = properties
        };
    }

    private void SelectSampleChild(ComponentNode child) => State.SelectedSampleChildId =
        State.SelectedSampleChildId == child.Id ? null : child.Id;

    private bool IsSampleChildSelected(ComponentNode child) => State.SelectedSampleChildId == child.Id;

    private string GetSampleChildValue(ComponentNode child, ComponentParameterDescriptor parameter) =>
        child.Properties.TryGetValue(parameter.Name, out var value)
            ? value?.ToString() ?? string.Empty
            : parameter.DefaultValue?.ToString() ?? string.Empty;

    private bool GetSampleChildBoolean(ComponentNode child, ComponentParameterDescriptor parameter) =>
        bool.TryParse(GetSampleChildValue(child, parameter), out var value) && value;

    private bool IsSampleChildPropertyEdited(ComponentNode child, string parameterName) =>
        State.EditedSampleChildProperties.TryGetValue(child.Id, out var edited) && edited.Contains(parameterName);

    private IReadOnlyList<string> GetEnumOptions(ComponentParameterDescriptor parameter, Type componentType)
    {
        var type = Nullable.GetUnderlyingType(GetParameterType(parameter, componentType)) ?? GetParameterType(parameter, componentType);
        return type.IsEnum ? Enum.GetNames(type) : parameter.Options;
    }

    private void UpdateSampleChildParameter(ComponentNode child, ComponentParameterDescriptor parameter, string? rawValue)
    {
        var descriptor = SelectedSampleChildDescriptor;
        var componentType = SelectedSampleChildComponentType;
        if (descriptor is null || componentType is null || child.Id != State.SelectedSampleChildId)
            return;

        try
        {
            var declaredType = GetParameterType(parameter, componentType);
            var targetType = Nullable.GetUnderlyingType(declaredType) ?? declaredType;
            object? value;
            if (string.IsNullOrEmpty(rawValue) && (Nullable.GetUnderlyingType(declaredType) is not null || !declaredType.IsValueType))
                value = null;
            else if (targetType == typeof(string))
                value = rawValue ?? string.Empty;
            else if (targetType == typeof(bool))
                value = bool.Parse(rawValue ?? "false");
            else if (targetType.IsEnum)
                value = Enum.Parse(targetType, rawValue ?? string.Empty, ignoreCase: true);
            else if (IsNumericType(targetType))
                value = Convert.ChangeType(rawValue, targetType, CultureInfo.InvariantCulture);
            else
                return;

            child.Properties[parameter.Name] = value is null
                ? null
                : JsonSerializer.SerializeToNode(value, targetType, ExplorerJsonOptions);
            if (State.EditedSampleChildProperties.TryGetValue(child.Id, out var edited))
                edited.Add(parameter.Name);
            if (string.Equals(parameter.Name, "Type", StringComparison.OrdinalIgnoreCase))
                NormalizeGenericSampleChildValue(descriptor, child, value?.ToString());
            RebuildPreviewNode();
        }
        catch (Exception exception) when (exception is FormatException or OverflowException or ArgumentException)
        {
            // Invalid child values are left out of the isolated preview configuration.
        }
    }

    private void ResetSampleChildParameter(ComponentNode child, ComponentParameterDescriptor parameter)
    {
        var componentType = SelectedSampleChildComponentType;
        if (componentType is null)
            return;

        if (parameter.DefaultValue is null)
            child.Properties.Remove(parameter.Name);
        else
            child.Properties[parameter.Name] = JsonSerializer.SerializeToNode(
                parameter.DefaultValue, GetParameterType(parameter, componentType), ExplorerJsonOptions);

        if (State.EditedSampleChildProperties.TryGetValue(child.Id, out var edited))
            edited.Remove(parameter.Name);
        RebuildPreviewNode();
    }

    private string GetSampleChildContent(ComponentNode child, ComponentParameterDescriptor parameter) =>
        child.Slots.TryGetValue(parameter.Name, out var slot) ? slot.TextContent ?? string.Empty : string.Empty;

    private void UpdateSampleChildContent(ComponentNode child, ComponentParameterDescriptor parameter, string? value)
    {
        if (!child.Slots.TryGetValue(parameter.Name, out var slot))
        {
            slot = new ComponentSlot();
            child.Slots[parameter.Name] = slot;
        }
        slot.TextContent = value;
        RebuildPreviewNode();
    }

    private void ResetSampleChildContent(ComponentNode child, ComponentParameterDescriptor parameter)
    {
        if (!child.Slots.TryGetValue(parameter.Name, out var slot))
            return;
        slot.TextContent = null;
        if (slot.Children.Count == 0)
            child.Slots.Remove(parameter.Name);
        RebuildPreviewNode();
    }

    private string GetNestedSampleChoice(ComponentNode child, ComponentParameterDescriptor parameter) =>
        State.NestedSampleComponentChoices.GetValueOrDefault(GetNestedChoiceKey(child, parameter)) ?? string.Empty;

    private void SetNestedSampleChoice(ComponentNode child, ComponentParameterDescriptor parameter, string? value) =>
        State.NestedSampleComponentChoices[GetNestedChoiceKey(child, parameter)] = value ?? string.Empty;

    private static string GetNestedChoiceKey(ComponentNode child, ComponentParameterDescriptor parameter) =>
        $"{child.Id}:{parameter.Name}";

    private void AddNestedSampleChild(ComponentNode parent, ComponentParameterDescriptor contentParameter)
    {
        var choiceKey = GetNestedChoiceKey(parent, contentParameter);
        if (!State.NestedSampleComponentChoices.TryGetValue(choiceKey, out var componentName) ||
            !Registry.TryGet(componentName, out var descriptor) || descriptor is null)
            return;

        if (!parent.Slots.TryGetValue(contentParameter.Name, out var slot))
        {
            slot = new ComponentSlot();
            parent.Slots[contentParameter.Name] = slot;
        }

        var child = CreateSampleNode(descriptor);
        slot.Children.Add(child);
        State.EditedSampleChildProperties[child.Id] = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        State.SelectedSampleChildId = child.Id;
        RebuildPreviewNode();
    }

    private void RemoveNestedSampleChild(ComponentNode parent, ComponentParameterDescriptor contentParameter, ComponentNode child)
    {
        if (parent.Slots.TryGetValue(contentParameter.Name, out var slot))
        {
            slot.Children.Remove(child);
            if (slot.Children.Count == 0 && string.IsNullOrEmpty(slot.TextContent))
                parent.Slots.Remove(contentParameter.Name);
        }

        var descendants = EnumerateComponentTree(child).ToArray();
        RemoveSampleNodeState(child);
        if (descendants.Any(descendant => descendant.Id == State.SelectedSampleChildId))
            State.SelectedSampleChildId = null;
        RebuildPreviewNode();
    }

    private bool IsSampleChildBoolean(ComponentParameterDescriptor parameter, Type componentType) =>
        (Nullable.GetUnderlyingType(GetParameterType(parameter, componentType)) ?? GetParameterType(parameter, componentType)) == typeof(bool);

    private bool IsSampleChildNumeric(ComponentParameterDescriptor parameter, Type componentType) =>
        IsNumericType(Nullable.GetUnderlyingType(GetParameterType(parameter, componentType)) ?? GetParameterType(parameter, componentType));

    private bool IsSampleChildString(ComponentParameterDescriptor parameter, Type componentType) =>
        (Nullable.GetUnderlyingType(GetParameterType(parameter, componentType)) ?? GetParameterType(parameter, componentType)) == typeof(string);

    private bool IsSampleChildEnum(ComponentParameterDescriptor parameter, Type componentType) =>
        (Nullable.GetUnderlyingType(GetParameterType(parameter, componentType)) ?? GetParameterType(parameter, componentType)).IsEnum;

    private bool IsSampleChildNullable(ComponentParameterDescriptor parameter, Type componentType)
    {
        var type = GetParameterType(parameter, componentType);
        return Nullable.GetUnderlyingType(type) is not null || !type.IsValueType;
    }

    private void NormalizeGenericSampleChildValue(ComponentDescriptor descriptor, ComponentNode child, string? inputType)
    {
        var valueParameter = descriptor.Parameters.FirstOrDefault(parameter =>
            string.Equals(parameter.Name, "Value", StringComparison.OrdinalIgnoreCase) &&
            parameter.ParameterType.ContainsGenericParameters);
        if (valueParameter is null ||
            !child.Properties.TryGetValue(valueParameter.Name, out var currentValue) ||
            currentValue is null)
            return;

        var currentText = currentValue.ToString();
        if (string.Equals(inputType, "Number", StringComparison.OrdinalIgnoreCase))
        {
            if (decimal.TryParse(currentText, NumberStyles.Number, CultureInfo.InvariantCulture, out var number))
                child.Properties[valueParameter.Name] = JsonSerializer.SerializeToNode(number, ExplorerJsonOptions);
            else
                child.Properties.Remove(valueParameter.Name);
        }
        else
        {
            child.Properties[valueParameter.Name] = JsonSerializer.SerializeToNode(currentText, ExplorerJsonOptions);
        }

        if (State.EditedSampleChildProperties.TryGetValue(child.Id, out var edited))
            edited.Add(valueParameter.Name);
    }

    private void RemoveSampleChild(ComponentParameterDescriptor contentParameter, ComponentNode child)
    {
        State.SampleChildren[contentParameter.Name].Remove(child);
        var descendants = EnumerateComponentTree(child).ToArray();
        RemoveSampleNodeState(child);
        if (descendants.Any(descendant => descendant.Id == State.SelectedSampleChildId))
            State.SelectedSampleChildId = null;
        if (State.ContentValues.GetValueOrDefault(contentParameter.Name) is null &&
            State.SampleChildren[contentParameter.Name].Count == 0)
            State.EditedParameters.Remove(contentParameter.Name);
        RebuildPreviewNode();
    }

    private void RemoveSampleNodeState(ComponentNode node)
    {
        foreach (var descendant in EnumerateComponentTree(node).ToArray())
        {
            State.EditedSampleChildProperties.Remove(descendant.Id);
            foreach (var choiceKey in State.NestedSampleComponentChoices.Keys
                         .Where(key => key.StartsWith($"{descendant.Id}:", StringComparison.OrdinalIgnoreCase))
                         .ToArray())
                State.NestedSampleComponentChoices.Remove(choiceKey);
        }
    }

    private void ResetAll()
    {
        if (SelectedDescriptor is not null)
        {
            if (IsAccordionComponent)
            {
                foreach (var child in State.AccordionItems.SelectMany(item => item.ChildComponents))
                    RemoveSampleNodeState(child);
                State.SelectedSampleChildId = null;
                _previewAccordionState = null;
                State.ResetAccordionPreview();
            }
            SelectComponent(SelectedDescriptor);
        }
    }

    private bool HasOverride(string name) => State.EditedParameters.Contains(name);
    private bool GetBoolean(string name) => bool.TryParse(GetValueText(name), out var value) && value;
    private string GetValueText(string name) => State.ParameterValues.TryGetValue(name, out var value) ? value?.ToString() ?? string.Empty : string.Empty;
    private string GetSlotText(string name) => State.ContentValues.TryGetValue(name, out var value) ? value ?? string.Empty : string.Empty;
    private static string GetInputId(string name) => "explorer-" + string.Concat(name.Select(character => char.IsLetterOrDigit(character) ? character : '-'));
    private static string GetChildParameterId(string childId, string parameterName) => GetInputId($"child-{childId}-{parameterName}");
    private static string GetChildContentId(string childId, string parameterName) => GetInputId($"child-content-{childId}-{parameterName}");
    private string GetZoomStyle() => $"zoom: {(State.ZoomPercent / 100d).ToString(CultureInfo.InvariantCulture)};";
    private void ChangeZoom(int amount) => State.ZoomPercent = Math.Clamp(State.ZoomPercent + amount, 25, 200);
    private void SetZoom(ChangeEventArgs args)
    {
        if (int.TryParse(args.Value?.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var zoom))
            State.ZoomPercent = Math.Clamp(zoom, 25, 200);
    }
    private void ResetZoom() => State.ZoomPercent = 100;
    private static string Humanize(string value) => string.Concat(value.Select((character, index) => index > 0 && char.IsUpper(character) ? " " + character : character.ToString()));
    private string? GetPreviewTheme() => State.PreviewBackground switch
    {
        "light" => "light",
        "dark" => "dark",
        _ => null
    };
    private static bool IsRuntimeParameter(string name) => name.EndsWith("Changed", StringComparison.OrdinalIgnoreCase) || name.EndsWith("Expression", StringComparison.OrdinalIgnoreCase);
    private Type GetParameterType(ComponentParameterDescriptor parameter, Type? componentType = null) =>
        (componentType ?? PreviewComponentType)?.GetProperty(parameter.PropertyInfo.Name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase)?.PropertyType
        ?? parameter.ParameterType;

    private bool IsBoolean(ComponentParameterDescriptor parameter) => (Nullable.GetUnderlyingType(GetParameterType(parameter)) ?? GetParameterType(parameter)) == typeof(bool);
    private bool IsString(ComponentParameterDescriptor parameter) => (Nullable.GetUnderlyingType(GetParameterType(parameter)) ?? GetParameterType(parameter)) == typeof(string);
    private bool IsNumeric(ComponentParameterDescriptor parameter) => IsNumericType(Nullable.GetUnderlyingType(GetParameterType(parameter)) ?? GetParameterType(parameter));
    private bool IsEnum(ComponentParameterDescriptor parameter) => (Nullable.GetUnderlyingType(GetParameterType(parameter)) ?? GetParameterType(parameter)).IsEnum;
    private bool IsNullable(ComponentParameterDescriptor parameter)
    {
        var type = GetParameterType(parameter);
        return Nullable.GetUnderlyingType(type) is not null || !type.IsValueType;
    }
    private IReadOnlyList<string> GetEnumOptions(ComponentParameterDescriptor parameter)
    {
        var type = Nullable.GetUnderlyingType(GetParameterType(parameter)) ?? GetParameterType(parameter);
        return type.IsEnum ? Enum.GetNames(type) : parameter.Options;
    }

    private static bool IsNumericType(Type type) => Type.GetTypeCode(type) is
        TypeCode.Byte or TypeCode.SByte or TypeCode.Int16 or TypeCode.UInt16 or TypeCode.Int32 or
        TypeCode.UInt32 or TypeCode.Int64 or TypeCode.UInt64 or TypeCode.Single or TypeCode.Double or TypeCode.Decimal;

    private void NormalizeGenericInputValue(string? inputType)
    {
        var valueParameter = SelectedDescriptor?.Parameters.FirstOrDefault(parameter =>
            string.Equals(parameter.Name, "Value", StringComparison.OrdinalIgnoreCase) &&
            parameter.ParameterType.ContainsGenericParameters);
        if (valueParameter is null ||
            !State.ParameterValues.TryGetValue(valueParameter.Name, out var currentValue) ||
            currentValue is null)
            return;

        var currentText = currentValue.ToString();
        if (string.Equals(inputType, "Number", StringComparison.OrdinalIgnoreCase))
        {
            if (decimal.TryParse(currentText, NumberStyles.Number, CultureInfo.InvariantCulture, out var number))
                State.ParameterValues[valueParameter.Name] = JsonSerializer.SerializeToNode(number, ExplorerJsonOptions);
            else
                State.ParameterValues.Remove(valueParameter.Name);
        }
        else
        {
            State.ParameterValues[valueParameter.Name] = JsonSerializer.SerializeToNode(currentText, ExplorerJsonOptions);
        }
    }

    private void RebuildPreviewNode(bool recreateComponent = true)
    {
        // Remount after Explorer configuration edits so components that keep
        // internal state reflect the selected settings. Preserve the instance
        // for value callbacks so typing into an input does not lose focus.
        if (recreateComponent)
            _previewRenderGeneration++;
        var descriptor = SelectedDescriptor;
        if (descriptor is null)
        {
            PreviewNode = null;
            PreviewComponentType = typeof(ComponentExplorer);
            _previewError = null;
            return;
        }

        var properties = new Dictionary<string, JsonNode?>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, value) in State.ParameterValues)
            properties[name] = value?.DeepClone();

        var slots = new Dictionary<string, ComponentSlot>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, text) in State.ContentValues)
        {
            List<ComponentNode> children = State.SampleChildren.TryGetValue(name, out var sampleChildren)
                ? sampleChildren.ToList()
                : new List<ComponentNode>();
            if (!string.IsNullOrEmpty(text) || children.Count > 0)
                slots[name] = new ComponentSlot { TextContent = text, Children = children };
        }

        var node = new ComponentNode
        {
            Id = "component-explorer-preview",
            Component = descriptor.Name,
            Properties = properties,
            Slots = slots
        };
        PreviewNode = node;
        _previewError = null;
        try
        {
            var componentType = TypeResolver.Resolve(descriptor, node);
            PreviewComponentType = componentType;
            PreviewParameters = BuildComponentParameters(descriptor, node, componentType);
            _previewErrorBoundary?.Recover();
        }
        catch (Exception exception)
        {
            PreviewComponentType = typeof(ComponentExplorer);
            PreviewParameters = new Dictionary<string, object>();
            _previewError = $"This component preview could not be prepared: {exception.Message}";
        }
    }

    private IDictionary<string, object> BuildComponentParameters(
        ComponentDescriptor descriptor,
        ComponentNode node,
        Type componentType)
    {
        var parameters = new Dictionary<string, object>(
            ParameterConverter.Convert(descriptor, node, componentType),
            StringComparer.OrdinalIgnoreCase);

        foreach (var slot in SlotRenderer.RenderSlots(descriptor, node))
            parameters[slot.Key] = slot.Value;

        var stateParameterType = componentType.GetProperty("State", BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase)?.PropertyType;
        if (stateParameterType is not null && typeof(AccordionState).IsAssignableFrom(stateParameterType))
        {
            if (!parameters.ContainsKey("State"))
                parameters["State"] = CreatePreviewAccordionState();

            var itemContentParameter = descriptor.Parameters.FirstOrDefault(parameter =>
                parameter.Name.Equals("ItemContent", StringComparison.OrdinalIgnoreCase));
            if (itemContentParameter is not null && !parameters.ContainsKey(itemContentParameter.Name))
                parameters[itemContentParameter.Name] = CreatePreviewAccordionContent();

            var itemActionsParameter = descriptor.Parameters.FirstOrDefault(parameter =>
                parameter.Name.Equals("ItemActions", StringComparison.OrdinalIgnoreCase));
            if (itemActionsParameter is not null && !parameters.ContainsKey(itemActionsParameter.Name))
                parameters[itemActionsParameter.Name] = CreatePreviewAccordionActions();
        }

        var hasTriggerContent = parameters.TryGetValue("TriggerContent", out var triggerContent) &&
                                triggerContent is RenderFragment;
        var hasContextContent = parameters.TryGetValue("ContextContent", out var contextContent) &&
                                contextContent is RenderFragment;
        if (descriptor.Name.Equals("ContextMenu", StringComparison.OrdinalIgnoreCase) &&
            !hasTriggerContent && !hasContextContent)
        {
            parameters["TriggerContent"] = (RenderFragment)(builder => builder.AddContent(0, "Open context menu"));
        }

        foreach (var parameter in descriptor.Parameters)
        {
            var parameterType = GetParameterType(parameter, componentType);
            if (parameter.Name.Equals("Options", StringComparison.OrdinalIgnoreCase) &&
                parameterType.IsGenericType &&
                parameterType.GetGenericTypeDefinition() == typeof(IReadOnlyList<>) &&
                parameterType.GetGenericArguments()[0].IsGenericType &&
                parameterType.GetGenericArguments()[0].GetGenericTypeDefinition() == typeof(SelectOption<>))
            {
                parameters[parameter.Name] = CreatePreviewOptions(parameterType.GetGenericArguments()[0].GetGenericArguments()[0], node);
            }

            if (parameter.Kind == ComponentParameterKind.Event)
            {
                parameters[parameter.Name] = CreateEventCallback(
                    GetParameterType(parameter, componentType), descriptor, node, parameter.Name);
            }
            else if (parameter.Name.EndsWith("Expression", StringComparison.OrdinalIgnoreCase))
            {
                var expression = CreateValueExpression(parameter, node, componentType);
                if (expression is not null)
                    parameters[parameter.Name] = expression;
            }
        }

        foreach (var contentParameter in descriptor.Parameters.Where(parameter => parameter.Kind == ComponentParameterKind.Content))
        {
            if (node.Slots.TryGetValue(contentParameter.Name, out var slot) &&
                contentParameter.ParameterType == typeof(RenderFragment))
                parameters[contentParameter.Name] = CreateExplorerSlot(slot);
        }

        return parameters;
    }

    private AccordionState CreatePreviewAccordionState()
    {
        var expandedItems = _previewAccordionState?.ExpandedItems.ToHashSet(StringComparer.Ordinal)
                            ?? State.AccordionItems.Where(item => item.DefaultExpanded)
                                .Select(item => item.Id).ToHashSet(StringComparer.Ordinal);
        var accordionState = new AccordionState(
            State.AccordionItems.Select(item => new AccordionItem
            {
                Id = item.Id,
                Title = item.Title,
                Description = item.Description,
                LeadingIcon = item.LeadingIcon,
                Disabled = item.Disabled,
                DefaultExpanded = expandedItems.Contains(item.Id)
            }),
            new AccordionOptions
            {
                SelectionMode = State.AccordionSelectionMode,
                AllowCollapse = State.AccordionAllowCollapse,
                Disabled = State.AccordionDisabled,
                AnimationDuration = State.AccordionAnimationDuration
            });

        _previewAccordionState = accordionState;
        return accordionState;
    }

    private RenderFragment<AccordionItem> CreatePreviewAccordionContent() => item => builder =>
    {
        var previewItem = State.AccordionItems.FirstOrDefault(candidate => candidate.Id == item.Id);
        var sequence = 0;
        if (previewItem is null)
            return;

        foreach (var paragraph in previewItem.Paragraphs)
        {
            builder.OpenComponent<Paragraph>(sequence++);
            builder.SetKey(paragraph.Id);
            builder.AddAttribute(sequence++, nameof(Paragraph.Value), paragraph.Text);
            builder.AddAttribute(sequence++, nameof(Paragraph.Size), paragraph.Size);
            builder.CloseComponent();
        }

        foreach (var child in previewItem.ChildComponents)
        {
            var descriptor = GetSampleComponentDescriptor(child);
            if (descriptor is null)
                continue;

            var componentType = TypeResolver.Resolve(descriptor, child);
            var childParameters = BuildComponentParameters(descriptor, child, componentType);
            builder.OpenComponent(sequence++, componentType);
            builder.SetKey(child.Id);
            builder.AddMultipleAttributes(sequence++, childParameters);
            builder.CloseComponent();
        }
    };

    private RenderFragment<AccordionItem> CreatePreviewAccordionActions() => item => builder =>
    {
        var previewItem = State.AccordionItems.FirstOrDefault(candidate => candidate.Id == item.Id);
        if (previewItem is null)
            return;

        var sequence = 0;
        foreach (var action in previewItem.Actions)
        {
            builder.OpenComponent<Buttons>(sequence++);
            builder.SetKey(action.Id);
            builder.AddAttribute(sequence++, nameof(Buttons.Label), action.Label);
            builder.AddAttribute(sequence++, nameof(Buttons.Variant), action.Variant);
            builder.AddAttribute(sequence++, nameof(Buttons.Appearance), action.Appearance);
            builder.AddAttribute(sequence++, nameof(Buttons.Size), ButtonSize.Small);
            builder.AddAttribute(sequence++, nameof(Buttons.Shape), ButtonShape.Pill);
            builder.AddAttribute(sequence++, nameof(Buttons.OnClick), EventCallback.Factory.Create(this, () => NotifyAccordionActionAsync(action.Label)));
            builder.CloseComponent();
        }
    };

    private void SetAccordionItemDefaultExpanded(AccordionPreviewItem item, bool value)
    {
        item.DefaultExpanded = value;
        _previewAccordionState = null;
        RebuildPreviewNode();
    }

    private Task NotifyAccordionActionAsync(string label)
    {
        _interactionMessage = $"{label} action selected";
        return InvokeAsync(StateHasChanged);
    }

    private void AddAccordionItem()
    {
        State.AccordionItems.Add(new AccordionPreviewItem
        {
            Id = $"section-{Guid.NewGuid():N}",
            Title = "New section",
            Description = "Add section content"
        });
        RebuildPreviewNode();
    }

    private void RemoveAccordionItem(AccordionPreviewItem item)
    {
        State.AccordionItems.Remove(item);
        var descendants = item.ChildComponents.SelectMany(EnumerateComponentTree).ToArray();
        foreach (var child in item.ChildComponents)
            RemoveSampleNodeState(child);
        if (descendants.Any(child => child.Id == State.SelectedSampleChildId))
            State.SelectedSampleChildId = null;
        RebuildPreviewNode();
    }

    private void SetAccordionItemTitle(AccordionPreviewItem item, string? value)
    {
        item.Title = string.IsNullOrWhiteSpace(value) ? "Untitled section" : value;
        RebuildPreviewNode();
    }

    private void SetAccordionItemDescription(AccordionPreviewItem item, string? value)
    {
        item.Description = value;
        RebuildPreviewNode();
    }

    private void AddAccordionParagraph(AccordionPreviewItem item)
    {
        item.Paragraphs.Add(new AccordionPreviewParagraph());
        RebuildPreviewNode();
    }

    private void RemoveAccordionParagraph(AccordionPreviewItem item, AccordionPreviewParagraph paragraph)
    {
        item.Paragraphs.Remove(paragraph);
        RebuildPreviewNode();
    }

    private void SetAccordionParagraphText(AccordionPreviewParagraph paragraph, string? value)
    {
        paragraph.Text = value ?? string.Empty;
        RebuildPreviewNode();
    }

    private void SetAccordionParagraphSize(AccordionPreviewParagraph paragraph, string? value)
    {
        if (Enum.TryParse<ParagraphSize>(value, true, out var size))
        {
            paragraph.Size = size;
            RebuildPreviewNode();
        }
    }

    private void SetAccordionItemIcon(AccordionPreviewItem item, string? value)
    {
        item.LeadingIcon = value;
        RebuildPreviewNode();
    }

    private void SetAccordionItemDisabled(AccordionPreviewItem item, bool value)
    {
        item.Disabled = value;
        RebuildPreviewNode();
    }

    private void AddAccordionAction(AccordionPreviewItem item)
    {
        item.Actions.Add(new AccordionPreviewAction());
        RebuildPreviewNode();
    }

    private void AddAccordionChild(AccordionPreviewItem item)
    {
        if (!Registry.TryGet(item.ChildComponentChoice, out var descriptor) || descriptor is null)
            return;

        var child = CreateSampleNode(descriptor);
        item.ChildComponents.Add(child);
        item.ChildComponentChoice = string.Empty;
        State.EditedSampleChildProperties[child.Id] = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        State.SelectedSampleChildId = child.Id;
        RebuildPreviewNode();
    }

    private void RemoveAccordionChild(AccordionPreviewItem item, ComponentNode child)
    {
        item.ChildComponents.Remove(child);
        var descendants = EnumerateComponentTree(child).ToArray();
        RemoveSampleNodeState(child);
        if (descendants.Any(descendant => descendant.Id == State.SelectedSampleChildId))
            State.SelectedSampleChildId = null;
        RebuildPreviewNode();
    }

    private void UpdateAccordionChildParameter(ComponentNode child, ComponentParameterDescriptor parameter, string? rawValue)
    {
        var descriptor = GetSampleComponentDescriptor(child);
        var componentType = GetSampleComponentType(child);
        if (descriptor is null || componentType is null)
            return;

        try
        {
            var declaredType = GetParameterType(parameter, componentType);
            var targetType = Nullable.GetUnderlyingType(declaredType) ?? declaredType;
            object? value;
            if (string.IsNullOrEmpty(rawValue) && (Nullable.GetUnderlyingType(declaredType) is not null || !declaredType.IsValueType))
                value = null;
            else if (targetType == typeof(string))
                value = rawValue ?? string.Empty;
            else if (targetType == typeof(bool))
                value = bool.Parse(rawValue ?? "false");
            else if (targetType.IsEnum)
                value = Enum.Parse(targetType, rawValue ?? string.Empty, true);
            else if (IsNumericType(targetType))
                value = Convert.ChangeType(rawValue, targetType, CultureInfo.InvariantCulture);
            else
                return;

            child.Properties[parameter.Name] = value is null
                ? null
                : JsonSerializer.SerializeToNode(value, targetType, ExplorerJsonOptions);
            if (!State.EditedSampleChildProperties.TryGetValue(child.Id, out var edited))
                State.EditedSampleChildProperties[child.Id] = edited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            edited.Add(parameter.Name);
            if (string.Equals(parameter.Name, "Type", StringComparison.OrdinalIgnoreCase))
                NormalizeGenericSampleChildValue(descriptor, child, value?.ToString());
            RebuildPreviewNode();
        }
        catch (Exception exception) when (exception is FormatException or OverflowException or ArgumentException)
        {
            // Invalid sample values are not applied to the preview.
        }
    }

    private void RemoveAccordionAction(AccordionPreviewItem item, AccordionPreviewAction action)
    {
        item.Actions.Remove(action);
        RebuildPreviewNode();
    }

    private void SetAccordionActionLabel(AccordionPreviewItem item, AccordionPreviewAction action, string? value)
    {
        action.Label = string.IsNullOrWhiteSpace(value) ? "Unnamed action" : value;
        RebuildPreviewNode();
    }

    private void SetAccordionActionAppearance(AccordionPreviewItem item, AccordionPreviewAction action, string? value)
    {
        if (Enum.TryParse<ButtonAppearance>(value, true, out var appearance))
        {
            action.Appearance = appearance;
            RebuildPreviewNode();
        }
    }

    private void SetAccordionActionVariant(AccordionPreviewAction action, string? value)
    {
        if (Enum.TryParse<ButtonVariant>(value, true, out var variant))
        {
            action.Variant = variant;
            RebuildPreviewNode();
        }
    }

    private void SetAccordionSelectionMode(string? value)
    {
        if (Enum.TryParse<AccordionSelectionMode>(value, true, out var mode))
        {
            State.AccordionSelectionMode = mode;
            RebuildPreviewNode();
        }
    }

    private void SetAccordionAllowCollapse(bool value)
    {
        State.AccordionAllowCollapse = value;
        RebuildPreviewNode();
    }

    private void SetAccordionDisabled(bool value)
    {
        State.AccordionDisabled = value;
        RebuildPreviewNode();
    }

    private void SetAccordionAnimationDuration(string? value)
    {
        if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var duration))
        {
            State.AccordionAnimationDuration = Math.Clamp(duration, 0, 3000);
            RebuildPreviewNode();
        }
    }

    private static object CreatePreviewOptions(Type valueType, ComponentNode node)
    {
        var selectedValue = node.Properties.TryGetValue("Value", out var valueNode) && valueNode is not null
            ? JsonSerializer.Deserialize(valueNode.ToJsonString(), valueType, ExplorerJsonOptions)
            : valueType == typeof(string) ? "designer-option-1" : Activator.CreateInstance(valueType);
        var optionType = typeof(SelectOption<>).MakeGenericType(valueType);
        var options = (System.Collections.IList)typeof(List<>).MakeGenericType(optionType).GetConstructor(Type.EmptyTypes)!.Invoke(null);
        var option = Activator.CreateInstance(optionType)!;
        optionType.GetProperty(nameof(SelectOption<object>.Value))!.SetValue(option, selectedValue);
        optionType.GetProperty(nameof(SelectOption<object>.Label))!.SetValue(option, "Preview option");
        options.Add(option);
        return options;
    }

    private RenderFragment CreateExplorerSlot(ComponentSlot slot) => builder =>
    {
        var sequence = 0;
        if (!string.IsNullOrEmpty(slot.TextContent))
            builder.AddContent(sequence++, slot.TextContent);

        foreach (var child in slot.Children)
        {
            if (!Registry.TryGet(child.Component, out var childDescriptor) || childDescriptor is null)
                continue;

            var childType = TypeResolver.Resolve(childDescriptor, child);
            var childParameters = BuildComponentParameters(childDescriptor, child, childType);
            builder.OpenComponent(sequence++, childType);
            builder.SetKey(child.Id);
            builder.AddMultipleAttributes(sequence++, childParameters);
            builder.CloseComponent();
        }
    };

    private object CreateEventCallback(
        Type callbackType,
        ComponentDescriptor descriptor,
        ComponentNode node,
        string parameterName)
    {
        if (callbackType == typeof(EventCallback))
            return EventCallback.Factory.Create(this, () => HandleComponentEventAsync(descriptor, node, parameterName, null));

        if (!callbackType.IsGenericType || callbackType.GetGenericTypeDefinition() != typeof(EventCallback<>))
            throw new NotSupportedException($"Event parameter '{parameterName}' uses unsupported callback type '{callbackType.Name}'.");

        var argumentType = callbackType.GetGenericArguments()[0];
        var factory = GetType().GetMethod(nameof(CreateGenericEventCallback), BindingFlags.Instance | BindingFlags.NonPublic)!;
        return factory.MakeGenericMethod(argumentType).Invoke(this, [descriptor, node, parameterName])!;
    }

    private EventCallback<TValue> CreateGenericEventCallback<TValue>(
        ComponentDescriptor descriptor,
        ComponentNode node,
        string parameterName) =>
        EventCallback.Factory.Create<TValue>(this, value => HandleComponentEventAsync(descriptor, node, parameterName, value));

    private Task HandleComponentEventAsync(
        ComponentDescriptor descriptor,
        ComponentNode node,
        string parameterName,
        object? value)
    {
        var valueParameterName = parameterName.EndsWith("Changed", StringComparison.OrdinalIgnoreCase)
            ? parameterName[..^"Changed".Length]
            : null;
        var valueParameter = valueParameterName is null
            ? null
            : descriptor.Parameters.FirstOrDefault(parameter =>
                string.Equals(parameter.Name, valueParameterName, StringComparison.OrdinalIgnoreCase) &&
                (parameter.Kind is ComponentParameterKind.Property or ComponentParameterKind.Binding));

        if (valueParameter is not null)
        {
            var parameterType = GetParameterType(valueParameter, node.Id == PreviewNode?.Id ? PreviewComponentType : TypeResolver.Resolve(descriptor, node));
            var targetType = Nullable.GetUnderlyingType(parameterType) ?? parameterType;
            var jsonValue = value is null ? null : JsonSerializer.SerializeToNode(value, targetType, ExplorerJsonOptions);
            if (node.Id == PreviewNode?.Id)
            {
                State.ParameterValues[valueParameter.Name] = jsonValue;
                State.EditedParameters.Add(valueParameter.Name);
                RebuildPreviewNode(recreateComponent: false);
            }
            else
            {
                node.Properties[valueParameter.Name] = jsonValue;
                if (!State.EditedSampleChildProperties.TryGetValue(node.Id, out var edited))
                {
                    edited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    State.EditedSampleChildProperties[node.Id] = edited;
                }
                edited.Add(valueParameter.Name);
                RebuildPreviewNode();
            }
        }
        else
        {
            _interactionMessage = $"{descriptor.Name} · {parameterName} triggered";
        }

        return InvokeAsync(StateHasChanged);
    }

    private object? CreateValueExpression(ComponentParameterDescriptor parameter, ComponentNode node, Type componentType)
    {
        var expressionType = GetParameterType(parameter, componentType);
        if (!expressionType.IsGenericType || expressionType.GetGenericTypeDefinition() != typeof(Expression<>))
            return null;

        var delegateType = expressionType.GetGenericArguments()[0];
        if (!delegateType.IsGenericType || delegateType.GetGenericTypeDefinition() != typeof(Func<>))
            return null;

        var valueType = delegateType.GetGenericArguments()[0];
        var valueName = parameter.Name[..^"Expression".Length];
        var rawValue = node.Properties.TryGetValue(valueName, out var valueNode) && valueNode is not null
            ? JsonSerializer.Deserialize(valueNode.ToJsonString(), valueType, ExplorerJsonOptions)
            : null;
        var holderType = typeof(ExplorerValueHolder<>).MakeGenericType(valueType);
        if (!_previewValueHolders.TryGetValue(valueType, out var holder))
        {
            holder = Activator.CreateInstance(holderType)!;
            _previewValueHolders[valueType] = holder;
        }
        holderType.GetProperty(nameof(ExplorerValueHolder<object>.Value))!.SetValue(holder, rawValue);
        var member = Expression.Property(Expression.Constant(holder), nameof(ExplorerValueHolder<object>.Value));
        return Expression.Lambda(delegateType, member);
    }

    private void ToggleFullScreen() => State.IsFullScreen = !State.IsFullScreen;

    private static bool IsAnimationAwareParameter(ComponentParameterDescriptor parameter)
    {
        if (parameter.Name.Contains("animat", StringComparison.OrdinalIgnoreCase) ||
            parameter.Description.Contains("animat", StringComparison.OrdinalIgnoreCase))
            return true;

        return HasNestedAnimationSetting(parameter.ParameterType, 0, new HashSet<Type>());
    }

    private static bool HasNestedAnimationSetting(Type type, int depth, HashSet<Type> visited)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        if (depth >= 3 || type == typeof(string) || type.IsPrimitive || type.IsEnum || !visited.Add(type))
            return false;

        return type.GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .Any(property => property.Name.Contains("animat", StringComparison.OrdinalIgnoreCase) ||
                             HasNestedAnimationSetting(property.PropertyType, depth + 1, visited));
    }

    private void PlayAnimation() => _animationPlaybackGeneration++;

    private void ToggleAnimationLoop()
    {
        if (_isAnimationLooping)
        {
            StopAnimationLoop();
            return;
        }

        _isAnimationLooping = true;
        var cancellation = new CancellationTokenSource();
        _animationLoopCancellation = cancellation;
        _ = RunAnimationLoopAsync(cancellation);
    }

    private async Task RunAnimationLoopAsync(CancellationTokenSource cancellation)
    {
        try
        {
            while (true)
            {
                await Task.Delay(TimeSpan.FromSeconds(1.6), cancellation.Token);
                await InvokeAsync(() =>
                {
                    _animationPlaybackGeneration++;
                    StateHasChanged();
                });
            }
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            // The loop was stopped or the selected component changed.
        }
        finally
        {
            cancellation.Dispose();
            if (ReferenceEquals(_animationLoopCancellation, cancellation))
            {
                _animationLoopCancellation = null;
                _isAnimationLooping = false;
                if (!_isDisposed)
                    await InvokeAsync(StateHasChanged);
            }
        }
    }

    private void StopAnimationLoop()
    {
        _isAnimationLooping = false;
        _animationLoopCancellation?.Cancel();
        _animationLoopCancellation = null;
    }

    public void Dispose()
    {
        _isDisposed = true;
        StopAnimationLoop();
    }

    private void HandleKeyDown(KeyboardEventArgs args)
    {
        if (args.Key == "Escape")
            State.IsFullScreen = false;
    }
}

internal sealed class ExplorerValueHolder<T>
{
    public T? Value { get; set; }
}
