using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal static class SeriesScoreboardUI
{
    public static void ShowRoundActions(RectTransform parent, TMP_FontAsset font, int localWins, int opponentWins,
        bool final, Action continueAction, Action exitAction)
    {
        var bar = MatchFormatUI.CreateRect(parent, "Series Round Actions");
        bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 0);
        bar.sizeDelta = new Vector2(840, 158);
        bar.anchoredPosition = new Vector2(0, 92);
        bar.gameObject.AddComponent<Image>().color = new Color32(246, 241, 223, 255);

        var status = MatchFormatUI.CreateLabel(bar, $"Round wins   {localWins}  –  {opponentWins}", font, 34);
        MatchFormatUI.Place(status.rectTransform, new Vector2(780, 55), new Vector2(0, 44));
        AddButton(bar, font, "Main Menu", -190, -28, exitAction).image.color = MatchFormatUI.InactiveColor;
        Button next = AddButton(bar, font, final ? "Final Scoreboard" : "Next Round", 190, -28, null);
        next.onClick.AddListener(() =>
        {
            if (!final)
            {
                next.interactable = false;
                next.GetComponentInChildren<TMP_Text>().text = "Waiting for opponent";
            }
            continueAction();
        });
    }

    public static void ShowFinal(RectTransform parent, TMP_FontAsset font, string player, string opponent,
        OnlineMatchSeries.Standings standings, string letters, bool localFirst, Action exitAction)
    {
        var overlay = MatchFormatUI.CreateRect(parent, "Final Scoreboard");
        overlay.anchorMin = Vector2.zero;
        overlay.anchorMax = Vector2.one;
        overlay.offsetMin = overlay.offsetMax = Vector2.zero;
        overlay.gameObject.AddComponent<Image>().color = new Color32(27, 35, 23, 204);

        var card = MatchFormatUI.CreateRect(overlay, "Series Card");
        MatchFormatUI.Place(card, new Vector2(850, 760), Vector2.zero);
        card.gameObject.AddComponent<Image>().color = new Color32(246, 241, 223, 255);

        int localSlot = localFirst ? 0 : 1;
        int remoteSlot = 1 - localSlot;
        int localWins = localFirst ? standings.FirstWins : standings.SecondWins;
        int opponentWins = localFirst ? standings.SecondWins : standings.FirstWins;
        AddText(card, font, "Final Scoreboard", 54, 0, 295, 780);
        string outcome = localWins == opponentWins ? "Series draw" : localWins > opponentWins ? "You win the series!" : "Opponent wins the series";
        AddText(card, font, outcome, 36, 0, 230, 780);
        AddRow(card, font, "Best of 3", player, opponent, 146);

        int localPoints = 0;
        int opponentPoints = 0;
        for (int i = 0; i < standings.CompletedRounds; i++)
        {
            int ours = standings.Scores[i * 2 + localSlot];
            int theirs = standings.Scores[i * 2 + remoteSlot];
            localPoints += ours;
            opponentPoints += theirs;
            AddRow(card, font, $"Round {i + 1}  ·  {letters[i]}", ours.ToString(), theirs.ToString(), 76 - i * 58);
        }
        AddRow(card, font, "Total points", localPoints.ToString(), opponentPoints.ToString(), -112);
        AddRow(card, font, "Round wins", localWins.ToString(), opponentWins.ToString(), -180);

        AddButton(card, font, "Round Details", -190, -295, () => UnityEngine.Object.Destroy(overlay.gameObject))
            .image.color = MatchFormatUI.InactiveColor;
        AddButton(card, font, "Main Menu", 190, -295, exitAction);
    }

    private static void AddRow(RectTransform parent, TMP_FontAsset font, string label, string local, string opponent, float y)
    {
        AddText(parent, font, label, 32, -255, y, 270);
        AddText(parent, font, local, 35, 0, y, 244);
        AddText(parent, font, opponent, 35, 255, y, 244);
    }

    private static void AddText(RectTransform parent, TMP_FontAsset font, string value, float size, float x, float y, float width)
    {
        var label = MatchFormatUI.CreateLabel(parent, value, font, size);
        label.enableAutoSizing = true;
        label.fontSizeMin = 22;
        label.fontSizeMax = size;
        label.overflowMode = TextOverflowModes.Ellipsis;
        MatchFormatUI.Place(label.rectTransform, new Vector2(width, 58), new Vector2(x, y));
    }

    private static Button AddButton(RectTransform parent, TMP_FontAsset font, string label, float x, float y, Action action)
    {
        var button = MatchFormatUI.CreateButton(parent, label, font, 31);
        MatchFormatUI.Place((RectTransform)button.transform, new Vector2(354, 68), new Vector2(x, y));
        if (action != null) button.onClick.AddListener(() => action());
        return button;
    }
}
