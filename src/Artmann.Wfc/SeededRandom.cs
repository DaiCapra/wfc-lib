namespace Artmann.Wfc;

// SplitMix64: the same seed draws the same numbers on every runtime, which System.Random doesn't promise.
internal struct SeededRandom(ulong seed)
{
    private ulong _state = seed;

    // 0 up to, not including, limit.
    public int Next(int limit)
    {
        _state += 0x9E3779B97F4A7C15UL;
        var z = _state;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return (int)((z ^ (z >> 31)) % (ulong)limit);
    }
}
