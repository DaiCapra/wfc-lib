namespace Artmann.Wfc;

// The cells by how many tiles they have left, so the one with the fewest is found without looking at every cell.
internal sealed class CellBuckets
{
    // For each number of tiles, a set of cells and its size.
    private readonly ulong[] _cells;
    private readonly int[] _sizes;
    private readonly int _words;

    public CellBuckets(int cellCount, int tileCount)
    {
        _words = Bits.WordsFor(cellCount);
        _cells = new ulong[checked((tileCount + 1) * _words)];
        _sizes = new int[tileCount + 1];
    }

    public void Add(int cell, int tilesLeft)
    {
        Bits.Add(Bucket(tilesLeft), cell);
        _sizes[tilesLeft]++;
    }

    public void Remove(int cell, int tilesLeft)
    {
        Bits.Remove(Bucket(tilesLeft), cell);
        _sizes[tilesLeft]--;
    }

    // One of the cells with the fewest tiles left above one, by a random number; false when every cell is down to one.
    public bool TryPickUndecided(ref SeededRandom random, out int cell)
    {
        for (var tilesLeft = 2; tilesLeft < _sizes.Length; tilesLeft++)
        {
            if (_sizes[tilesLeft] > 0)
            {
                cell = Bits.At(Bucket(tilesLeft), random.Next(_sizes[tilesLeft]));
                return true;
            }
        }

        cell = -1;
        return false;
    }

    private Span<ulong> Bucket(int tilesLeft) => _cells.AsSpan(tilesLeft * _words, _words);
}
