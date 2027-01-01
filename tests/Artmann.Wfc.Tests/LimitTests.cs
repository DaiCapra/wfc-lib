namespace Artmann.Wfc.Tests;

public class LimitTests
{
    [TestCase(0)]
    [TestCase(1)]
    [TestCase(3)]
    public void A_Limit_Counts_Its_Tiles_Together(int max)
    {
        var model = TestModels.Three();
        model.Limit(max, 1, 2);

        for (ulong seed = 0; seed < 20; seed++)
        {
            Assert.That(Solver.TrySolve(new Problem(model, new Grid2D(5, 5)), seed, out var tiles), Is.True);
            Assert.That(tiles.Count(t => t != 0), Is.LessThanOrEqualTo(max));
        }
    }

    [Test]
    public void More_Fixed_Than_A_Limit_Allows_Fails()
    {
        var model = TestModels.Three();
        model.Limit(1, 2);
        var problem = new Problem(model, new Grid2D(3, 3));
        problem.Fix(0, 2);
        problem.Fix(8, 2);

        Assert.That(Solver.TrySolve(problem, 1, out var tiles), Is.False);
        Assert.That(tiles, Is.Empty);
    }

    [Test]
    public void A_Cell_With_Only_Limited_Tiles_Left_Counts_Before_It_Is_Down_To_One()
    {
        var model = new Model();
        for (var tile = 0; tile < 4; tile++)
        {
            model.AddTile();
        }

        model.Limit(2, 1, 2, 3);
        var problem = new Problem(model, new Grid2D(22, 1));
        for (var cell = 0; cell < 22; cell++)
        {
            foreach (var tile in cell < 2 ? new[] { 0 } : new[] { 2, 3 })
            {
                problem.Ban(cell, tile);
            }
        }

        for (ulong seed = 0; seed < 50; seed++)
        {
            Assert.That(Solver.TrySolve(problem, seed, out var tiles), Is.True, $"seed {seed}");
            Assert.That(tiles.Count(t => t != 0), Is.EqualTo(2));
        }
    }

    [Test]
    public void Many_Limits_That_Fill_One_After_Another_Do_Not_Overflow_The_Stack()
    {
        // Each cell holds its own tile or the next cell's, so reaching one limit forces the next.
        const int Count = 4000;
        var model = new Model();
        for (var tile = 0; tile <= Count; tile++)
        {
            model.AddTile();
        }

        for (var tile = 1; tile < Count; tile++)
        {
            model.Limit(1, tile);
        }

        var problem = new Problem(model, new Grid2D(1, Count));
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

        Assert.That(Solver.TrySolve(problem, 1, out var tiles), Is.True);
        Assert.That(tiles, Is.EqualTo(Enumerable.Range(1, Count)));
    }
}
