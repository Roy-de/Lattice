using Lattice.Designer.Operations.Interfaces;

namespace Lattice.Designer.History.Interfaces;

public interface IDesignerHistory
{
    bool CanUndo { get; }

    bool CanRedo { get; }

    string? UndoDescription { get; }

    string? RedoDescription { get; }

    event Action? HistoryChanged;

    void Execute(IDesignerOperation operation);

    void Undo();

    void Redo();

    void Clear();
}