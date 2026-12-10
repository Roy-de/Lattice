namespace Lattice.SDUI.Definitions.Actions;

using System.Diagnostics;

public sealed class ShowMessageActionHandler : ISduiActionHandler
{
    public string Name => "ShowMessage";

    public Task ExecuteAsync(SduiActionContext context, CancellationToken cancellationToken = default)
    {
        var message = context.Parameters["message"]?.GetValue<string>();

        Debug.WriteLine("[SDUI ACTION] ShowMessage executed");
        Debug.WriteLine($"[SDUI ACTION] Component: {context.ComponentName}");
        Debug.WriteLine($"[SDUI ACTION] Component ID: {context.ComponentId}");
        Debug.WriteLine($"[SDUI ACTION] Event: {context.EventName}");
        Debug.WriteLine($"[SDUI ACTION] Message: {message}");

        return Task.CompletedTask;
    }
}