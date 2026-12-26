using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class WordiologyResults
{
    private readonly RectTransform page;
    private readonly TMP_Text state;
    private readonly TMP_Text primaryLabel;
    private readonly Button primary;
    private Action primaryAction;

    private WordiologyResults(Transform owner, string heading, string letter, string[] names, int[] totals,
        IReadOnlyList<(string Name, string[] Answers)> rows, Action home, bool portraits, string layoutId = "Results")
    {
        page = WordiologyCanvas.Create(owner, "Results", 399, layoutId).Page;
        WordiologyCanvas.Label(page, heading, 44, 16, 316, 38, 28, WordiologyCanvas.Cream, heading: true, key: "Results title");
        if (home != null)
        {
            WordiologyCanvas.Label(page, "‹", 11, 17, 37, 36, 34, WordiologyCanvas.Cream);
            WordiologyCanvas.Hit(page, "Return Home", 9, 12, 43, 46, home);
        }
        var letterTile = WordiologyCanvas.Place(page, "Round letter", 166, 64, 70, 65);
        WordiologyCanvas.Surface(letterTile, WordiologyCanvas.Amber);
        WordiologyCanvas.Label(letterTile, letter, 0, 0, 70, 62, 44, WordiologyCanvas.Ink, heading: true, key: "Letter");

        for (int i = 0; i < names.Length; i++)
        {
            float width = 350f / names.Length;
            float x = portraits ? (i == 0 ? 87 : 304) : 24 + i * width;
            float labelWidth = portraits ? 81 : width;
            WordiologyCanvas.Label(page, names[i], x, 143, labelWidth, 35, 23, WordiologyCanvas.Cream, heading: true, key: $"Player {i + 1}");
            if (portraits)
            {
                var scoreRim = WordiologyCanvas.Place(page, $"Player {i + 1} score border", x, 181, labelWidth, 56);
                WordiologyCanvas.Surface(scoreRim, WordiologyCanvas.Rim);
                var scoreFace = WordiologyCanvas.Place(scoreRim, "Score background", 2, 2, labelWidth - 4, 52);
                WordiologyCanvas.Surface(scoreFace, WordiologyCanvas.Ink);
            }
            WordiologyCanvas.Label(page, totals[i].ToString(), x, 181, labelWidth, 56, 44, WordiologyCanvas.Cream,
                heading: true, key: $"Player {i + 1} score");
        }
        if (!portraits)
        {
            var backdrop = WordiologyCanvas.Place(page, "Player scores", 12, 143, 375, 99);
            WordiologyCanvas.Surface(backdrop, WordiologyCanvas.Panel);
            backdrop.SetSiblingIndex(3);
            // The names and scores sit above the backdrop in the same panel.
        }

        BuildRows(names, rows, layoutId == "Series Results" ? 3 : 6);
        var badge = WordiologyCanvas.Place(page, "Result summary", 101, 564, 198, 49);
        WordiologyCanvas.Surface(badge, WordiologyCanvas.Panel);
        state = WordiologyCanvas.Label(badge, "", 4, 0, 190, 48, 25, WordiologyCanvas.Cream, heading: true, key: "Match summary");
        primary = WordiologyCanvas.ActionButton(page, "Next Round", 22, 643, 355, 62,
            () => primaryAction?.Invoke(), out primaryLabel);
        primary.interactable = false;
    }

    internal static WordiologyResults Show(Transform owner, RoundData round, List<Category> categories,
        string player, string opponent, Action home)
    {
        var rows = new List<(string, string[])>();
        int[] totals = new int[2];
        foreach (Category category in categories)
        {
            round.allAnswers.TryGetValue(category, out var answers);
            PlayerAnswer local = answers?.Find(answer => answer.playerName == (round.localPlayerName ?? player));
            PlayerAnswer other = answers?.Find(answer => answer != local);
            totals[0] += Points(round, local);
            totals[1] += Points(round, other);
            rows.Add((DifficultySettings.GetCategoryDisplayName(category),
                new[] { Format(local?.answer, Points(round, local)), Format(other?.answer, Points(round, other)) }));
        }

        return new WordiologyResults(owner, $"Round {round.roundNumber} Results",
            AlphabetManager.GetSelectedLetter().ToString(), new[] { player, opponent }, totals, rows, home, true);
    }

    internal static WordiologyResults ShowFour(Transform owner, FourPlayerMatchResult result, Action home)
    {
        var players = result.playerScores;
        var rows = DifficultySettings.GetCurrentCategories().Select(category =>
        {
            string key = category.ToString();
            return (DifficultySettings.GetCategoryDisplayName(category), players.Select(player =>
                Format(player.categoryAnswers.TryGetValue(key, out string value) ? value : null,
                    player.categoryScores.TryGetValue(key, out int score) ? score : 0)).ToArray());
        }).ToList();
        return new WordiologyResults(owner, "Round Results", AlphabetManager.GetSelectedLetter().ToString(),
            players.Select(player => player.username).ToArray(), players.Select(player => player.totalScore).ToArray(),
            rows, home, false, "Four Player Results");
    }

    internal void ShowFinal(Transform owner, OnlineMatchSeries.Standings standings, string letters, bool localFirst,
        string player, string opponent, Action home)
    {
        int localWins = localFirst ? standings.FirstWins : standings.SecondWins;
        int otherWins = localFirst ? standings.SecondWins : standings.FirstWins;
        var rows = Enumerable.Range(0, standings.CompletedRounds).Select(index =>
        {
            int localIndex = index * 2 + (localFirst ? 0 : 1);
            int otherIndex = index * 2 + (localFirst ? 1 : 0);
            return ($"Round {index + 1} · {letters[index]}", new[] {
                standings.Scores[localIndex].ToString(), standings.Scores[otherIndex].ToString()
            });
        }).ToList();
        page.root.gameObject.SetActive(false);
        WordiologyResults final = null;
        final = new WordiologyResults(owner, "Series Results", "", new[] { player, opponent },
            new[] { localWins, otherWins }, rows, () =>
            {
                final.page.root.gameObject.SetActive(false);
                page.root.gameObject.SetActive(true);
            }, true, "Series Results");
        final.SetAction(localWins == otherWins ? "Series draw" : localWins > otherWins ? "You win!" : "Series complete", "Home", home);
    }

    internal void SetAction(string summary, string caption, Action action)
    {
        state.text = summary;
        primaryLabel.text = caption;
        primary.interactable = true;
        primaryAction = action;
    }

    internal void WaitForOpponent()
    {
        primaryLabel.text = "Waiting for opponent";
        primary.interactable = false;
    }

    internal static int Points(RoundData round, PlayerAnswer answer) =>
        answer == null ? 0 : answer.score == 10 && round.DidPlayerUseDoubleScore(answer.playerName) ? 20 : answer.score;

    private static string Format(string answer, int score) => string.IsNullOrWhiteSpace(answer) ? "—" : $"{answer} ({score})";

    private void BuildRows(string[] names, IReadOnlyList<(string Name, string[] Answers)> rows, int capacity)
    {
        var frame = WordiologyCanvas.Place(page, "Score table", 10, 255, 379, 286);
        WordiologyCanvas.Surface(frame, WordiologyCanvas.Rim);
        var table = WordiologyCanvas.Place(frame, "Rows", 3, 3, 373, 280);
        WordiologyCanvas.Surface(table, new Color32(16, 52, 103, 255));
        const float nameWidth = 126;
        const float rowHeight = 39;
        float answerWidth = (373f - nameWidth) / names.Length;
        WordiologyCanvas.Label(table, "Category", 12, 0, nameWidth - 16, rowHeight, 19,
            WordiologyCanvas.Cream, TextAlignmentOptions.MidlineLeft);
        for (int n = 0; n < names.Length; n++)
            WordiologyCanvas.Label(table, names[n], nameWidth + n * answerWidth + 3, 0, answerWidth - 6,
                rowHeight, 21, WordiologyCanvas.Cream, key: $"Player {n + 1} column heading");

        for (int r = 0; r < capacity; r++)
        {
            float y = (r + 1) * rowHeight;
            var row = WordiologyCanvas.Place(table, $"Score row {r + 1}", 0, y, 373, rowHeight);
            var horizontal = WordiologyCanvas.Place(row, "Row rule", 0, 0, 373, 1);
            if (!horizontal.TryGetComponent(out Image rule)) rule = horizontal.gameObject.AddComponent<Image>();
            rule.color = WordiologyCanvas.Rim;
            var values = r < rows.Count ? rows[r] : default;
            WordiologyCanvas.Label(row, values.Name ?? "", 12, 0, nameWidth - 15, rowHeight, 17,
                WordiologyCanvas.Cream, TextAlignmentOptions.MidlineLeft, key: "Category or round");
            for (int n = 0; n < names.Length; n++)
            {
                var answer = WordiologyCanvas.Label(row, values.Answers?[n] ?? "", nameWidth + n * answerWidth + 5, 0,
                    answerWidth - 10, rowHeight, names.Length > 2 ? 15 : 17, WordiologyCanvas.Cream, key: $"Player {n + 1} answer");
                answer.enableAutoSizing = true;
                answer.fontSizeMin = 12;
                answer.fontSizeMax = names.Length > 2 ? 15 : 17;
            }
            row.gameObject.SetActive(r < rows.Count);
        }

        for (int n = 0; n < names.Length; n++)
        {
            var vertical = WordiologyCanvas.Place(table, $"Column rule {n + 1}", nameWidth + n * answerWidth, 0, 1, 280);
            if (!vertical.TryGetComponent(out Image rule)) rule = vertical.gameObject.AddComponent<Image>();
            rule.color = WordiologyCanvas.Rim;
        }
    }
}
