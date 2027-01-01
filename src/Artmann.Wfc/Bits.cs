using System.Numerics;

namespace Artmann.Wfc;

// Sets of tiles or cells, a bit each, 64 to a word.
internal static class Bits
{
    public static int WordsFor(int count) => (count + 63) / 64;

    public static bool Has(ReadOnlySpan<ulong> set, int item) => (set[item / 64] & (1UL << item)) != 0;

    public static void Add(Span<ulong> set, int item) => set[item / 64] |= 1UL << item;

    public static void Remove(Span<ulong> set, int item) => set[item / 64] &= ~(1UL << item);

    public static int Count(ReadOnlySpan<ulong> set)
    {
        var count = 0;
        foreach (var word in set)
        {
            count += BitOperations.PopCount(word);
        }

        return count;
    }

    public static int First(ReadOnlySpan<ulong> set)
    {
        var word = 0;
        while (set[word] == 0)
        {
            word++;
        }

        return word * 64 + BitOperations.TrailingZeroCount(set[word]);
    }

    // The item with this many before it in the set.
    public static int At(ReadOnlySpan<ulong> set, int rank)
    {
        var word = 0;
        var bits = set[0];
        while (rank >= BitOperations.PopCount(bits))
        {
            rank -= BitOperations.PopCount(bits);
            bits = set[++word];
        }

        for (; rank > 0; rank--)
        {
            bits &= bits - 1;
        }

        return word * 64 + BitOperations.TrailingZeroCount(bits);
    }
}
