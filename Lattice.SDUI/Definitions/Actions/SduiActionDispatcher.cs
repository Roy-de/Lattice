namespace Lattice.SDUI.Definitions.Actions;

public sealed class SduiActionDispatcher
{
    private readonly IReadOnlyDictionary<string, ISduiActionHandler> _handlers;

    public SduiActionDispatcher(IEnumerable<ISduiActionHandler> handlers)
    {
        var handlerMap = new Dictionary<string, ISduiActionHandler>(
            StringComparer.OrdinalIgnoreCase);

        foreach (var handler in handlers)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(handler.Name);

            if (!handlerMap.TryAdd(handler.Name, handler))
            {
                throw new InvalidOperationException(
                    $"An SDUI action handler named '{handler.Name}' " +
                    "has already been registered.");
            }
        }

        _handlers = handlerMap;
    }

    public IReadOnlyCollection<string> RegisteredActions => _handlers.Keys.ToArray();

    public async Task DispatchAsync(
        string actionName,
        SduiActionContext context,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actionName);
        ArgumentNullException.ThrowIfNull(context);

        if (!_handlers.TryGetValue(actionName, out var handler))
        {
            throw new InvalidOperationException(
                $"SDUI action '{actionName}' is not registered.");
        }

        await handler.ExecuteAsync(context, cancellationToken);
    }
}