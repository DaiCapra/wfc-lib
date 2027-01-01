namespace Artmann.Wfc;

// The tiles each cell may still hold during one attempt.
internal sealed class Domains
{
    private readonly ulong[] _possible;
    private readonly int[] _counts;
    private readonly int _words;
    private readonly CellBuckets _buckets;

    // Takes over the sets: a bit per tile, a model's words to a cell.
    public Domains(ulong[] possible, int cellCount, CompiledRules rules)
    {
        _possible = possible;
        _words = rules.Words;
        _counts = new int[cellCount];
        _buckets = new CellBuckets(cellCount, rules.TileCount);
        for (var cell = 0; cell < cellCount; cell++)
        {
            _counts[cell] = Bits.Count(Of(cell));
            _buckets.Add(cell, _counts[cell]);
        }
    }

    public int CellCount => _counts.Length;

    public ReadOnlySpan<ulong> Of(int cell) => _possible.AsSpan(cell * _words, _words);

    public int Count(int cell) => _counts[cell];

    public bool Has(int cell, int tile) => Bits.Has(Of(cell), tile);

    // The cell must hold the tile.
    public void Remove(int cell, int tile)
    {
        Bits.Remove(_possible.AsSpan(cell * _words, _words), tile);
        _buckets.Remove(cell, _counts[cell]);
        _counts[cell]--;
        _buckets.Add(cell, _counts[cell]);
    }

    public bool TryPickUndecided(ref SeededRandom random, out int cell) =>
        _buckets.TryPickUndecided(ref random, out cell);

    // Each cell's tile, once all are down to one.
    public int[] ToTiles()
    {
        var tiles = new int[CellCount];
        for (var cell = 0; cell < tiles.Length; cell++)
        {
            tiles[cell] = Bits.First(Of(cell));
        }

        return tiles;
    }
}
