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
        for (var i = 0; i < attempts; i++)
        {
            var attempt = new Attempt(problem, rules);
            if (attempt.TryFill(ref random, out tiles) && (problem.Accept?.Invoke(tiles) ?? true))
            {
                return true;
            }
        }

        tiles = [];
        return false;
    }
}
