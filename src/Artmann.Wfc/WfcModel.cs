namespace Artmann.Wfc;

/// <summary>
/// The tiles and the rules between them, shared by any number of problems. A tile is the number
/// <see cref="AddTile"/> gave it. Every tile may stand beside every other until a rule says otherwise.
/// </summary>
public sealed class WfcModel
{
    private readonly List<int> _weights = new();
    private readonly HashSet<(int Tile, int Direction, int Other)> _forbidden = new();
    private readonly List<(int Max, int[] Tiles)> _limits = new();
    private int _totalWeight;

    public int TileCount => _weights.Count;

    internal IReadOnlyList<(int Max, int[] Tiles)> Limits => _limits;

    // The highest direction a rule names: a topology must have it.
    internal int LastDirection { get; private set; } = -1;

    /// <summary>
    /// How often the tile is picked, against the others. A tile of weight 0 is never picked over another, only
    /// fixed or left as the last one that fits.
    /// </summary>
    public int AddTile(int weight = 1)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(weight);
        // Picking adds up the weights a cell has left.
        ArgumentOutOfRangeException.ThrowIfGreaterThan(weight, int.MaxValue - _totalWeight);
        _totalWeight += weight;
        _weights.Add(weight);
        return _weights.Count - 1;
    }

    /// <summary>
    /// <paramref name="other"/> never stands that way from <paramref name="tile"/>, nor, so, the tile the opposite
    /// way from the other.
    /// </summary>
    public void Forbid(int tile, int direction, int other)
    {
        Check(tile);
        Check(other);
        ArgumentOutOfRangeException.ThrowIfNegative(direction);
        // The opposite direction too.
        LastDirection = Math.Max(LastDirection, direction | 1);
        _forbidden.Add((tile, direction, other));
        _forbidden.Add((other, direction ^ 1, tile));
    }

    /// <summary>
    /// Only these tiles may stand that way from <paramref name="tile"/>. Call it after adding every tile. It says
    /// nothing of the edge: a cell with no neighbour that way takes the tile all the same.
    /// </summary>
    public void Only(int tile, int direction, params int[] allowed)
    {
        Check(tile);
        ArgumentOutOfRangeException.ThrowIfNegative(direction);
        foreach (var other in allowed)
        {
            Check(other);
        }

        for (var other = 0; other < TileCount; other++)
        {
            if (!allowed.Contains(other))
            {
                Forbid(tile, direction, other);
            }
        }
    }

    /// <summary>At most <paramref name="max"/> cells hold one of these tiles, counted together.</summary>
    public void Limit(int max, params int[] tiles)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(max);
        foreach (var tile in tiles)
        {
            Check(tile);
        }

        _limits.Add((max, tiles.Distinct().ToArray()));
    }

    internal int Weight(int tile) => _weights[tile];

    internal bool Allows(int tile, int direction, int other) => !_forbidden.Contains((tile, direction, other));

    internal void Check(int tile)
    {
        if (tile < 0 || tile >= TileCount)
        {
            throw new ArgumentOutOfRangeException(nameof(tile), tile, "No such tile.");
        }
    }
}
