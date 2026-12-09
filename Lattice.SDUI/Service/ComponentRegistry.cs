using Lattice.SDUI.Component;

namespace Lattice.SDUI.Service;

public sealed class ComponentRegistry
{
    private readonly Dictionary<string, ComponentDescriptor> _components =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly object _sync = new();

    public void Register(ComponentDescriptor descriptor)
    {
        ArgumentNullException.ThrowIfNull(descriptor);

        ArgumentException.ThrowIfNullOrWhiteSpace(descriptor.Name);

        lock (_sync)
        {
            if (_components.ContainsKey(descriptor.Name))
            {
                throw new InvalidOperationException(
                    $"Component '{descriptor.Name}' is already registered.");
            }

            _components.Add(descriptor.Name, descriptor);
        }
    }

    public void RegisterRange(
        IEnumerable<ComponentDescriptor> descriptors)
    {
        ArgumentNullException.ThrowIfNull(descriptors);

        var items = descriptors.ToList();

        lock (_sync)
        {
            var names = new HashSet<string>(
                _components.Keys,
                StringComparer.OrdinalIgnoreCase);

            foreach (var item in items)
            {
                if (!names.Add(item.Name))
                {
                    throw new InvalidOperationException(
                        $"Component '{item.Name}' is already registered.");
                }
            }

            foreach (var item in items)
                _components.Add(item.Name, item);
        }
    }

    public bool TryGet(
        string name,
        out ComponentDescriptor? descriptor)
    {
        lock (_sync)
        {
            return _components.TryGetValue(name, out descriptor);
        }
    }

    public ComponentDescriptor Get(string name)
    {
        lock (_sync)
        {
            return _components.TryGetValue(name, out var descriptor)
                ? descriptor
                : throw new KeyNotFoundException(
                    $"Component '{name}' is not registered.");
        }
    }

    public IReadOnlyList<ComponentDescriptor> GetAll()
    {
        lock (_sync)
        {
            return _components.Values
                .OrderBy(x => x.Category)
                .ThenBy(x => x.Name)
                .ToList();
        }
    }

    public IReadOnlyList<ComponentDescriptor> GetByCategory(
        string category)
    {
        lock (_sync)
        {
            return _components.Values
                .Where(x => string.Equals(
                    x.Category,
                    category,
                    StringComparison.OrdinalIgnoreCase))
                .OrderBy(x => x.Name)
                .ToList();
        }
    }

    public bool Contains(string name)
    {
        lock (_sync)
        {
            return _components.ContainsKey(name);
        }
    }

    public int Count
    {
        get
        {
            lock (_sync)
                return _components.Count;
        }
    }
}