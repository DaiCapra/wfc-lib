namespace Artmann.Wfc.Tests;

internal static class TestModels
{
    // Three tiles, the first picked five times as often as each other.
    public static Model Three()
    {
        var model = new Model();
        model.AddTile(5);
        model.AddTile();
        model.AddTile();
        return model;
    }
}
