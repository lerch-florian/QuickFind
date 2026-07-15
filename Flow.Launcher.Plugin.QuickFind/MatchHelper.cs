using System.Collections.Generic;

namespace Flow.Launcher.Plugin.WindowsSearch;

internal static class MatchHelper
{
    public static List<int> GetMatchingChars(IEnumerable<string> queryParts, string filename)
    {
        var matchingChars = new List<int>();
        foreach (var queryPart in queryParts)
        {
            matchingChars.AddRange(FindAll(filename, queryPart));
        }

        return matchingChars;
    }

    private static IEnumerable<int> FindAll(string haystack, string needle)
    {
        if (string.IsNullOrEmpty(needle))
            yield break;

        var start = 0;
        var lowerHaystack = haystack.ToLowerInvariant();
        var lowerNeedle = needle.ToLowerInvariant();

        while (true)
        {
            var index = lowerHaystack.IndexOf(lowerNeedle, start, System.StringComparison.Ordinal);
            if (index == -1)
                yield break;

            for (var c = index; c < index + needle.Length; c++)
                yield return c;

            start = index + 1;
        }
    }
}
