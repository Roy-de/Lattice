namespace Lattice.SDUI.Definitions.Actions;

public interface ISduiActionHandler
{
    string Name { get; }

    Task ExecuteAsync(SduiActionContext context, CancellationToken cancellationToken = default);
}