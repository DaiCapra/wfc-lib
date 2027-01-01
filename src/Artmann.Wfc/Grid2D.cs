namespace Artmann.Wfc;

/// <summary>A rectangle of cells, row by row. North is toward the higher y.</summary>
public sealed class Grid2D : ITopology
{
    public const int East = 0;
    public const int West = 1;
    public const int North = 2;
    public const int South = 3;

    public Grid2D(int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        Width = width;
        Height = height;
        CellCount = checked(width * height);
    }

    public int Width { get; }
    public int Height { get; }
    public int CellCount { get; }
    public int DirectionCount => 4;

    public int Cell(int x, int y)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(x);
        ArgumentOutOfRangeException.ThrowIfNegative(y);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(x, Width);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(y, Height);
        return y * Width + x;
    }

    public (int X, int Y) Position(int cell) => (cell % Width, cell / Width);

    public int Neighbour(int cell, int direction)
    {
        var (x, y) = Position(cell);
        return direction switch
        {
            East => x + 1 < Width ? cell + 1 : -1,
            West => x > 0 ? cell - 1 : -1,
            North => y + 1 < Height ? cell + Width : -1,
            South => y > 0 ? cell - Width : -1,
            _ => throw new ArgumentOutOfRangeException(nameof(direction)),
        };
    }
}
