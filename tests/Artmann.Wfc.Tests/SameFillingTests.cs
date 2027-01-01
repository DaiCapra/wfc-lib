namespace Artmann.Wfc.Tests;

// The fillings these seeds gave when first written: a change to the solver must not move them.
public class SameFillingTests
{
    [TestCase(4, 16, 1UL, 1144814126100899367UL)]
    [TestCase(4, 16, 99UL, 9378673672491588252UL)]
    [TestCase(9, 24, 5UL, 17304569616125369278UL)]
    [TestCase(70, 20, 3UL, 8404633986342118658UL)]
    [TestCase(130, 12, 11UL, 8647649631964637119UL)]
    public void A_Seed_Still_Gives_Its_Filling(int tiles, int size, ulong seed, ulong expected)
    {
        // Neighbouring tiles differ by two at most, and every tile has its own weight.
        var model = new WfcModel();
        for (var tile = 0; tile < tiles; tile++)
        {
            model.AddTile(1 + tile % 5);
        }

        for (var tile = 0; tile < tiles; tile++)
        {
            for (var direction = 0; direction < 4; direction += 2)
            {
                model.Only(tile, direction, Enumerable.Range(0, tiles).Where(o => Math.Abs(o - tile) <= 2).ToArray());
            }
        }

        var problem = new WfcProblem(model, new Grid2D(size, size));
        problem.Fix(0, 0);

        Assert.That(WfcSolver.TrySolve(problem, seed, out var filling), Is.True);

        var hash = filling.Aggregate(14695981039346656037UL, (h, t) => (h ^ (ulong)t) * 1099511628211UL);
        Assert.That(hash, Is.EqualTo(expected));
    }
}
