namespace Lattice.Designer.Operations.Interfaces;

public interface IDesignerOperation
{
    string Description { get; }

    void Execute();

    void Undo();
}