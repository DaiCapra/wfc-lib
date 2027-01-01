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

    [Test]
    public void A_Cell_With_Only_Limited_Tiles_Left_Counts_Before_It_Is_Down_To_One()
    {
        var model = new WfcModel();
        for (var tile = 0; tile < 4; tile++)
        {
            model.AddTile();
        }

        model.Limit(2, 1, 2, 3);
        var problem = new WfcProblem(model, new Grid2D(22, 1));
        for (var cell = 0; cell < 22; cell++)
        {
            foreach (var tile in cell < 2 ? new[] { 0 } : new[] { 2, 3 })
            {
                problem.Ban(cell, tile);
            }
        }

        for (ulong seed = 0; seed < 50; seed++)
        {
            Assert.That(WfcSolver.TrySolve(problem, seed, out var tiles), Is.True, $"seed {seed}");
            Assert.That(tiles.Count(t => t != 0), Is.EqualTo(2));
        }
    }

    [Test]
    public void Many_Limits_That_Fill_One_After_Another_Do_Not_Overflow_The_Stack()
    {
        // Each cell holds its own tile or the next cell's, so reaching one limit forces the next.
        const int Count = 4000;
        var model = new WfcModel();
        for (var tile = 0; tile <= Count; tile++)
        {
            model.AddTile();
        }

        for (var tile = 1; tile < Count; tile++)
        {
            model.Limit(1, tile);
        }

        var problem = new WfcProblem(model, new Grid2D(1, Count));
        for (var cell = 0; cell < Count; cell++)
        {
            for (var tile = 0; tile <= Count; tile++)
            {
                if (tile != cell && tile != cell + 1)
                {
                    problem.Ban(cell, tile);
                }
            }
        }

        problem.Fix(0, 1);

        Assert.That(WfcSolver.TrySolve(problem, 1, out var tiles), Is.True);
        Assert.That(tiles, Is.EqualTo(Enumerable.Range(1, Count)));
    }

    [Test]
    public void Weights_That_Would_Overflow_Are_Refused()
    {
        var model = new WfcModel();
        model.AddTile(int.MaxValue - 1);
        model.AddTile(1);

        Assert.That(() => model.AddTile(1), Throws.InstanceOf<ArgumentOutOfRangeException>());
        Assert.That(model.TileCount, Is.EqualTo(2));
    }

    [Test]
    public void Wrong_Numbers_Are_Refused()
    {
        var model = Three();
        var grid = new Grid2D(2, 2);
        var problem = new WfcProblem(model, grid);

        Assert.That(() => model.Only(0, Grid2D.East, 99), Throws.InstanceOf<ArgumentOutOfRangeException>());
        Assert.That(() => problem.Fix(4, 0), Throws.InstanceOf<ArgumentOutOfRangeException>());
        Assert.That(() => problem.Ban(-1, 0), Throws.InstanceOf<ArgumentOutOfRangeException>());
        Assert.That(() => problem.Ban(0, 3), Throws.InstanceOf<ArgumentOutOfRangeException>());
        Assert.That(() => grid.Cell(2, 0), Throws.InstanceOf<ArgumentOutOfRangeException>());
        Assert.That(() => new Grid2D(65536, 65536), Throws.InstanceOf<OverflowException>());
    }

    [Test]
    public void A_Rule_For_A_Direction_The_Topology_Lacks_Is_Refused()
    {
        var model = Three();
        model.Forbid(0, 4, 1);

        Assert.That(() => WfcSolver.TrySolve(new WfcProblem(model, new Grid2D(2, 2)), 1, out _),
            Throws.InvalidOperationException);
    }

    [Test]
    public void A_Tile_Added_After_A_Problem_Is_Refused()
    {
        var model = Three();
        var problem = new WfcProblem(model, new Grid2D(2, 2));
        model.AddTile();

        Assert.That(() => WfcSolver.TrySolve(problem, 1, out _), Throws.InvalidOperationException);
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
