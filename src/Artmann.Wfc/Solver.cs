using System.Numerics;

namespace Artmann.Wfc;

/// <summary>
/// Fills a problem's cells: takes the cell with the fewest tiles left, picks one by weight, narrows the others, and
/// starts over with new numbers when a cell is left with none. Integers only, so a seed gives the same filling
/// everywhere.
/// </summary>
public static class Solver
{
    /// <summary>On success <paramref name="tiles"/> holds each cell's tile, else it is empty.</summary>
    public static bool TrySolve(Problem problem, ulong seed, out int[] tiles, int attempts = 10)
    {
        problem.CheckModel();
        var rules = new CompiledRules(problem);
        var random = new SeededRandom(seed);
        for (var attempt = 0; attempt < attempts; attempt++)
        {
            var run = new Run(problem, rules);
            if (run.Fill(ref random, out tiles) && (problem.Accept?.Invoke(tiles) ?? true))
            {
                return true;
            }
        }

        tiles = [];
        return false;
    }

    // One attempt's domains and what is still to be passed on from them.
    private sealed class Run
    {
        private readonly Model _model;
        private readonly ITopology _topology;
        private readonly CompiledRules _rules;
        private readonly int _words;
        private readonly ulong[] _possible;
        private readonly int[] _left;
        private readonly Queue<int> _changed = new();
        private readonly bool[] _queued;
        private readonly ulong[] _union;

        // The cells by how many tiles they have left: a bit per cell for each number, and how many bits are set.
        private readonly ulong[] _buckets;
        private readonly int[] _bucketSizes;
        private readonly int _cellWords;

        // Per limit and cell: how many of the cell's tiles are outside the limit. At none the cell counts against it.
        private readonly int[] _outside;
        private readonly int[] _used;

        // Limits reached, whose tiles are still to be banned from the other cells.
        private readonly Queue<int> _reached = new();

        public Run(Problem problem, CompiledRules rules)
        {
            _model = problem.Model;
            _topology = problem.Topology;
            _rules = rules;
            _words = rules.Words;
            _possible = problem.CopyDomains();
            _left = new int[_topology.CellCount];
            _queued = new bool[_topology.CellCount];
            _union = new ulong[_words];
            _cellWords = (_topology.CellCount + 63) / 64;
            _buckets = new ulong[checked((rules.TileCount + 1) * _cellWords)];
            _bucketSizes = new int[rules.TileCount + 1];
            _used = new int[rules.InLimit.Length];
            _outside = new int[checked(_used.Length * _topology.CellCount)];
        }

        public bool Fill(ref SeededRandom random, out int[] tiles)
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

                var fewest = 2;
                while (fewest < _bucketSizes.Length && _bucketSizes[fewest] == 0)
                {
                    fewest++;
                }

                if (fewest >= _bucketSizes.Length)
                {
                    break;
                }

                if (!Collapse(CellAt(fewest, random.Next(_bucketSizes[fewest])), ref random))
                {
                    return false;
                }
            }

            tiles = new int[_left.Length];
            for (var cell = 0; cell < tiles.Length; cell++)
            {
                tiles[cell] = Only(cell);
            }

