namespace Artmann.Wfc;

/// <summary>
/// Fills a problem's cells: takes the cell with the fewest tiles left, picks one by weight, narrows the others, and
/// starts over with new numbers when a cell is left with none. Integers only, so a seed gives the same filling
/// everywhere.
/// </summary>
public static class WfcSolver
{
    /// <summary>On success <paramref name="tiles"/> holds each cell's tile, else it is empty.</summary>
    public static bool TrySolve(WfcProblem problem, ulong seed, out int[] tiles, int attempts = 10)
    {
        var random = new WfcRandom(seed);
        for (var attempt = 0; attempt < attempts; attempt++)
        {
            var run = new Run(problem);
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
        private readonly WfcModel _model;
        private readonly ITopology _topology;
        private readonly int _tileCount;
        private readonly bool[] _possible;
        private readonly int[] _left;
        private readonly Queue<int> _changed = new();
        private readonly bool[] _queued;

        // Per limit: how many cells are down to its tiles alone.
        private readonly int[] _used;
        private readonly bool[,] _counted;

        public Run(WfcProblem problem)
        {
            _model = problem.Model;
            _topology = problem.Topology;
            _tileCount = _model.TileCount;
            _possible = problem.CopyDomains();
            _left = new int[_topology.CellCount];
            _queued = new bool[_topology.CellCount];
            _used = new int[_model.Limits.Count];
            _counted = new bool[_model.Limits.Count, _topology.CellCount];
        }

        public bool Fill(ref WfcRandom random, out int[] tiles)
        {
            tiles = [];
            if (!Start())
            {
                return false;
            }

            var open = new List<int>();
            while (true)
            {
                if (!Propagate())
                {
                    return false;
                }

                var fewest = int.MaxValue;
                open.Clear();
                for (var cell = 0; cell < _left.Length; cell++)
                {
                    if (_left[cell] < 2 || _left[cell] > fewest)
                    {
                        continue;
                    }

                    if (_left[cell] < fewest)
                    {
                        fewest = _left[cell];
                        open.Clear();
                    }

                    open.Add(cell);
                }

                if (open.Count == 0)
                {
                    break;
                }

                if (!Collapse(open[random.Next(open.Count)], ref random))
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
                for (var tile = 0; tile < _tileCount; tile++)
                {
                    _left[cell] += _possible[cell * _tileCount + tile] ? 1 : 0;
                }

                Enqueue(cell);
            }

            // A limit of none bans its tiles before any cell holds one.
            for (var limit = 0; limit < _used.Length; limit++)
            {
                if (_model.Limits[limit].Max == 0 && !BanElsewhere(limit))
                {
                    return false;
                }
            }

            for (var cell = 0; cell < _left.Length; cell++)
            {
                if (_left[cell] == 0 || (_left[cell] == 1 && !Settle(cell)))
                {
                    return false;
                }
            }

            return true;
        }

        private bool Collapse(int cell, ref WfcRandom random)
        {
            var total = 0;
            for (var tile = 0; tile < _tileCount; tile++)
            {
                total += _possible[cell * _tileCount + tile] ? _model.Weight(tile) : 0;
            }

            // Only weightless tiles left: any of them.
            var isEven = total == 0;
            var pick = random.Next(isEven ? _left[cell] : total);
            var chosen = -1;
            for (var tile = 0; tile < _tileCount && chosen < 0; tile++)
            {
                if (!_possible[cell * _tileCount + tile])
                {
                    continue;
                }

                pick -= isEven ? 1 : _model.Weight(tile);
                if (pick < 0)
                {
                    chosen = tile;
                }
            }

            for (var tile = 0; tile < _tileCount; tile++)
            {
                if (tile != chosen && _possible[cell * _tileCount + tile] && !Remove(cell, tile))
                {
                    return false;
                }
            }

            return true;
        }

        private bool Remove(int cell, int tile)
        {
            _possible[cell * _tileCount + tile] = false;
            _left[cell]--;
            Enqueue(cell);
            return _left[cell] > 0 && (_left[cell] > 1 || Settle(cell));
        }

        // A cell down to one tile counts against that tile's limits.
        private bool Settle(int cell)
        {
            var tile = Only(cell);
            for (var limit = 0; limit < _used.Length; limit++)
            {
                var (max, tiles) = _model.Limits[limit];
                if (_counted[limit, cell] || Array.IndexOf(tiles, tile) < 0)
                {
                    continue;
                }

                _counted[limit, cell] = true;
                _used[limit]++;
                if (_used[limit] > max || (_used[limit] == max && !BanElsewhere(limit)))
                {
                    return false;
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
                    // A cell already down to this tile is counted when its turn comes, and breaks the limit then.
                    var isOpen = !_counted[limit, cell] && _left[cell] > 1 && _possible[cell * _tileCount + tile];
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
            while (_changed.Count > 0)
            {
                var cell = _changed.Dequeue();
                _queued[cell] = false;
                for (var direction = 0; direction < _topology.DirectionCount; direction++)
                {
                    var next = _topology.Neighbour(cell, direction);
                    if (next < 0)
                    {
                        continue;
                    }

                    for (var tile = 0; tile < _tileCount; tile++)
                    {
                        if (_possible[next * _tileCount + tile] && !HasSupport(cell, direction, tile)
                            && !Remove(next, tile))
                        {
                            return false;
                        }
                    }
                }
            }

            return true;
        }

        // Whether some tile left in the cell allows this one beside it.
        private bool HasSupport(int cell, int direction, int tile)
        {
            for (var own = 0; own < _tileCount; own++)
            {
                if (_possible[cell * _tileCount + own] && _model.Allows(own, direction, tile))
                {
                    return true;
                }
            }

            return false;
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
            var tile = 0;
            while (!_possible[cell * _tileCount + tile])
            {
                tile++;
            }

            return tile;
        }
    }
}
