using System.Linq.Expressions;

namespace Lattice.Shared.Rendering;

internal sealed class SduiValueHolder<T>
{
    public T? Value { get; set; }
}

internal static class SduiValueExpressionFactory
{
    public static (object Holder, LambdaExpression Expression) Create(
        Type valueType,
        object? value)
    {
        var holderType = typeof(SduiValueHolder<>)
            .MakeGenericType(valueType);

        var holder = Activator.CreateInstance(holderType)!;

        var valueProperty = holderType.GetProperty(
            nameof(SduiValueHolder<object>.Value))!;

        valueProperty.SetValue(holder, value);

        var memberExpression = Expression.Property(
            Expression.Constant(holder),
            valueProperty);

        var delegateType = typeof(Func<>).MakeGenericType(valueType);

        var expression = Expression.Lambda(
            delegateType,
            memberExpression);

        return (holder, expression);
    }

    public static void Update(object holder, object? value)
    {
        var property = holder.GetType().GetProperty(
            nameof(SduiValueHolder<object>.Value))!;

        property.SetValue(holder, value);
    }
}