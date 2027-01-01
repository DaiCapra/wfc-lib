namespace Artmann.Wfc.Tests;

public class SolverTests
{
    [Test]
    public void Neighbours_Keep_The_Rules()
    {
        var model = new Model();
        var black = model.AddTile();
        var white = model.AddTile();
        model.Only(black, Grid2D.East, white);
        model.Only(white, Grid2D.East, black);
        model.Only(black, Grid2D.North, white);
        model.Only(white, Grid2D.North, black);
        var grid = new Grid2D(6, 5);

        Assert.That(Solver.TrySolve(new Problem(model, grid), 1, out var tiles), Is.True);

        for (var cell = 0; cell < grid.CellCount; cell++)
        {
            var (x, y) = grid.Position(cell);
            Assert.That(tiles[cell], Is.EqualTo((tiles[0] + x + y) % 2));
        }
    }

    [Test]
    public void The_Same_Seed_Gives_The_Same_Filling()
    {
        var problem = new Problem(TestModels.Three(), new Grid2D(8, 8));

        Solver.TrySolve(problem, 7, out var first);
        Solver.TrySolve(problem, 7, out var second);
        Solver.TrySolve(problem, 8, out var other);

        Assert.That(second, Is.EqualTo(first));
        Assert.That(other, Is.Not.EqualTo(first));
    }

    [Test]
    public void A_Fixed_Cell_Keeps_Its_Tile_And_A_Banned_One_Never_Gets_It()
    {
        var problem = new Problem(TestModels.Three(), new Grid2D(4, 4));
        problem.Fix(5, 2);
        problem.Ban(0, 0);

        Assert.That(Solver.TrySolve(problem, 1, out var tiles), Is.True);

        Assert.That(tiles[5], Is.EqualTo(2));
        Assert.That(tiles[0], Is.Not.EqualTo(0));
    }

    [Test]
    public void Rules_That_Cannot_Be_Kept_Fail()
    {
        var model = new Model();
        var tile = model.AddTile();
        model.Forbid(tile, Grid2D.East, tile);

        Assert.That(Solver.TrySolve(new Problem(model, new Grid2D(2, 1)), 1, out _), Is.False);
    }

    [Test]
    public void A_Weightless_Tile_Stands_Only_Where_Nothing_Else_Fits()
    {
        var model = new Model();
        model.AddTile();
        var rare = model.AddTile(0);
        var problem = new Problem(model, new Grid2D(6, 6));
        problem.Fix(3, rare);

        Solver.TrySolve(problem, 1, out var tiles);

        Assert.That(tiles.Count(t => t == rare), Is.EqualTo(1));
    }

    [Test]
    public void A_Turned_Down_Filling_Is_Tried_Again()
    {
        var problem = new Problem(TestModels.Three(), new Grid2D(2, 2));
        var seen = 0;
        problem.Accept = _ => ++seen == 3;

        Assert.That(Solver.TrySolve(problem, 1, out _), Is.True);
        Assert.That(seen, Is.EqualTo(3));
    }
}
