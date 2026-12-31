using System.Globalization;

namespace PokerPlanning.Shared;

public enum EstimationDeck
{
    Current,
    Fibonacci,
    TShirt,
    Custom
}

public sealed class CreateRoomRequest
{
    public string RoomName { get; set; } = string.Empty;
    public EstimationDeck Deck { get; set; } = EstimationDeck.Current;
    public string? CustomSizes { get; set; }
}

public static class EstimationDecks
{
    private const int MaximumCustomSizeCount = 20;
    private static readonly string[] SpecialOptions = { "?", "TBD" };
    private static readonly string[] CurrentSizes =
        Enumerable.Range(1, 11).Select(value => value.ToString(CultureInfo.InvariantCulture)).ToArray();
    private static readonly string[] FibonacciSizes = { "1", "2", "3", "5", "8", "13", "21", "34", "55", "89" };
    private static readonly string[] TShirtSizes = { "XS", "S", "M", "L", "XL", "XXL" };

    public static string[] GetDefaultVoteOptions() =>
        CurrentSizes.Concat(SpecialOptions).ToArray();

    public static bool IsTShirtDeck(IEnumerable<string> voteOptions) =>
        voteOptions.SequenceEqual(TShirtSizes.Concat(SpecialOptions), StringComparer.OrdinalIgnoreCase);

    public static string? GetTShirtAverage(IEnumerable<string?> votes)
    {
        var ranks = votes
            .Select(vote => Array.FindIndex(
                TShirtSizes,
                size => string.Equals(size, vote, StringComparison.OrdinalIgnoreCase)) + 1)
            .Where(rank => rank > 0)
            .ToArray();

        if (ranks.Length == 0)
        {
            return null;
        }

        var roundedRank = (int)Math.Round(ranks.Average(), MidpointRounding.AwayFromZero);
        return TShirtSizes[roundedRank - 1];
    }

    public static bool TryGetVoteOptions(
        EstimationDeck deck,
        string? customSizes,
        out string[] voteOptions)
    {
        string[] sizes;
        switch (deck)
        {
            case EstimationDeck.Current:
                sizes = CurrentSizes;
                break;
            case EstimationDeck.Fibonacci:
                sizes = FibonacciSizes;
                break;
            case EstimationDeck.TShirt:
                sizes = TShirtSizes;
                break;
            case EstimationDeck.Custom:
                if (!TryParseCustomSizes(customSizes, out sizes))
                {
                    voteOptions = Array.Empty<string>();
                    return false;
                }

                break;
            default:
                voteOptions = Array.Empty<string>();
                return false;
        }

        voteOptions = sizes.Concat(SpecialOptions).ToArray();
        return true;
    }

    private static bool TryParseCustomSizes(string? customSizes, out string[] sizes)
    {
        var entries = customSizes?.Split(',', StringSplitOptions.TrimEntries) ?? Array.Empty<string>();

        if (entries.Length is < 1 or > MaximumCustomSizeCount)
        {
            sizes = Array.Empty<string>();
            return false;
        }

        var values = new List<string>(entries.Length);
        var uniqueValues = new HashSet<decimal>();
        foreach (var entry in entries)
        {
            if (!decimal.TryParse(entry, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value) ||
                value <= 0 ||
                !uniqueValues.Add(value))
            {
                sizes = Array.Empty<string>();
                return false;
            }

            values.Add(value.ToString(CultureInfo.InvariantCulture));
        }

        sizes = values.ToArray();
        return true;
    }
}
