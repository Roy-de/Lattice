using System.ComponentModel;
using System.Reflection;
using Lattice.SDUI.Component;
using Lattice.SDUI.Registry;
using Lattice.SDUI.Registry.Models;
using Microsoft.AspNetCore.Components;

namespace Lattice.SDUI.Service;

public sealed class ComponentScanner
{
    public IReadOnlyList<ComponentDescriptor> Scan(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);

        return GetLoadableTypes(assembly)
            .Where(IsSupportedComponent)
            .Select(CreateDescriptor)
            .Where(descriptor => descriptor is not null)
            .Cast<ComponentDescriptor>()
            .ToList();
    }

    private static bool IsSupportedComponent(Type type)
    {
        if (!type.IsClass || type.IsAbstract)
            return false;

        if (type.ContainsGenericParameters &&
            !type.IsGenericTypeDefinition)
            return false;

        return GetComponentKind(type).HasValue;
    }

    private static ComponentKind? GetComponentKind(Type type)
    {
        if (typeof(LatticeComponentBase).IsAssignableFrom(type))
            return ComponentKind.Standard;

        if (IsInputComponent(type))
            return ComponentKind.Input;

        return null;
    }
    
    static bool InheritsFromGeneric(Type type, Type genericBase)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (current.IsGenericType &&
                current.GetGenericTypeDefinition() == genericBase)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsInputComponent(Type type)
    {
        for (var current = type; current is not null;
             current = current.BaseType)
        {
            if (!current.IsGenericType)
                continue;

            var genericDefinition = current.GetGenericTypeDefinition();

            if (genericDefinition == typeof(LatticeInputBase<>))
                return true;
        }

        return false;
    }

    private static ComponentDescriptor? CreateDescriptor(Type type)
    {
        var metadata = type.GetCustomAttribute<LatticeComponentAttribute>(
            inherit: false);

        // Only explicitly documented components are registered.
        if (metadata is null)
            return null;

        var kind = GetComponentKind(type);

        if (!kind.HasValue)
            return null;

        return new ComponentDescriptor
        {
            Name = metadata.Name,
            Description = metadata.Description,
            Category = metadata.Category,
            Icon = metadata.Icon,
            ComponentType = type,
            Kind = kind.Value,
            Parameters = DiscoverParameters(type)
        };
    }

    private static IReadOnlyList<ComponentParameterDescriptor> DiscoverParameters(Type componentType)
    {
        return componentType
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property =>
                property.IsDefined(typeof(ParameterAttribute), inherit: true))
            .Select(property => CreateParameterDescriptor(componentType, property))
            .ToList();
    }

    private static ComponentParameterDescriptor
        CreateParameterDescriptor(Type componentType, PropertyInfo property)
    {
        var parameter = property.GetCustomAttribute<ParameterAttribute>(
            inherit: true);

        var metadata = property.GetCustomAttribute<LatticeParameterAttribute>(
            inherit: true);

        var type = property.PropertyType;

        var underlyingType = Nullable.GetUnderlyingType(type);

        var effectiveType = underlyingType ?? type;

        var kind = GetParameterKind(componentType, property, parameter!);

        var defaultValue = property
            .GetCustomAttribute<DefaultValueAttribute>()
            ?.Value;

        var enumOptions = effectiveType.IsEnum
            ? Enum.GetNames(effectiveType)
            : [];

        return new ComponentParameterDescriptor
        {
            Name = metadata?.Name ?? property.Name,
            ParameterType = type,
            Kind = kind,
            Description = metadata?.Description ?? string.Empty,
            DefaultValue = defaultValue,
            IsRequired = property.IsDefined(
                typeof(EditorRequiredAttribute), inherit: true),
            IsNullable = underlyingType is not null ||
                         !type.IsValueType,
            IsGeneric = type.IsGenericType,
            Options = enumOptions,
            PropertyInfo = property
        };
    }

    private static ComponentParameterKind GetParameterKind(
        Type componentType,
        PropertyInfo property,
        ParameterAttribute parameter)
    {
        if (parameter.CaptureUnmatchedValues)
            return ComponentParameterKind.UnmatchedAttributes;

        var type = property.PropertyType;

        if (type == typeof(RenderFragment) ||
            type.IsGenericType &&
            type.GetGenericTypeDefinition() == typeof(RenderFragment<>))
        {
            return ComponentParameterKind.Content;
        }

        if (typeof(EventCallback).IsAssignableFrom(type) ||
            type.IsGenericType &&
            type.GetGenericTypeDefinition() == typeof(EventCallback<>))
        {
            return ComponentParameterKind.Event;
        }

        if (IsInputComponent(componentType) &&
            property.Name is "Value" or "ValueChanged" or "ValueExpression")
        {
            return ComponentParameterKind.Binding;
        }

        return ComponentParameterKind.Property;
    }

    private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException exception)
        {
            return exception.Types.OfType<Type>();
        }
    }
}