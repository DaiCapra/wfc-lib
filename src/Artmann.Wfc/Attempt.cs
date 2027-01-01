using System.Numerics;

namespace Artmann.Wfc;

// One try at filling a problem: collapses a cell, passes on what that rules out, and again.
internal sealed class Attempt
{
    private readonly ITopology _topology;
    private readonly CompiledRules _rules;
    private readonly Domains _domains;
    private readonly CountLimits _limits;

    // Cells that lost tiles, whose neighbours are still to be narrowed.
    private readonly Queue<int> _changed = new();
    private readonly bool[] _queued;

    private readonly ulong[] _supported;

    public Attempt(Problem problem, CompiledRules rules)
    {
        _topology = problem.Topology;
        _rules = rules;
        _domains = new Domains(problem.CopyDomains(), _topology.CellCount, rules);
        _limits = new CountLimits(problem.Model.Limits, rules, _topology.CellCount);
        _queued = new bool[_topology.CellCount];
        _supported = new ulong[rules.Words];
    }

    public bool TryFill(ref SeededRandom random, out int[] tiles)
    {
        tiles = [];
        if (!Start())
        {
            return false;
        }

        while (true)
        {
            if (!Propagate())
            {
                return false;
            }

            if (!_domains.TryPickUndecided(ref random, out var cell))
            {
                break;
            }

            if (!Collapse(cell, ref random))
            {
                return false;
            }
        }

        tiles = _domains.ToTiles();
        return true;
    }

    private bool Start()
    {
        for (var cell = 0; cell < _domains.CellCount; cell++)
        {
            if (_domains.Count(cell) == 0)
            {
                return false;
            }

            Enqueue(cell);
        }

        return _limits.TryStart(_domains);
    }

    private bool Collapse(int cell, ref SeededRandom random)
    {
        var chosen = PickTile(cell, ref random);
        for (var tile = 0; tile < _rules.TileCount; tile++)
        {
            if (tile != chosen && _domains.Has(cell, tile) && !Remove(cell, tile))
            {
                return false;
            }
        }

        return true;
    }

    // One of the cell's tiles, by weight.
    private int PickTile(int cell, ref SeededRandom random)
    {
        var total = 0;
        for (var tile = 0; tile < _rules.TileCount; tile++)
        {
            total += _domains.Has(cell, tile) ? _rules.Weights[tile] : 0;
        }

        // Only weightless tiles left: any of them.
        var isEven = total == 0;
        var pick = random.Next(isEven ? _domains.Count(cell) : total);
        for (var tile = 0; tile < _rules.TileCount; tile++)
        {
            if (!_domains.Has(cell, tile))
            {
                continue;
            }

            pick -= isEven ? 1 : _rules.Weights[tile];
            if (pick < 0)
            {
                return tile;
            }
        }

        throw new InvalidOperationException("The cell has no tile to pick.");
    }

    // False when this leaves the cell with no tile, or a limit over.
    private bool Remove(int cell, int tile)
    {
        _domains.Remove(cell, tile);
        Enqueue(cell);
        return _domains.Count(cell) > 0 && _limits.TryRemove(cell, tile);
    }

    private void Enqueue(int cell)
    {
        if (!_queued[cell])
        {
            _queued[cell] = true;
            _changed.Enqueue(cell);
        }
    }

    // Reached limits go first, then changed cells, until neither is left.
    private bool Propagate()
    {
        while (true)
        {
            if (_limits.TryTakeReached(out var limit))
            {
                if (!BanElsewhere(limit))
                {
                    return false;
                }
            }
            else if (_changed.TryDequeue(out var cell))
            {
                _queued[cell] = false;
                if (!NarrowNeighbours(cell))
                {
                    return false;
                }
            }
            else
            {
                return true;
            }
        }
    }

    // The limit is reached: no cell that isn't counted may take one of its tiles.
    private bool BanElsewhere(int limit)
    {
        foreach (var tile in _limits.Tiles(limit))
        {
            for (var cell = 0; cell < _domains.CellCount; cell++)
            {
                var isOpen = !_limits.Counts(limit, cell) && _domains.Has(cell, tile);
                if (isOpen && !Remove(cell, tile))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private bool NarrowNeighbours(int cell)
    {
        for (var direction = 0; direction < _rules.Directions; direction++)
        {
            var next = _topology.Neighbour(cell, direction);
            if (next >= 0 && !Narrow(cell, direction, next))
            {
                return false;
            }
        }

        return true;
    }

    // Takes from the neighbour every tile that no tile left in the cell allows beside it.
    private bool Narrow(int cell, int direction, int next)
    {
        CollectSupported(cell, direction);
        var held = _domains.Of(next);
        for (var word = 0; word < held.Length; word++)
        {
            for (var bits = held[word] & ~_supported[word]; bits != 0; bits &= bits - 1)
            {
                if (!Remove(next, word * 64 + BitOperations.TrailingZeroCount(bits)))
                {
                    return false;
                }
            }
        }

        return true;
    }

    // The tiles that some tile left in the cell allows that way.
    private void CollectSupported(int cell, int direction)
    {
        // The hottest loop: the arrays are held in locals.
        var supported = _supported;
        var allowed = _rules.Allowed;
        Array.Clear(supported);
        var held = _domains.Of(cell);
        for (var word = 0; word < held.Length; word++)
        {
            for (var bits = held[word]; bits != 0; bits &= bits - 1)
            {
                var offset = _rules.Offset(direction, word * 64 + BitOperations.TrailingZeroCount(bits));
                for (var i = 0; i < supported.Length; i++)
                {
                    supported[i] |= allowed[offset + i];
                }
            }
        }
    }
}
