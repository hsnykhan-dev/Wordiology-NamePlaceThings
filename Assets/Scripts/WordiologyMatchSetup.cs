using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class WordiologyMatchSetup
{
    private readonly WordiologyCanvas canvas;
    private readonly Image[] modes = new Image[3];
    private readonly Image[] modeOutlines = new Image[3];
    private readonly Image[] difficulties = new Image[3];
    private readonly Image[] players = new Image[2];
    private readonly Image[] formats = new Image[2];
    private readonly TMP_Text difficultyDetail;
    private readonly TMP_Text startLabel;
    private readonly Button bestOfThreeButton;

    internal static void ShowHome(Transform owner, Action profile, Action play, Action leaderboard, Action social)
    {
        var page = WordiologyCanvas.Create(owner, "Home", 392).Page;
        WordiologyCanvas.Hit(page, "Profile", 318, 11, 62, 59, profile);
        WordiologyCanvas.Hit(page, "Play", 20, 440, 355, 73, play);
        WordiologyCanvas.Hit(page, "Leaderboard", 20, 531, 355, 59, leaderboard);
        WordiologyCanvas.Hit(page, "Social Circle", 20, 608, 355, 57, social);
        WordiologyCanvas.Hit(page, "How to play", 135, 674, 128, 39, () =>
        {
            var modal = WordiologyCanvas.Place(page, "How to play dialog", 23, 220, 346, 292);
            WordiologyCanvas.Surface(modal, WordiologyCanvas.Ink);
            WordiologyCanvas.Label(modal, "How to play", 10, 21, 326, 44, 25, WordiologyCanvas.Cream, heading: true);
            WordiologyCanvas.Label(modal, "Use the round’s letter.\nFill the six categories.\nTap STOP when your answers are ready.\nUnique valid answers earn more points.",
                12, 68, 322, 116, 16, WordiologyCanvas.Cream);
            WordiologyCanvas.ActionButton(modal, "Done", 40, 209, 266, 54, () => UnityEngine.Object.Destroy(modal.gameObject), out _);
            WordiologyCanvas.Lift(modal.gameObject);
        });
    }

    internal WordiologyMatchSetup(Transform owner, Action back, Action<OpponentType> mode,
        Action<GameDifficulty> difficulty, Action<int> playerCount, Action<bool> format, Action start)
    {
        canvas = WordiologyCanvas.Create(owner, "Setup", 385);
        var page = canvas.Page;
        WordiologyCanvas.Hit(page, "Back", 15, 12, 62, 55, back);

        var opponents = new[] { OpponentType.AI, OpponentType.Friend, OpponentType.World };
        var modeNames = new[] { "Practice", "Friend", "World" };
        var modeArt = new[] { "AI", "Friends", "World" };
        for (int index = 0; index < modes.Length; index++)
        {
            int i = index;
            var tile = WordiologyCanvas.Place(page, modeNames[i], 23 + i * 116, 130, 111, 97);
            modeOutlines[i] = WordiologyCanvas.Surface(tile, WordiologyCanvas.Panel);
            var face = WordiologyCanvas.Place(tile, "Mode face", 3, 3, 105, 91);
            modes[i] = WordiologyCanvas.Surface(face, WordiologyCanvas.Panel);
            var iconRect = WordiologyCanvas.Place(face, "Mode icon", 25, 5, 55, 54);
            if (!iconRect.TryGetComponent(out RawImage icon)) icon = iconRect.gameObject.AddComponent<RawImage>();
            icon.texture = Resources.Load<Texture2D>("Icons/New/UI/" + modeArt[i]);
            icon.raycastTarget = false;
            WordiologyCanvas.Label(face, modeNames[i], 0, 58, 105, 30, 21, WordiologyCanvas.Cream);
            WordiologyCanvas.Hit(tile, modeNames[i], 0, 0, 111, 97, () => mode(opponents[i]));
        }

        for (int index = 0; index < difficulties.Length; index++)
        {
            var selection = (GameDifficulty)index;
            difficulties[index] = Segment(page, selection.ToString(), 26 + index * 112, 303, 111, 43,
                () => difficulty(selection), out _);
        }

        difficultyDetail = WordiologyCanvas.Label(page, "", 22, 350, 341, 31, 18, WordiologyCanvas.Cream);
        players[0] = Segment(page, "2 players", 26, 438, 168, 43, () => playerCount(2), out _);
        players[1] = Segment(page, "4 players", 195, 438, 168, 43, () => playerCount(4), out _);
        formats[0] = Segment(page, "Single Round", 26, 548, 169, 43, () => format(false), out _);
        formats[1] = Segment(page, "Best of 3", 196, 548, 168, 43, () => format(true), out bestOfThreeButton);
        WordiologyCanvas.ActionButton(page, "Invite Friends", 22, 644, 341, 62, start, out startLabel);
    }

    private static Image Segment(RectTransform parent, string title, float x, float y, float width, float height,
        Action clicked, out Button button)
    {
        var rect = WordiologyCanvas.Place(parent, title + " Option", x, y, width, height);
        var image = WordiologyCanvas.Surface(rect, WordiologyCanvas.Panel);
        WordiologyCanvas.Label(rect, title, 2, 0, width - 4, height, 20, WordiologyCanvas.Cream);
        button = WordiologyCanvas.Hit(rect, title, 0, 0, width, height, clicked);
        return image;
    }

    internal void SetSelections(OpponentType opponent, GameDifficulty difficulty, int count, bool series)
    {
        int modeIndex = opponent == OpponentType.AI ? 0 : opponent == OpponentType.Friend ? 1 : 2;
        for (int index = 0; index < modes.Length; index++)
        {
            bool selected = index == modeIndex;
            modeOutlines[index].color = selected ? WordiologyCanvas.Amber : WordiologyCanvas.Panel;
            modes[index].color = selected ? WordiologyCanvas.Blue : WordiologyCanvas.Panel;
        }
        ShowSelection(difficulties, (int)difficulty);
        ShowSelection(players, count == 2 ? 0 : 1);
        ShowSelection(formats, series ? 1 : 0);
        bestOfThreeButton.interactable = count == 2 && opponent != OpponentType.AI;
        difficultyDetail.text = difficulty == GameDifficulty.Easy ? "6 main categories" :
            difficulty == GameDifficulty.Medium ? "3 main categories · 3 subcategories" : "6 subcategories";
        startLabel.text = opponent == OpponentType.Friend ? "Invite Friends" :
            opponent == OpponentType.World ? "Find Match" : "Practice";
    }

    internal void ShowStatus(string status) => startLabel.text = status;

    private static void ShowSelection(Image[] options, int selected)
    {
        for (int index = 0; index < options.Length; index++)
        {
            bool isSelected = index == selected;
            options[index].color = isSelected ? WordiologyCanvas.Amber : WordiologyCanvas.Panel;
            options[index].GetComponentInChildren<TMP_Text>().color = isSelected ? WordiologyCanvas.Ink : WordiologyCanvas.Cream;
        }
    }
}
