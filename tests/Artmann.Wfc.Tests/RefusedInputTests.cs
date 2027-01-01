namespace Artmann.Wfc.Tests;

public class RefusedInputTests
{
    [Test]
    public void Weights_That_Would_Overflow_Are_Refused()
    {
        var model = new Model();
        model.AddTile(int.MaxValue - 1);
        model.AddTile(1);

        Assert.That(() => model.AddTile(1), Throws.InstanceOf<ArgumentOutOfRangeException>());
        Assert.That(model.TileCount, Is.EqualTo(2));
    }

    [Test]
    public void Wrong_Numbers_Are_Refused()
    {
        var model = TestModels.Three();
        var grid = new Grid2D(2, 2);
        var problem = new Problem(model, grid);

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
        var model = TestModels.Three();
        model.Forbid(0, 4, 1);

        Assert.That(() => Solver.TrySolve(new Problem(model, new Grid2D(2, 2)), 1, out _),
            Throws.InvalidOperationException);
    }

    [Test]
    public void A_Tile_Added_After_A_Problem_Is_Refused()
    {
        var model = TestModels.Three();
        var problem = new Problem(model, new Grid2D(2, 2));
        model.AddTile();

        Assert.That(() => Solver.TrySolve(problem, 1, out _), Throws.InvalidOperationException);
    }
}
