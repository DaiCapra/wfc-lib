namespace Artmann.Wfc.Tests;

public class WfcSolverTests
{
    [Test]
    public void Neighbours_Keep_The_Rules()
    {
        var model = new WfcModel();
        var black = model.AddTile();
        var white = model.AddTile();
        model.Only(black, Grid2D.East, white);
        model.Only(white, Grid2D.East, black);
        model.Only(black, Grid2D.North, white);
        model.Only(white, Grid2D.North, black);
        var grid = new Grid2D(6, 5);

        Assert.That(WfcSolver.TrySolve(new WfcProblem(model, grid), 1, out var tiles), Is.True);

        for (var cell = 0; cell < grid.CellCount; cell++)
        {
            var (x, y) = grid.Position(cell);
            Assert.That(tiles[cell], Is.EqualTo((tiles[0] + x + y) % 2));
        }
    }

    [Test]
    public void The_Same_Seed_Gives_The_Same_Filling()
    {
        var problem = new WfcProblem(Three(), new Grid2D(8, 8));

        WfcSolver.TrySolve(problem, 7, out var first);
        WfcSolver.TrySolve(problem, 7, out var second);
        WfcSolver.TrySolve(problem, 8, out var other);

        Assert.That(second, Is.EqualTo(first));
        Assert.That(other, Is.Not.EqualTo(first));
    }

    [Test]
    public void A_Fixed_Cell_Keeps_Its_Tile_And_A_Banned_One_Never_Gets_It()
    {
        var problem = new WfcProblem(Three(), new Grid2D(4, 4));
        problem.Fix(5, 2);
        problem.Ban(0, 0);

        Assert.That(WfcSolver.TrySolve(problem, 1, out var tiles), Is.True);

        Assert.That(tiles[5], Is.EqualTo(2));
        Assert.That(tiles[0], Is.Not.EqualTo(0));
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(3)]
    public void A_Limit_Counts_Its_Tiles_Together(int max)
    {
        var model = Three();
        model.Limit(max, 1, 2);

        for (ulong seed = 0; seed < 20; seed++)
        {
            Assert.That(WfcSolver.TrySolve(new WfcProblem(model, new Grid2D(5, 5)), seed, out var tiles), Is.True);
            Assert.That(tiles.Count(t => t != 0), Is.LessThanOrEqualTo(max));
        }
    }

    [Test]
    public void More_Fixed_Than_A_Limit_Allows_Fails()
    {
        var model = Three();
        model.Limit(1, 2);
        var problem = new WfcProblem(model, new Grid2D(3, 3));
        problem.Fix(0, 2);
        problem.Fix(8, 2);

        Assert.That(WfcSolver.TrySolve(problem, 1, out var tiles), Is.False);
        Assert.That(tiles, Is.Empty);
    }

    [Test]
    public void Rules_That_Cannot_Be_Kept_Fail()
    {
        var model = new WfcModel();
        var tile = model.AddTile();
        model.Forbid(tile, Grid2D.East, tile);

        Assert.That(WfcSolver.TrySolve(new WfcProblem(model, new Grid2D(2, 1)), 1, out _), Is.False);
    }

    [Test]
    public void A_Weightless_Tile_Stands_Only_Where_Nothing_Else_Fits()
    {
        var model = new WfcModel();
        model.AddTile();
        var rare = model.AddTile(0);
        var problem = new WfcProblem(model, new Grid2D(6, 6));
        problem.Fix(3, rare);

        WfcSolver.TrySolve(problem, 1, out var tiles);

        Assert.That(tiles.Count(t => t == rare), Is.EqualTo(1));
    }

    [Test]
    public void A_Turned_Down_Filling_Is_Tried_Again()
    {
        var problem = new WfcProblem(Three(), new Grid2D(2, 2));
        var seen = 0;
        problem.Accept = _ => ++seen == 3;

        Assert.That(WfcSolver.TrySolve(problem, 1, out _), Is.True);
        Assert.That(seen, Is.EqualTo(3));
    }

    private static WfcModel Three()
    {
        var model = new WfcModel();
        model.AddTile(5);
        model.AddTile();
        model.AddTile();
        return model;
    }
}
