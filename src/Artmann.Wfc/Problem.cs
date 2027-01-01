namespace Artmann.Wfc;

/// <summary>
/// One thing to fill: a model on a topology, with what is already known about its cells. The model takes no more tiles
/// once it has a problem.
/// </summary>
public sealed class Problem
{
    // A bit per tile a cell may still hold, Words to a cell.
    private readonly ulong[] _possible;

    public Problem(Model model, ITopology topology)
    {
        if (topology.DirectionCount % 2 != 0)
        {
            throw new ArgumentException("Directions come in opposite pairs.", nameof(topology));
        }

        Model = model;
        Topology = topology;
        TileCount = model.TileCount;
        Words = Math.Max(1, Bits.WordsFor(TileCount));
        _possible = new ulong[checked(topology.CellCount * Words)];
        for (var tile = 0; tile < TileCount; tile++)
        {
            for (var cell = 0; cell < topology.CellCount; cell++)
            {
                Bits.Add(Of(cell), tile);
            }
        }
    }

    public Model Model { get; }
    public ITopology Topology { get; }

    internal int TileCount { get; }
    internal int Words { get; }

    /// <summary>
    /// Turns down a finished filling, for what rules between neighbours can't say, such as whether a path is left.
    /// The solver then tries another.
    /// </summary>
    public Func<IReadOnlyList<int>, bool>? Accept { get; set; }

    public void Fix(int cell, int tile)
    {
        Check(cell, tile);
        for (var other = 0; other < TileCount; other++)
        {
            if (other != tile)
            {
                Ban(cell, other);
            }
        }
    }

    public void Ban(int cell, int tile)
    {
        Check(cell, tile);
        Bits.Remove(Of(cell), tile);
    }

    internal ulong[] CopyDomains() => (ulong[])_possible.Clone();

    // Rules and tiles may have been added since the problem was made.
    internal void CheckModel()
    {
        if (Model.TileCount != TileCount)
        {
            throw new InvalidOperationException("The model got new tiles after this problem was made.");
        }

        if (Model.LastDirection >= Topology.DirectionCount)
        {
            throw new InvalidOperationException("The model has a rule for a direction the topology lacks.");
        }
    }

    private Span<ulong> Of(int cell) => _possible.AsSpan(cell * Words, Words);

    private void Check(int cell, int tile)
    {
        CheckModel();
        Model.Check(tile);
        ArgumentOutOfRangeException.ThrowIfNegative(cell);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(cell, Topology.CellCount);
    }
}
