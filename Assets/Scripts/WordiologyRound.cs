using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class WordiologyRound : MonoBehaviour
{
    private readonly List<Card> cards = new List<Card>();
    private readonly List<(Button View, Button Game)> actions = new List<(Button, Button)>();
    private CategoryCardGrid grid;
    private RoundManager round;
    private Image timerBackground;
    private TMP_Text timer;
    private TMP_Text finish;
    private Button finishButton;
    private Button originalFinish;
    internal DynamicInputField Entry { get; private set; }

    private sealed class Card
    {
        public CategoryCard Game;
        public Image Border;
        public TMP_Text Answer;
        public TMP_Text Check;
        public Button Button;
    }

    internal static WordiologyRound Create(Transform owner, RoundManager round, CategoryCardGrid grid,
        Button finishButton, IReadOnlyList<Category> categories)
    {
        var layout = WordiologyCanvas.Create(owner, "Round", 382);
        if (!layout.TryGetComponent(out WordiologyRound view)) view = layout.gameObject.AddComponent<WordiologyRound>();
        view.round = round;
        view.grid = grid;
        view.originalFinish = finishButton;
        view.Build(layout.Page, categories);
        return view;
    }

    private void Build(RectTransform page, IReadOnlyList<Category> categories)
    {
        int roundNumber = OnlineMatchSeries.RoundNumber;
        string heading = !Application.isPlaying ? "Round 2 of 3" :
            OnlineMatchSeries.IsActive ? $"Round {roundNumber} of 3" : $"Round {roundNumber}";
        WordiologyCanvas.Label(page, heading, 74, 12, 234, 39, 28, WordiologyCanvas.Cream, heading: true, key: "Round title");

        var timerRim = WordiologyCanvas.Place(page, "Timer rim", 126, 58, 128, 45);
        timerBackground = WordiologyCanvas.Surface(timerRim, WordiologyCanvas.Coral);
        var timerFace = WordiologyCanvas.Place(timerRim, "Timer background", 4, 4, 120, 37);
        WordiologyCanvas.Surface(timerFace, new Color32(32, 49, 83, 255));
        timer = WordiologyCanvas.Label(timerFace, "01:00", 1, 0, 118, 36, 26, WordiologyCanvas.Coral, heading: true);

        var letterTile = WordiologyCanvas.Place(page, "Starting letter tile", 149, 115, 83, 76);
        WordiologyCanvas.Surface(letterTile, WordiologyCanvas.Amber);
        string letter = Application.isPlaying ? AlphabetManager.GetSelectedLetter().ToString() : "M";
        WordiologyCanvas.Label(letterTile, letter, 1, 0, 81, 74, 56, WordiologyCanvas.Ink, heading: true, key: "Letter");

        var originalCards = grid != null ? grid.GetComponentsInChildren<CategoryCard>(true) : System.Array.Empty<CategoryCard>();
        for (int i = 0; i < categories.Count; i++)
        {
            Category category = categories[i];
            float x = i % 2 == 0 ? 12 : 195;
            float y = 230 + i / 2 * 89;
            string name = DifficultySettings.GetCategoryDisplayName(category);
            var tile = WordiologyCanvas.Place(page, $"Category card {i + 1}", x, y, 175, 78);
            Image border = WordiologyCanvas.Surface(tile, WordiologyCanvas.Rim);
            var face = WordiologyCanvas.Place(tile, "Card face", 3, 3, 169, 72);
            WordiologyCanvas.Surface(face, WordiologyCanvas.Blue);
            WordiologyCanvas.Artwork(face, CategoryIconMapper.Instance?.GetIcon(category), 7, 6, 26, 26);
            WordiologyCanvas.Label(face, name, 39, 4, 100, 28, 18, WordiologyCanvas.Cream, TextAlignmentOptions.MidlineLeft, key: "Category name");
            var answer = WordiologyCanvas.Label(face, "Tap to answer", 4, 31, 161, 36, 20, WordiologyCanvas.Cream);
            var check = WordiologyCanvas.Label(face, "✓", 140, 7, 22, 20, 18, WordiologyCanvas.Mint);
            check.gameObject.SetActive(false);
            CategoryCard original = System.Array.Find(originalCards, candidate => candidate.Category == category);
            var button = WordiologyCanvas.Hit(tile, name, 0, 0, 175, 78, () =>
                original?.GetComponent<Button>().onClick.Invoke(), "Category button");
            cards.Add(new Card {Game = original, Border = border, Answer = answer, Check = check, Button = button});
        }

        BuildEntry(page);
        var powerUps = FindAnyObjectByType<PowerUpUI>();
        LinkAction(page, "2× Score", 14, powerUps?.doubleScoreButton);
        var freeze = WordiologyCanvas.Place(page, "Practice Time Freeze", 137, 565, 108, 53);
        WordiologyCanvas.Surface(freeze, WordiologyCanvas.Blue);
        WordiologyCanvas.Label(freeze, "Time Freeze", 4, 0, 100, 53, 17, WordiologyCanvas.Cream);
        freeze.gameObject.SetActive(round != null && !round.IsOnlineRound);
        LinkAction(page, "Time Freeze", 137, powerUps?.timeFreezeButton);
        LinkAction(page, "Auto-Fill", 261, powerUps?.autoFillButton);

        finishButton = WordiologyCanvas.ActionButton(page, "STOP", 17, 645, 351, 62,
            () => originalFinish.onClick.Invoke(), out finish);
        LateUpdate();
    }

    private void BuildEntry(RectTransform page)
    {
        var row = WordiologyCanvas.Place(page, "Answer entry", 17, 506, 351, 46);
        row.gameObject.SetActive(false);
        var field = WordiologyCanvas.Place(row, "Answer", 0, 0, 245, 45);
        var background = WordiologyCanvas.Surface(field, WordiologyCanvas.Cream);
        background.raycastTarget = true;
        var text = WordiologyCanvas.Label(field, "", 10, 1, 225, 42, 23, WordiologyCanvas.Ink,
            TextAlignmentOptions.MidlineLeft);
        var placeholder = WordiologyCanvas.Label(field, "Enter an answer", 10, 1, 225, 42, 17, WordiologyCanvas.Panel,
            TextAlignmentOptions.MidlineLeft);
        if (!field.TryGetComponent(out TMP_InputField input)) input = field.gameObject.AddComponent<TMP_InputField>();
        input.targetGraphic = background;
        input.textViewport = field;
        input.textComponent = text;
        input.placeholder = placeholder;
        input.lineType = TMP_InputField.LineType.SingleLine;
        var submitPanel = WordiologyCanvas.Place(row, "Submit action", 254, 0, 97, 45);
        WordiologyCanvas.Surface(submitPanel, WordiologyCanvas.Amber);
        WordiologyCanvas.Label(submitPanel, "Submit", 0, 0, 97, 45, 20, WordiologyCanvas.Ink, heading: true);
        var submit = WordiologyCanvas.Hit(submitPanel, "Submit answer", 0, 0, 97, 45, null);
        if (!row.TryGetComponent(out DynamicInputField editor)) editor = row.gameObject.AddComponent<DynamicInputField>();
        Entry = editor;
        Entry.Bind(input, submit);
        if (!Application.isPlaying) row.gameObject.SetActive(true);
    }

    private void LinkAction(RectTransform parent, string name, float x, Button original)
    {
        var button = WordiologyCanvas.Hit(parent, name, x, 565, 108, 53, () => original?.onClick.Invoke());
        actions.Add((button, original));
    }

    private void LateUpdate()
    {
        if (round == null) return;
        int seconds = Mathf.Max(0, Mathf.CeilToInt(round.GetTimeRemaining()));
        timer.text = $"{seconds / 60:00}:{seconds % 60:00}";
        timerBackground.color = timer.color = seconds <= 20 || round.IsStopCountdown ? WordiologyCanvas.Coral : WordiologyCanvas.Cream;

        foreach (var card in cards)
        {
            if (card.Game == null) continue;
            card.Button.interactable = round.IsInputEnabled();
            card.Border.color = grid.CurrentlySelectedCard == card.Game ? WordiologyCanvas.Amber : WordiologyCanvas.Rim;
            card.Answer.text = card.Game.HasAnswer ? card.Game.SubmittedAnswer : "Tap to answer";
            card.Answer.fontSize = card.Game.HasAnswer ? 23 : 17;
            card.Answer.fontSizeMax = card.Answer.fontSize;
            card.Check.gameObject.SetActive(card.Game.HasAnswer);
        }
        foreach (var action in actions) action.View.interactable = action.Game != null && action.Game.interactable;
        finishButton.interactable = originalFinish != null && originalFinish.interactable;
        finish.text = round.HasLocalPlayerSubmitted() ? "LOCKED" :
            round.IsOnlineRound && !round.IsStopCountdown ? "STOP" : "Submit";
    }
}
