namespace Artmann.Wfc;

/// <summary>
/// The cells to fill and how they touch. Directions come in opposite pairs: 0 and 1, 2 and 3, and so on, and the
/// neighbour of a cell's neighbour the opposite way is the cell itself.
/// </summary>
public interface ITopology
{
    int CellCount { get; }

    /// <summary>Even.</summary>
    int DirectionCount { get; }

    /// <summary>The cell next to this one that way, or -1 when there is none.</summary>
    int Neighbour(int cell, int direction);
}