            return true;
        }

        private bool Start()
        {
            for (var cell = 0; cell < _left.Length; cell++)
            {
                for (var word = 0; word < _words; word++)
                {
                    _left[cell] += BitOperations.PopCount(_possible[cell * _words + word]);
                }

                if (_left[cell] == 0)
                {
                    return false;
                }

                AddToBucket(cell);
                Enqueue(cell);
            }

            for (var limit = 0; limit < _used.Length; limit++)
            {
                var max = _model.Limits[limit].Max;
                for (var cell = 0; cell < _left.Length; cell++)
                {
                    var outside = _left[cell];
                    foreach (var tile in _model.Limits[limit].Tiles)
                    {
                        outside -= Has(cell, tile) ? 1 : 0;
                    }

                    _outside[limit * _left.Length + cell] = outside;
                    _used[limit] += outside == 0 ? 1 : 0;
                }

                if (_used[limit] > max)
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

        private bool Collapse(int cell, ref SeededRandom random)
        {
            var total = 0;
            for (var tile = 0; tile < _rules.TileCount; tile++)
            {
                total += Has(cell, tile) ? _rules.Weights[tile] : 0;
            }

            // Only weightless tiles left: any of them.
            var isEven = total == 0;
            var pick = random.Next(isEven ? _left[cell] : total);
            var chosen = -1;
            for (var tile = 0; tile < _rules.TileCount && chosen < 0; tile++)
            {
                if (!Has(cell, tile))
                {
                    continue;
                }

                pick -= isEven ? 1 : _rules.Weights[tile];
                if (pick < 0)
                {
                    chosen = tile;
                }
            }

            for (var tile = 0; tile < _rules.TileCount; tile++)
            {
                if (tile != chosen && Has(cell, tile) && !Remove(cell, tile))
                {
                    return false;
                }
            }

            return true;
        }

        private bool Remove(int cell, int tile)
        {
            _possible[cell * _words + tile / 64] &= ~(1UL << tile);
            RemoveFromBucket(cell);
            _left[cell]--;
            AddToBucket(cell);
            Enqueue(cell);
            if (_left[cell] == 0)
            {
                return false;
            }

            for (var limit = 0; limit < _used.Length; limit++)
            {
                if (_rules.InLimit[limit][tile] || --_outside[limit * _left.Length + cell] > 0)
                {
                    continue;
                }

                var max = _model.Limits[limit].Max;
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

        // The limit is reached: no cell that isn't counted may take one of its tiles.
        private bool BanElsewhere(int limit)
        {
            foreach (var tile in _model.Limits[limit].Tiles)
            {
                for (var cell = 0; cell < _left.Length; cell++)
                {
                    var isOpen = _outside[limit * _left.Length + cell] > 0 && Has(cell, tile);
                    if (isOpen && !Remove(cell, tile))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private bool Propagate()
        {
            while (true)
            {
                if (_reached.TryDequeue(out var limit))
                {
                    if (!BanElsewhere(limit))
                    {
                        return false;
                    }

                    continue;
                }

                if (!_changed.TryDequeue(out var cell))
                {
                    return true;
                }

                _queued[cell] = false;
                for (var direction = 0; direction < _rules.Directions; direction++)
                {
                    var next = _topology.Neighbour(cell, direction);
                    if (next >= 0 && !Narrow(cell, direction, next))
                    {
                        return false;
                    }
                }
            }
        }

        // Takes from the neighbour every tile that no tile left in the cell allows beside it.
        private bool Narrow(int cell, int direction, int next)
        {
            Array.Clear(_union);
            for (var word = 0; word < _words; word++)
            {
                for (var bits = _possible[cell * _words + word]; bits != 0; bits &= bits - 1)
                {
                    var offset = _rules.Offset(direction, word * 64 + BitOperations.TrailingZeroCount(bits));
                    for (var i = 0; i < _words; i++)
                    {
                        _union[i] |= _rules.Allowed[offset + i];
                    }
                }
            }

            for (var word = 0; word < _words; word++)
            {
                for (var bits = _possible[next * _words + word] & ~_union[word]; bits != 0; bits &= bits - 1)
                {
                    if (!Remove(next, word * 64 + BitOperations.TrailingZeroCount(bits)))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private bool Has(int cell, int tile) => (_possible[cell * _words + tile / 64] & (1UL << tile)) != 0;

        private void AddToBucket(int cell)
        {
            _buckets[_left[cell] * _cellWords + cell / 64] |= 1UL << cell;
            _bucketSizes[_left[cell]]++;
        }

        private void RemoveFromBucket(int cell)
        {
            _buckets[_left[cell] * _cellWords + cell / 64] &= ~(1UL << cell);
            _bucketSizes[_left[cell]]--;
        }

        // The bucket's cell at this place, counting from the lowest.
        private int CellAt(int bucket, int place)
        {
            var word = 0;
            var bits = _buckets[bucket * _cellWords];
            while (place >= BitOperations.PopCount(bits))
            {
                place -= BitOperations.PopCount(bits);
                bits = _buckets[bucket * _cellWords + ++word];
            }

            for (; place > 0; place--)
            {
                bits &= bits - 1;
            }

            return word * 64 + BitOperations.TrailingZeroCount(bits);
        }

        private void Enqueue(int cell)
        {
            if (!_queued[cell])
            {
                _queued[cell] = true;
                _changed.Enqueue(cell);
            }
        }

        private int Only(int cell)
        {
            var word = 0;
            while (_possible[cell * _words + word] == 0)
            {
                word++;
            }

            return word * 64 + BitOperations.TrailingZeroCount(_possible[cell * _words + word]);
        }
    }
}
