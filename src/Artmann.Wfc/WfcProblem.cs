namespace Artmann.Wfc;

/// <summary>One thing to fill: a model on a topology, with what is already known about its cells.</summary>
public sealed class WfcProblem
{
    private readonly bool[] _possible;

    public WfcProblem(WfcModel model, ITopology topology)
    {
        Model = model;
        Topology = topology;
        _possible = new bool[topology.CellCount * model.TileCount];
        Array.Fill(_possible, true);
    }

    public WfcModel Model { get; }
    public ITopology Topology { get; }

    /// <summary>
    /// Turns down a finished filling, for what rules between neighbours can't say, such as whether a path is left.
    /// The solver then tries another.
    /// </summary>
    public Func<IReadOnlyList<int>, bool>? Accept { get; set; }

    public void Fix(int cell, int tile)
    {
        Model.Check(tile);
        for (var other = 0; other < Model.TileCount; other++)
        {
            if (other != tile)
            {
                Ban(cell, other);
            }
        }
    }

    public void Ban(int cell, int tile)
    {
        Model.Check(tile);
        _possible[cell * Model.TileCount + tile] = false;
    }

    internal bool[] CopyDomains() => (bool[])_possible.Clone();
}
