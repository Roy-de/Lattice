
using System.Linq.Expressions;
using System.Reflection;
using Lattice.SDUI.Component;
using Lattice.SDUI.Definitions.Actions;
using Lattice.SDUI.Definitions.Components;
using Lattice.SDUI.Registry.Models;
using Lattice.SDUI.Service;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Lattice.Shared.Rendering;

public partial class SduiComponent : ComponentBase
{
    [Inject]
    public ComponentRegistry Registry { get; set; } = default!;

    [Inject]
    public ComponentTypeResolver TypeResolver { get; set; } = default!;

    [Inject]
    public ComponentParameterConverter ParameterConverter { get; set; } = default!;

    [Inject]
    public ComponentSlotRenderer SlotRenderer { get; set; } = default!;

    [Inject]
    public SduiActionDispatcher ActionDispatcher { get; set; } = default!;

    [Parameter, EditorRequired]
    public ComponentNode Node { get; set; } = default!;
    
    private object? _valueExpressionHolder;
    private Type? _valueExpressionType;
    private LambdaExpression? _valueExpression;    

    private Type? _componentType;

    private IDictionary<string, object> _parameters =
        new Dictionary<string, object>();
    
    [CascadingParameter]
    public SduiRenderContext? RenderContext { get; set; }

    private string GetDesignerNodeClass()
    {
        return RenderContext?.SelectedComponentId == Node.Id
            ? "sdui-designer-node sdui-designer-node--selected"
            : "sdui-designer-node";
    }

    private void AddValueExpression()
    {
        if (_componentType is null)
            return;

        var valueType = GetInputValueType(_componentType);
        
        Console.WriteLine(
            $"[SDUI BINDING] Component: {_componentType.FullName}");

        Console.WriteLine(
            $"[SDUI BINDING] Value type: {valueType?.FullName ?? "NOT FOUND"}");

        Console.WriteLine(
            $"[SDUI BINDING] Parameters: {string.Join(", ", _parameters.Keys)}");


        // This is not an InputBase<TValue> component.
        if (valueType is null)
            return;

        // An actual expression was already supplied.
        if (_parameters.ContainsKey("ValueExpression"))
            return;

        _parameters.TryGetValue("Value", out var value);

        if (_valueExpressionHolder is null ||
            _valueExpressionType != valueType)
        {
            var result = SduiValueExpressionFactory.Create(
                valueType,
                value);

            _valueExpressionHolder = result.Holder;
            _valueExpression = result.Expression;
            _valueExpressionType = valueType;
        }
        else
        {
            SduiValueExpressionFactory.Update(
                _valueExpressionHolder,
                value);
        }

        _parameters["ValueExpression"] = _valueExpression!;
    }

    private static Type? GetInputValueType(Type componentType)
    {
        for (var current = componentType;
             current is not null;
             current = current.BaseType)
        {
            if (!current.IsGenericType)
                continue;

            var genericDefinition = current.GetGenericTypeDefinition();

            if (genericDefinition == typeof(InputBase<>))
                return current.GetGenericArguments()[0];
        }

        return null;
    }

    private Task SelectNode()
    {
        if (RenderContext?.IsDesignMode != true)
            return Task.CompletedTask;

        return RenderContext.OnNodeSelected?.Invoke(Node.Id)
               ?? Task.CompletedTask;
    }

