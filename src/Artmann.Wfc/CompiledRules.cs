namespace Artmann.Wfc;

// A model's rules laid out for one solve: bits instead of lookups.
internal sealed class CompiledRules
{
    public CompiledRules(Problem problem)
    {
        var model = problem.Model;
        TileCount = problem.TileCount;
        Words = problem.Words;
        Directions = problem.Topology.DirectionCount;
        Allowed = new ulong[checked(Directions * TileCount * Words)];
        Weights = new int[TileCount];
        for (var tile = 0; tile < TileCount; tile++)
        {
            Weights[tile] = model.Weight(tile);
            for (var direction = 0; direction < Directions; direction++)
            {
                for (var other = 0; other < TileCount; other++)
                {
                    if (model.Allows(tile, direction, other))
                    {
                        Bits.Add(Allowed.AsSpan(Offset(direction, tile), Words), other);
                    }
                }
            }
        }

        InLimit = new bool[model.Limits.Count][];
        for (var limit = 0; limit < InLimit.Length; limit++)
        {
            InLimit[limit] = new bool[TileCount];
            foreach (var tile in model.Limits[limit].Tiles)
            {
                InLimit[limit][tile] = true;
            }
        }
    }

    public int TileCount { get; }
    public int Words { get; }
    public int Directions { get; }

    // Per direction and tile: the tiles that may stand that way from it.
    public ulong[] Allowed { get; }

    public int[] Weights { get; }

    // Per limit and tile.
    public bool[][] InLimit { get; }

    public int Offset(int direction, int tile) => (direction * TileCount + tile) * Words;
}
