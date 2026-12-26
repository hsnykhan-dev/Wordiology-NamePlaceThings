using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

internal sealed class AnswerIndex
{
    internal const int ListedName = 0;
    internal const int SourcedAlias = 1;
    internal const int SourcedName = 2;
    internal const int ReviewedAlias = 3;
    internal const int ReviewedName = 4;

    internal readonly struct Entry
    {
        internal readonly string Id;
        internal readonly string Spelling;
        internal readonly int Priority;

        internal Entry(string id, string spelling, int priority)
        {
            Id = id;
            Spelling = spelling;
            Priority = priority;
        }
    }

    private readonly Dictionary<string, Entry> exact = new Dictionary<string, Entry>(StringComparer.Ordinal);
    private readonly Dictionary<string, string> folded = new Dictionary<string, string>(StringComparer.Ordinal);
    private readonly Dictionary<char, Entry[]> byLetter = new Dictionary<char, Entry[]>();

    internal IEnumerable<Entry> Entries => exact.Values.Where(entry => entry.Id != null);

    internal void Add(string spelling, string id, int priority)
    {
        string key = Normalize(spelling);
        if (key.Length == 0) return;
        Add(key, new Entry(id, spelling.Trim(), priority));
    }

    internal void Merge(AnswerIndex other)
    {
        foreach (var item in other.exact)
            Add(item.Key, item.Value, mergingCategories: true);
    }

    private void Add(string key, Entry entry, bool mergingCategories = false)
    {
        if (!exact.TryGetValue(key, out var existing) || entry.Priority > existing.Priority)
            exact[key] = entry;
        else if (entry.Priority == existing.Priority && entry.Id != existing.Id)
        {
            // A shared name such as Singapore is still valid when City and Country are combined.
            bool sharedName = mergingCategories && entry.Priority != SourcedAlias && entry.Priority != ReviewedAlias &&
                entry.Id != null && existing.Id != null;
            exact[key] = new Entry(sharedName ? "shared-name:" + key : null, existing.Spelling, entry.Priority);
        }
    }

    internal void BuildLookups()
    {
        foreach (var item in exact)
        {
            string key = FoldAccents(item.Key);
            if (key.Length == 0) continue;
            if (!folded.TryGetValue(key, out string existing))
                folded[key] = item.Value.Id;
            else if (existing != item.Value.Id)
                folded[key] = null;
        }

        foreach (var letter in exact.Where(item => item.Value.Id != null).GroupBy(item => StartingLetter(item.Key)))
        {
            if (letter.Key < 'A' || letter.Key > 'Z') continue;
            byLetter[letter.Key] = letter.GroupBy(item => item.Value.Id, StringComparer.Ordinal)
                .Select(answers => answers.OrderByDescending(item => item.Value.Priority)
                    .ThenBy(item => item.Key, StringComparer.Ordinal).First().Value)
                .ToArray();
        }
    }

    internal IReadOnlyList<Entry> ForLetter(char letter) =>
        byLetter.TryGetValue(char.ToUpperInvariant(letter), out var entries) ? entries : Array.Empty<Entry>();

    internal bool TryResolve(string answer, out string id)
    {
        string key = Normalize(answer);
        id = null;
        if (key.Length == 0) return false;
        if (exact.TryGetValue(key, out var match))
        {
            id = match.Id;
            return id != null;
        }
        return folded.TryGetValue(FoldAccents(key), out id) && id != null;
    }

    internal static bool StartsWith(string answer, char letter) =>
        StartingLetter(Normalize(answer)) == char.ToUpperInvariant(letter);

    internal static string Normalize(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;

        string normalized;
        try
        {
            normalized = value.Normalize(NormalizationForm.FormC).ToLowerInvariant();
        }
        catch (ArgumentException)
        {
            return string.Empty;
        }

        var result = new StringBuilder(normalized.Length);
        bool pendingSpace = false;
        foreach (char character in normalized)
        {
            if (char.IsWhiteSpace(character))
            {
                pendingSpace = result.Length > 0;
                continue;
            }
            if (pendingSpace) result.Append(' ');
            pendingSpace = false;
            result.Append(character switch
            {
                '\u2018' or '\u2019' or '\u02bc' => '\'',
                '\u201c' or '\u201d' => '"',
                '\u2010' or '\u2011' or '\u2012' or '\u2013' or '\u2014' or '\u2212' => '-',
                _ => character
            });
        }
        return result.ToString().Trim(' ', '\'', '"');
    }

    private static char StartingLetter(string key)
    {
        if (key.Length == 0) return '\0';
        char first = key[0];
        if (first < 128) return char.ToUpperInvariant(first);
        string foldedKey = FoldAccents(key);
        return foldedKey.Length == 0 ? '\0' : char.ToUpperInvariant(foldedKey[0]);
    }

    private static string FoldAccents(string key)
    {
        if (key.All(character => character < 128)) return key;
        string decomposed = key.Normalize(NormalizationForm.FormD);
        var foldedKey = new StringBuilder(decomposed.Length);
        foreach (char character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
                foldedKey.Append(character);
        }
        return foldedKey.ToString().Normalize(NormalizationForm.FormC);
    }
}