    protected override void OnParametersSet()
    {
        
        ArgumentNullException.ThrowIfNull(Node);

        if (!Registry.TryGet(Node.Component, out var descriptor))
        {
            throw new InvalidOperationException(
                $"Component '{Node.Component}' is not registered. " +
                $"Node ID: '{Node.Id}'.");
        }

        _componentType = TypeResolver.Resolve(descriptor, Node);
        
        Console.WriteLine(
            $"[SDUI NODE] Component: {Node.Component}"
        );

        Console.WriteLine(
            $"[SDUI NODE] Properties: {string.Join(", ", Node.Properties.Select(p => $"{p.Key}={p.Value}"))}"
        );
        
        var properties = ParameterConverter.Convert(
            descriptor,
            Node,
            _componentType);

        var slots = SlotRenderer.RenderSlots(
            descriptor,
            Node);

        _parameters = new Dictionary<string, object>(
            properties,
            StringComparer.OrdinalIgnoreCase);
        
        Console.WriteLine(
            $"[SDUI CONVERTED] Parameters: {string.Join(", ", _parameters.Select(p => $"{p.Key}={p.Value}"))}"
        );

        foreach (var slot in slots)
        {
            if (_parameters.ContainsKey(slot.Key))
            {
                throw new InvalidOperationException(
                    $"Parameter '{slot.Key}' on component '{descriptor.Name}' " +
                    "cannot be supplied as both a property and a content slot.");
            }

            _parameters.Add(slot.Key, slot.Value);
        }

        AddValueExpression();
        AddEventCallbacks(descriptor);
    }

    private void AddEventCallbacks(ComponentDescriptor descriptor)
    {
        if (RenderContext?.IsDesignMode == true)
            return;
        
        foreach (var (eventName, eventDefinition) in Node.Events)
        {
            var eventParameter = descriptor.Parameters.FirstOrDefault(
                parameter =>
                    string.Equals(
                        parameter.Name,
                        eventName,
                        StringComparison.OrdinalIgnoreCase));

            if (eventParameter is null ||
                eventParameter.Kind != ComponentParameterKind.Event)
            {
                throw new InvalidOperationException(
                    $"Event '{eventName}' is not a registered event parameter " +
                    $"on component '{descriptor.Name}'.");
            }

            if (string.IsNullOrWhiteSpace(eventDefinition.Action))
            {
                throw new InvalidOperationException(
                    $"Event '{eventName}' on component '{descriptor.Name}' " +
                    "does not define an action.");
            }

            if (_parameters.ContainsKey(eventParameter.Name))
            {
                throw new InvalidOperationException(
                    $"Parameter '{eventParameter.Name}' on component " +
                    $"'{descriptor.Name}' has already been supplied.");
            }

            var callback = CreateEventCallback(
                eventParameter.ParameterType,
                eventName,
                eventDefinition);

            _parameters.Add(eventParameter.Name, callback);
        }
    }

    private object CreateEventCallback(
        Type parameterType,
        string eventName,
        ComponentEventDefinition definition)
    {
        if (parameterType == typeof(EventCallback))
        {
            return EventCallback.Factory.Create(
                this,
                () => DispatchEventAsync(eventName, definition));
        }

        if (parameterType.IsGenericType &&
            parameterType.GetGenericTypeDefinition() == typeof(EventCallback<>))
        {
            var eventArgsType = parameterType.GetGenericArguments()[0];

            var factoryMethod = GetType().GetMethod(
                nameof(CreateGenericEventCallback),
                BindingFlags.Instance | BindingFlags.NonPublic)!;

            return factoryMethod
                .MakeGenericMethod(eventArgsType)
                .Invoke(this, [eventName, definition])!;
        }

        throw new NotSupportedException(
            $"Event parameter '{eventName}' has unsupported type " +
            $"'{parameterType.FullName}'. Expected EventCallback or EventCallback<T>.");
    }

    private EventCallback<TEventArgs> CreateGenericEventCallback<TEventArgs>(
        string eventName,
        ComponentEventDefinition definition)
    {
        return EventCallback.Factory.Create<TEventArgs>(
            this,
            _ => DispatchEventAsync(eventName, definition));
    }

    private Task DispatchEventAsync(
        string eventName,
        ComponentEventDefinition definition)
    {
        return ActionDispatcher.DispatchAsync(
            definition.Action,
            new SduiActionContext
            {
                ComponentId = Node.Id,
                ComponentName = Node.Component,
                EventName = eventName,
                Parameters = definition.Parameters
            });
    }
}
