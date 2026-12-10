using Lattice.Designer.History.Interfaces;
using Lattice.Designer.Operations.Interfaces;

namespace Lattice.Designer.History;

public sealed class DesignerHistory : IDesignerHistory
{
    private readonly Stack<IDesignerOperation> _undoStack = [];
    private readonly Stack<IDesignerOperation> _redoStack = [];

    public bool CanUndo => _undoStack.Count > 0;

    public bool CanRedo => _redoStack.Count > 0;

    public string? UndoDescription =>
        _undoStack.TryPeek(out var operation)
            ? operation.Description
            : null;

    public string? RedoDescription =>
        _redoStack.TryPeek(out var operation)
            ? operation.Description
            : null;

    public event Action? HistoryChanged;

    public void Execute(IDesignerOperation operation)
    {
        ArgumentNullException.ThrowIfNull(operation);

        // Execute first. If it fails, do not modify history.
        operation.Execute();

        _undoStack.Push(operation);

        // A new operation invalidates the redo branch.
        _redoStack.Clear();

        NotifyHistoryChanged();
    }

    public void Undo()
    {
        if (!_undoStack.TryPeek(out var operation))
            return;

        // Only move the operation between stacks after Undo succeeds.
        operation.Undo();

        _undoStack.Pop();
        _redoStack.Push(operation);

        NotifyHistoryChanged();
    }

    public void Redo()
    {
        if (!_redoStack.TryPeek(out var operation))
            return;

        // Only move the operation between stacks after Execute succeeds.
        operation.Execute();

        _redoStack.Pop();
        _undoStack.Push(operation);

        NotifyHistoryChanged();
    }

    public void Clear()
    {
        _undoStack.Clear();
        _redoStack.Clear();

        NotifyHistoryChanged();
    }

    private void NotifyHistoryChanged()
    {
        HistoryChanged?.Invoke();
    }
}