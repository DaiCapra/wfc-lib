namespace Artmann.Wfc;

// How far each of the model's limits is used during one attempt. A cell counts against a limit once it has no tile
// outside it left, which may be before it is down to one.
internal sealed class CountLimits
{
    private readonly IReadOnlyList<(int Max, int[] Tiles)> _limits;
    private readonly CompiledRules _rules;
    private readonly int _cellCount;

    // Per limit and cell: how many of the cell's tiles are outside the limit.
    private readonly int[] _outside;

    private readonly int[] _used;

    // Limits reached, whose tiles are still to be banned from the other cells.
    private readonly Queue<int> _reached = new();

    public CountLimits(IReadOnlyList<(int Max, int[] Tiles)> limits, CompiledRules rules, int cellCount)
    {
        _limits = limits;
        _rules = rules;
        _cellCount = cellCount;
        _used = new int[limits.Count];
        _outside = new int[checked(limits.Count * cellCount)];
    }

    // Counts what the cells hold to begin with; false when that is already over a limit.
    public bool TryStart(Domains domains)
    {
        for (var limit = 0; limit < _limits.Count; limit++)
        {
            for (var cell = 0; cell < _cellCount; cell++)
            {
                var outside = domains.Count(cell);
                foreach (var tile in _limits[limit].Tiles)
                {
                    outside -= domains.Has(cell, tile) ? 1 : 0;
                }

                _outside[limit * _cellCount + cell] = outside;
                _used[limit] += outside == 0 ? 1 : 0;
            }

            if (_used[limit] > _limits[limit].Max)
            {
                return false;
            }

            if (_used[limit] == _limits[limit].Max)
            {
                _reached.Enqueue(limit);
            }
        }

        return true;
    }

    // False when losing the tile puts the cell over a limit.
    public bool TryRemove(int cell, int tile)
    {
        for (var limit = 0; limit < _used.Length; limit++)
        {
            if (_rules.InLimit[limit][tile] || --_outside[limit * _cellCount + cell] > 0)
            {
                continue;
            }

            var max = _limits[limit].Max;
            if (++_used[limit] > max)
            {
                return false;
            }

            if (_used[limit] == max)
            {
                _reached.Enqueue(limit);
            }
        }

        return true;
    }

    public bool TryTakeReached(out int limit) => _reached.TryDequeue(out limit);

    public int[] Tiles(int limit) => _limits[limit].Tiles;

    public bool Counts(int limit, int cell) => _outside[limit * _cellCount + cell] == 0;
}
