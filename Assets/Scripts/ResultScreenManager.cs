using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class ResultScreenManager : MonoBehaviour
{
    [Header("Results Screen Panel")]
    public GameObject resultsScreenPanel;
    
    [Header("Results Panels")]
    public GameObject twoPlayerResultsPanel;
    public GameObject fourPlayerResultsPanel;

    [Header("UI References")]
    public TextMeshProUGUI titleText;
    public CanvasGroup titleCanvasGroup;
    public CanvasGroup resultsContentGroup;

    [Header("Player 1 (Left)")]
    public CanvasGroup player1Container;
    public TextMeshProUGUI player1NameText;
    public Image player1NameBackground;
    public TextMeshProUGUI player1TotalScoreText;
    public Image player1ScoreCircle;
    public GameObject player1CrownIcon;
    public GameObject player1CrackEffect;

    [Header("Player 2 (Right)")]
    public CanvasGroup player2Container;
    public TextMeshProUGUI player2NameText;
    public Image player2NameBackground;
    public TextMeshProUGUI player2TotalScoreText;
    public Image player2ScoreCircle;
    public GameObject player2CrownIcon;
    public GameObject player2CrackEffect;

    [Header("Results Table")]
    public Transform categoriesContainer;
    public GameObject categoryRowPrefab;

    [Header("Win Overlay")]
    public GameObject winOverlayPanel;
    public CanvasGroup winOverlayCanvasGroup;
    public Image winTrophyImage;
    public TextMeshProUGUI winText;
    public TextMeshProUGUI winMatchesPlayedText;
    public TextMeshProUGUI winMatchWinsText;
    public Button winRematchButton;
    public Button winMainMenuButton;

    [Header("Loss Overlay")]
    public GameObject lossOverlayPanel;
    public CanvasGroup lossOverlayCanvasGroup;
    public Image lossTrophyImage;
    public TextMeshProUGUI lossText;
    public GameObject lossCrackOverlay;
    public TextMeshProUGUI lossMatchesPlayedText;
    public TextMeshProUGUI lossMatchWinsText;
    public Button lossRematchButton;
    public Button lossMainMenuButton;

    [Header("Draw Overlay")]
    public GameObject drawOverlayPanel;
    public CanvasGroup drawOverlayCanvasGroup;
    public TextMeshProUGUI drawText;
    public TextMeshProUGUI drawMatchesPlayedText;
    public TextMeshProUGUI drawMatchWinsText;
    public Button drawRematchButton;
    public Button drawMainMenuButton;

    [Header("Buttons")]
    public CanvasGroup buttonsCanvasGroup;
    public Button rematchButton;
    public Button mainMenuButton;

    [Header("Animation Settings")]
    public float initialFadeDuration = 0.5f;
    public float categoryRevealDelay = 0.8f;
    public float answerFadeDuration = 0.4f;
    public float scoreFlyDuration = 0.6f;
    public float scoreUpdateDuration = 0.5f;
    public float blurDuration = 0.5f;
    public float overlayFadeDuration = 0.5f;
    public float crownAnimationDuration = 0.8f;

    [Header("Colors")]
    public Color winnerColor = new Color(0.757f, 0.816f, 0.71f, 1f);
    public Color loserColor = new Color(0.757f, 0.71f, 0.71f, 1f);
    public Color neutralColor = new Color(0.7f, 0.7f, 0.7f, 1f);

    private int player1TotalScore = 0;
    private int player2TotalScore = 0;
    private RoundData currentRoundData;
    private List<Category> currentCategories;
    private bool animationComplete = false;
    private bool isMultiplayerMode = false;
    private WordiologyResults presentation;

    private string player1Name = "Player";
    private string player2Name = "Opponent";

    private void Awake()
    {
        string gameMode = PlayerPrefs.GetString("GameMode", "AI");
        isMultiplayerMode = (gameMode == "Friend" || gameMode == "World");

        SetupButtons();
        HideAllOverlays();

        if (resultsScreenPanel != null)
        {
            resultsScreenPanel.SetActive(false);
            Debug.Log("<color=cyan>ResultScreenManager: Results screen panel hidden on Awake</color>");
        }
        
        // Initialize both result panels as inactive
        if (twoPlayerResultsPanel != null)
        {
            twoPlayerResultsPanel.SetActive(false);
        }
        
        if (fourPlayerResultsPanel != null)
        {
            fourPlayerResultsPanel.SetActive(false);
        }
    }

    private void SetupButtons()
    {
        if (rematchButton != null)
            rematchButton.onClick.AddListener(OnRematchClicked);

        if (mainMenuButton != null)
            mainMenuButton.onClick.AddListener(OnMainMenuClicked);

        if (winRematchButton != null)
            winRematchButton.onClick.AddListener(OnRematchClicked);

        if (winMainMenuButton != null)
            winMainMenuButton.onClick.AddListener(OnMainMenuClicked);

        if (lossRematchButton != null)
            lossRematchButton.onClick.AddListener(OnRematchClicked);

        if (lossMainMenuButton != null)
            lossMainMenuButton.onClick.AddListener(OnMainMenuClicked);

        if (drawRematchButton != null)
            drawRematchButton.onClick.AddListener(OnRematchClicked);

        if (drawMainMenuButton != null)
            drawMainMenuButton.onClick.AddListener(OnMainMenuClicked);
    }

    private void HideAllOverlays()
    {
        if (player1CrownIcon != null) player1CrownIcon.gameObject.SetActive(false);
        if (player2CrownIcon != null) player2CrownIcon.gameObject.SetActive(false);
        if (player1CrackEffect != null) player1CrackEffect.SetActive(false);
        if (player2CrackEffect != null) player2CrackEffect.SetActive(false);

        if (winOverlayPanel != null) winOverlayPanel.SetActive(false);
        if (lossOverlayPanel != null) lossOverlayPanel.SetActive(false);
        if (drawOverlayPanel != null) drawOverlayPanel.SetActive(false);
        if (lossCrackOverlay != null) lossCrackOverlay.SetActive(false);

        if (winOverlayCanvasGroup != null) winOverlayCanvasGroup.alpha = 0f;
        if (lossOverlayCanvasGroup != null) lossOverlayCanvasGroup.alpha = 0f;
        if (drawOverlayCanvasGroup != null) drawOverlayCanvasGroup.alpha = 0f;
    }

    public void ShowResults(RoundData roundData, List<Category> categories)
{
    Debug.Log("<color=cyan>ResultScreenManager.ShowResults called (2-Player Mode)</color>");

    currentRoundData = roundData;
    currentCategories = categories;
    if (titleText != null && OnlineMatchSeries.IsActive)
        titleText.text = $"ROUND {roundData.roundNumber}  ·  {AlphabetManager.GetSelectedLetter()}";

    if (!gameObject.activeSelf)
    {
        gameObject.SetActive(true);
    }

    if (resultsScreenPanel != null)
    {
        resultsScreenPanel.SetActive(true);
        Debug.Log("<color=lime>✓ Results screen panel shown</color>");
    }
    
    // Activate 2-player panel, deactivate 4-player panel
    if (twoPlayerResultsPanel != null)
    {
        twoPlayerResultsPanel.SetActive(true);
        Debug.Log("<color=lime>✓ Two-player results panel activated</color>");
    }
    
    if (fourPlayerResultsPanel != null)
    {
        fourPlayerResultsPanel.SetActive(false);
    }

    // REMOVED: Photon room leave moved to ShowWinLossOverlay()

    SetInitialState();
    StartCoroutine(ShowResultsSequence());
}


    public void ShowOverlayForResult(MatchResult result, bool isSharedVictory = false)
    {
        Debug.Log($"<color=cyan>ResultScreenManager: Showing overlay for {result}</color>");
        
        HideAllOverlays();
        
        int matchesPlayed = 0;
        int matchWins = 0;
        
        if (MatchStatsManager.Instance != null)
        {
            matchesPlayed = MatchStatsManager.Instance.GetTotalMatches();
            matchWins = MatchStatsManager.Instance.GetTotalWins();
        }
        
        GameObject overlayToShow = null;
        CanvasGroup canvasGroupToFade = null;
        
        switch (result)
        {
            case MatchResult.Win:
                overlayToShow = winOverlayPanel;
                canvasGroupToFade = winOverlayCanvasGroup;
                
                if (winText != null)
                {
                    winText.text = isSharedVictory ? "SHARED VICTORY!" : "YOU WIN!";
                }
                
                if (winMatchesPlayedText != null)
                    winMatchesPlayedText.text = matchesPlayed.ToString();
                    
                if (winMatchWinsText != null)
                    winMatchWinsText.text = matchWins.ToString();
                break;
                
            case MatchResult.Lose:
                overlayToShow = lossOverlayPanel;
                canvasGroupToFade = lossOverlayCanvasGroup;
                
                if (lossText != null)
                    lossText.text = "YOU LOSE!";
                    
                if (lossMatchesPlayedText != null)
                    lossMatchesPlayedText.text = matchesPlayed.ToString();
                    
                if (lossMatchWinsText != null)
                    lossMatchWinsText.text = matchWins.ToString();
                    
                if (lossCrackOverlay != null)
                    lossCrackOverlay.SetActive(true);
                break;
                
            case MatchResult.Draw:
                overlayToShow = drawOverlayPanel;
                canvasGroupToFade = drawOverlayCanvasGroup;
                
                if (drawText != null)
                    drawText.text = "IT'S A DRAW!";
                    
                if (drawMatchesPlayedText != null)
                    drawMatchesPlayedText.text = matchesPlayed.ToString();
                    
                if (drawMatchWinsText != null)
                    drawMatchWinsText.text = matchWins.ToString();
                break;
        }
        
        if (overlayToShow != null)
        {
            overlayToShow.SetActive(true);
            
            if (canvasGroupToFade != null)
            {
                StartCoroutine(FadeInOverlay(canvasGroupToFade));
            }
        }
    }

    private IEnumerator ShowResultsSequence()
    {
        DeterminePlayerNames();
        presentation = WordiologyResults.Show(resultsScreenPanel.transform, currentRoundData, currentCategories,
            player1Name, player2Name, OnMainMenuClicked);

        if (isMultiplayerMode)
        {
            yield return new WaitForSeconds(1.5f);
        }

        yield return StartCoroutine(AnimateResultsSequence());
    }

    private void DeterminePlayerNames()
    {
        string gameMode = PlayerPrefs.GetString("GameMode", "AI");

        if (gameMode == "AI")
        {
            DetermineAIModeNames();
            return;
        }

        if (isMultiplayerMode)
        {
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }
            FetchMultiplayerNames();
            return;
        }

        player1Name = "Player";
        player2Name = "Opponent";

        if (player1NameText != null) player1NameText.text = player1Name;
        if (player2NameText != null) player2NameText.text = player2Name;
    }

    private void DetermineAIModeNames()
    {
        if (PlayFabAuthManager.Instance != null && PlayFabAuthManager.Instance.IsAuthenticated)
        {
            player1Name = PlayFabAuthManager.Instance.Username ?? "Player";
        }
        else
        {
            player1Name = "Player";
        }

        player2Name = "AI Bot";

        if (player1NameText != null) player1NameText.text = player1Name;
        if (player2NameText != null) player2NameText.text = player2Name;

        Debug.Log($"<color=cyan>AI Mode - Player names: {player1Name} (LEFT) vs {player2Name} (RIGHT)</color>");

        LogRoundDataForDebug();
    }

    private void LogRoundDataForDebug()
    {
        Debug.Log($"<color=cyan>Checking RoundData answers:</color>");
        if (currentRoundData != null && currentRoundData.allAnswers != null)
        {
            foreach (var kvp in currentRoundData.allAnswers)
            {
                Debug.Log($"<color=cyan>  Category {kvp.Key}: {kvp.Value.Count} answers</color>");
                foreach (var answer in kvp.Value)
                {
                    Debug.Log($"<color=cyan>    - Player: '{answer.playerName}' | Answer: '{answer.answer}' | Score: {answer.score}</color>");
                }
            }
        }
        else
        {
            Debug.LogError("<color=red>RoundData or allAnswers is null!</color>");
        }
    }

    private void FetchMultiplayerNames()
{
    if (PlayFabAuthManager.Instance != null && PlayFabAuthManager.Instance.IsAuthenticated)
    {
        player1Name = PlayFabAuthManager.Instance.Username ?? "You";
    }
    else
    {
        player1Name = "You";
    }

    if (PhotonMatchManager.Instance != null)
    {
        Photon.Realtime.Player opponent = PhotonMatchManager.Instance.GetOpponentPlayer();
        if (opponent != null)
        {
            player2Name = opponent.NickName ?? "Opponent";
        }
        else
        {
            player2Name = "Opponent";
        }
    }
    else
    {
        player2Name = "Opponent";
    }

    Debug.Log($"<color=lime>✓ Multiplayer Mode - Player names: {player1Name} (LEFT) vs {player2Name} (RIGHT)</color>");

    if (player1NameText != null) player1NameText.text = player1Name;
    if (player2NameText != null) player2NameText.text = player2Name;

    LogRoundDataForDebug();
}



    private void SetInitialState()
    {
        player1TotalScore = 0;
        player2TotalScore = 0;
        animationComplete = false;

        if (titleCanvasGroup != null) titleCanvasGroup.alpha = 0f;
        if (player1Container != null) player1Container.alpha = 0f;
        if (player2Container != null) player2Container.alpha = 0f;
        if (buttonsCanvasGroup != null) buttonsCanvasGroup.alpha = 0f;
        if (resultsContentGroup != null) resultsContentGroup.alpha = 1f;

        if (player1TotalScoreText != null) player1TotalScoreText.text = "0";
        if (player2TotalScoreText != null) player2TotalScoreText.text = "0";

        if (player1ScoreCircle != null) player1ScoreCircle.color = neutralColor;
        if (player2ScoreCircle != null) player2ScoreCircle.color = neutralColor;

        if (player1NameBackground != null) UpdateBackgroundGradient(player1NameBackground, neutralColor);
        if (player2NameBackground != null) UpdateBackgroundGradient(player2NameBackground, neutralColor);

        HideAllOverlays();

        if (categoriesContainer != null)
        {
            foreach (Transform child in categoriesContainer)
            {
                Destroy(child.gameObject);
            }
        }
    }

    private IEnumerator AnimateResultsSequence()
    {
        yield return StartCoroutine(AnimateInitialElements());
        yield return new WaitForSeconds(0.3f);

        foreach (Category category in currentCategories)
        {
            yield return StartCoroutine(AnimateCategoryRow(category));
            yield return new WaitForSeconds(categoryRevealDelay);
        }

        yield return StartCoroutine(ShowWinnerEffects());
        yield return new WaitForSeconds(0.5f);
        if (OnlineMatchSeries.IsActive)
            yield return StartCoroutine(ShowSeriesRoundResults());
        else
            yield return StartCoroutine(ShowWinLossOverlay());

        animationComplete = true;
    }

    private IEnumerator ShowSeriesRoundResults()
    {
        int round = currentRoundData.roundNumber;
        OnlineMatchSeries.PublishResult(round, player1TotalScore, player2TotalScore);
        yield return new WaitUntil(() => !OnlineMatchSeries.IsActive ||
            OnlineMatchSeries.Scoreboard.CompletedRounds >= round);
        if (!OnlineMatchSeries.IsActive) yield break;

        var standings = OnlineMatchSeries.Scoreboard;
        string letters = OnlineMatchSeries.Letters;
        bool localFirst = OnlineMatchSeries.LocalPlayerIsFirst;
        int localWins = localFirst ? standings.FirstWins : standings.SecondWins;
        int opponentWins = localFirst ? standings.SecondWins : standings.FirstWins;
        int localSlot = localFirst ? 0 : 1;
        player1TotalScoreText.text = standings.Scores[(round - 1) * 2 + localSlot].ToString();
        player2TotalScoreText.text = standings.Scores[(round - 1) * 2 + 1 - localSlot].ToString();

        void ExitSeries() => PhotonMatchStateController.Instance.ReturnToMenu();
        void OpenFinal() => presentation.ShowFinal(resultsScreenPanel.transform, standings, letters, localFirst,
            player1Name, player2Name, ExitSeries);
        void NextRound()
        {
            OnlineMatchSeries.ReadyForNextRound(round);
            presentation.WaitForOpponent();
        }

        if (standings.IsFinal)
            AwardXPForMatch(localWins > opponentWins, localWins == opponentWins, false);

        presentation.SetAction($"Series {localWins}–{opponentWins}", standings.IsFinal ? "Final Results" : "Next Round",
            standings.IsFinal ? OpenFinal : NextRound);
    }

    private IEnumerator AnimateInitialElements()
    {
        float elapsed = 0f;

        while (elapsed < initialFadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / initialFadeDuration;

            if (titleCanvasGroup != null) titleCanvasGroup.alpha = t;
            if (player1Container != null) player1Container.alpha = t;
            if (player2Container != null) player2Container.alpha = t;

            yield return null;
        }

        if (titleCanvasGroup != null) titleCanvasGroup.alpha = 1f;
        if (player1Container != null) player1Container.alpha = 1f;
        if (player2Container != null) player2Container.alpha = 1f;
    }

    private IEnumerator AnimateCategoryRow(Category category)
{
    string player1Answer = "";
    int player1Score = 0;
    string player2Answer = "";
    int player2Score = 0;

    if (currentRoundData.allAnswers.ContainsKey(category))
    {
        // Use localPlayerName as the authoritative identifier for score attribution.
        // This is set by RoundManager using the exact same string used to store answers,
        // eliminating any fallback-value mismatch between storage and display code paths.
        string localName = !string.IsNullOrEmpty(currentRoundData.localPlayerName)
            ? currentRoundData.localPlayerName
            : player1Name;

        foreach (PlayerAnswer answer in currentRoundData.allAnswers[category])
        {
            if (answer.playerName == localName)
            {
                player1Answer = answer.answer;
                player1Score = answer.score;
                
                if (currentRoundData.DidPlayerUseDoubleScore(localName) && player1Score == 10)
                {
                    player1Score *= 2;
                    Debug.Log($"<color=lime>💎 {localName} used 2x Score! {answer.score} → {player1Score} points (unique answer)</color>");
                }
            }
            else
            {
                player2Answer = answer.answer;
                player2Score = answer.score;
                
                if (currentRoundData.DidPlayerUseDoubleScore(answer.playerName) && player2Score == 10)
                {
                    player2Score *= 2;
                    Debug.Log($"<color=lime>💎 {answer.playerName} used 2x Score! {answer.score} → {player2Score} points (unique answer)</color>");
                }
            }
        }
    }

    Sprite icon = CategoryIconMapper.Instance != null ?
        CategoryIconMapper.Instance.GetLoadingScreenIcon(category) : null;

    if (categoryRowPrefab == null || categoriesContainer == null)
    {
        Debug.LogError("<color=red>categoryRowPrefab or categoriesContainer is null!</color>");
        yield break;
    }

    GameObject rowObj = Instantiate(categoryRowPrefab, categoriesContainer);
    AnimatedCategoryRow row = rowObj.GetComponent<AnimatedCategoryRow>();

    if (row != null)
    {
        row.Setup(category, icon, player1Answer, player1Score, player2Answer, player2Score);
        yield return StartCoroutine(row.AnimateReveal(answerFadeDuration));
        yield return new WaitForSeconds(0.2f);
        yield return StartCoroutine(AnimateScoreToCircles(row, player1Score, player2Score));
    }
}


    private IEnumerator AnimateScoreToCircles(AnimatedCategoryRow row, int score1, int score2)
    {
        Vector3 score1StartPos = row.GetPlayer1ScorePosition();
        Vector3 score2StartPos = row.GetPlayer2ScorePosition();

        Vector3 score1EndPos = player1ScoreCircle != null ? player1ScoreCircle.transform.position : score1StartPos;
        Vector3 score2EndPos = player2ScoreCircle != null ? player2ScoreCircle.transform.position : score2StartPos;

        GameObject flyingScore1 = CreateFlyingScoreText(score1, score1StartPos);
        GameObject flyingScore2 = CreateFlyingScoreText(score2, score2StartPos);

        float elapsed = 0f;
        while (elapsed < scoreFlyDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / scoreFlyDuration);

            if (flyingScore1 != null)
                flyingScore1.transform.position = Vector3.Lerp(score1StartPos, score1EndPos, t);

            if (flyingScore2 != null)
                flyingScore2.transform.position = Vector3.Lerp(score2StartPos, score2EndPos, t);

            yield return null;
        }

        if (flyingScore1 != null) Destroy(flyingScore1);
        if (flyingScore2 != null) Destroy(flyingScore2);

        yield return StartCoroutine(UpdateTotalScores(score1, score2));
    }

    private GameObject CreateFlyingScoreText(int score, Vector3 position)
    {
        if (score == 0) return null;

        GameObject obj = new GameObject("FlyingScore");
        obj.transform.SetParent(transform, false);
        obj.transform.position = position;

        TextMeshProUGUI text = obj.AddComponent<TextMeshProUGUI>();
        text.text = "+" + score;
        text.fontSize = 24;
        text.alignment = TextAlignmentOptions.Center;
        text.color = score == 10 ? Color.green : (score == 5 ? Color.yellow : Color.white);
        text.fontStyle = FontStyles.Bold;

        return obj;
    }

    private IEnumerator UpdateTotalScores(int addScore1, int addScore2)
    {
        int startScore1 = player1TotalScore;
        int startScore2 = player2TotalScore;

        int targetScore1 = startScore1 + addScore1;
        int targetScore2 = startScore2 + addScore2;

        float elapsed = 0f;
        while (elapsed < scoreUpdateDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / scoreUpdateDuration;

            player1TotalScore = Mathf.RoundToInt(Mathf.Lerp(startScore1, targetScore1, t));
            player2TotalScore = Mathf.RoundToInt(Mathf.Lerp(startScore2, targetScore2, t));

            if (player1TotalScoreText != null)
                player1TotalScoreText.text = player1TotalScore.ToString();

            if (player2TotalScoreText != null)
                player2TotalScoreText.text = player2TotalScore.ToString();

            UpdateCircleColors();

            yield return null;
        }

        player1TotalScore = targetScore1;
        player2TotalScore = targetScore2;

        if (player1TotalScoreText != null)
            player1TotalScoreText.text = player1TotalScore.ToString();

        if (player2TotalScoreText != null)
            player2TotalScoreText.text = player2TotalScore.ToString();

        UpdateCircleColors();
    }

    private void UpdateCircleColors()
    {
        if (player1TotalScore > player2TotalScore)
        {
            if (player1ScoreCircle != null) player1ScoreCircle.color = Color.Lerp(player1ScoreCircle.color, winnerColor, Time.deltaTime * 5f);
            if (player2ScoreCircle != null) player2ScoreCircle.color = Color.Lerp(player2ScoreCircle.color, loserColor, Time.deltaTime * 5f);

            if (player1NameBackground != null) UpdateBackgroundGradient(player1NameBackground, winnerColor);
            if (player2NameBackground != null) UpdateBackgroundGradient(player2NameBackground, loserColor);
        }
        else if (player2TotalScore > player1TotalScore)
        {
            if (player1ScoreCircle != null) player1ScoreCircle.color = Color.Lerp(player1ScoreCircle.color, loserColor, Time.deltaTime * 5f);
            if (player2ScoreCircle != null) player2ScoreCircle.color = Color.Lerp(player2ScoreCircle.color, winnerColor, Time.deltaTime * 5f);

            if (player1NameBackground != null) UpdateBackgroundGradient(player1NameBackground, loserColor);
            if (player2NameBackground != null) UpdateBackgroundGradient(player2NameBackground, winnerColor);
        }
        else
        {
            if (player1ScoreCircle != null) player1ScoreCircle.color = Color.Lerp(player1ScoreCircle.color, neutralColor, Time.deltaTime * 5f);
            if (player2ScoreCircle != null) player2ScoreCircle.color = Color.Lerp(player2ScoreCircle.color, neutralColor, Time.deltaTime * 5f);

            if (player1NameBackground != null) UpdateBackgroundGradient(player1NameBackground, neutralColor);
            if (player2NameBackground != null) UpdateBackgroundGradient(player2NameBackground, neutralColor);
        }
    }

    private void UpdateBackgroundGradient(Image background, Color baseColor)
    {
        if (background == null) return;
        background.color = new Color(baseColor.r, baseColor.g, baseColor.b, 0.5f);
    }

    private IEnumerator ShowWinnerEffects()
    {
        bool player1Won = player1TotalScore > player2TotalScore;
        bool player2Won = player2TotalScore > player1TotalScore;

        if (player1Won && player1CrownIcon != null)
        {
            player1CrownIcon.gameObject.SetActive(true);
            yield return StartCoroutine(AnimateCrown(player1CrownIcon));
        }

        if (player2Won && player2CrownIcon != null)
        {
            player2CrownIcon.gameObject.SetActive(true);
            yield return StartCoroutine(AnimateCrown(player2CrownIcon));
        }

        if (player1Won && player2CrackEffect != null)
        {
            player2CrackEffect.SetActive(true);
            yield return StartCoroutine(AnimateCrackEffect(player2CrackEffect));
        }

        if (player2Won && player1CrackEffect != null)
        {
            player1CrackEffect.SetActive(true);
            yield return StartCoroutine(AnimateCrackEffect(player1CrackEffect));
        }
    }

    private IEnumerator AnimateCrown(GameObject crownObject)
    {
        Image crownIcon = crownObject.GetComponent<Image>();
        if (crownIcon == null)
        {
            Debug.LogWarning("<color=yellow>Crown object doesn't have an Image component!</color>");
            yield break;
        }

        Vector3 startScale = Vector3.zero;
        Vector3 targetScale = Vector3.one;

        Color startColor = crownIcon.color;
        startColor.a = 0f;
        crownIcon.color = startColor;

        float elapsed = 0f;
        while (elapsed < crownAnimationDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / crownAnimationDuration);

            crownObject.transform.localScale = Vector3.Lerp(startScale, targetScale, t);

            Color color = crownIcon.color;
            color.a = t;
            crownIcon.color = color;

            yield return null;
        }

        crownObject.transform.localScale = targetScale;
        Color finalColor = crownIcon.color;
        finalColor.a = 1f;
        crownIcon.color = finalColor;
    }

    private IEnumerator AnimateCrackEffect(GameObject crackEffect)
    {
        CanvasGroup crackGroup = crackEffect.GetComponent<CanvasGroup>();
        if (crackGroup == null)
        {
            crackGroup = crackEffect.AddComponent<CanvasGroup>();
        }

        crackGroup.alpha = 0f;

        float elapsed = 0f;
        float duration = 0.5f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            crackGroup.alpha = elapsed / duration;
            yield return null;
        }

        crackGroup.alpha = 1f;
    }

    private IEnumerator ShowWinLossOverlay()
    {
        yield return StartCoroutine(BlurBackground());

        bool playerWon = player1TotalScore > player2TotalScore;
        bool isDraw = false;
        bool isBothLose = false;
        
        if (player1TotalScore == player2TotalScore)
        {
            if (player1TotalScore == 0 && player2TotalScore == 0)
            {
                isBothLose = true;
                Debug.Log("<color=yellow>⚠ Both players scored 0 - Both Lose!</color>");
            }
            else
            {
                isDraw = true;
                Debug.Log($"<color=cyan>🤝 Draw! Both players scored {player1TotalScore}</color>");
            }
        }
        
        AwardXPForMatch(playerWon, isDraw, isBothLose);

        if (isMultiplayerMode && PhotonMatchManager.Instance != null)
            PhotonMatchManager.Instance.CloseMatch();

        if (presentation != null)
        {
            string summary = playerWon ? "You win!" : isDraw ? "Draw" : isBothLose ? "Both lose" : "Round lost";
            presentation.SetAction(summary, isMultiplayerMode ? "Home" : "Play Again",
                isMultiplayerMode ? OnMainMenuClicked : HandleAIRematch);
            yield break;
        }

        int matchesPlayed = 0;
        int matchWins = 0;
        
        if (MatchStatsManager.Instance != null)
        {
            matchesPlayed = MatchStatsManager.Instance.GetTotalMatches();
            matchWins = MatchStatsManager.Instance.GetTotalWins();
        }
        else
        {
            matchesPlayed = PlayerPrefs.GetInt("MatchesPlayed", 0);
            matchWins = PlayerPrefs.GetInt("MatchWins", 0);
        }

        GameObject overlayToShow = null;
        CanvasGroup canvasGroupToFade = null;

        if (isBothLose && lossOverlayPanel != null)
        {
            overlayToShow = lossOverlayPanel;
            canvasGroupToFade = lossOverlayCanvasGroup;

            if (lossText != null)
                lossText.text = "BOTH LOSE!";

            if (lossMatchesPlayedText != null)
                lossMatchesPlayedText.text = matchesPlayed.ToString();

            if (lossMatchWinsText != null)
                lossMatchWinsText.text = matchWins.ToString();

            if (lossCrackOverlay != null)
            {
                lossCrackOverlay.SetActive(true);
            }
        }
        else if (isDraw && drawOverlayPanel != null)
        {
            overlayToShow = drawOverlayPanel;
            canvasGroupToFade = drawOverlayCanvasGroup;

            if (drawText != null)
                drawText.text = "IT'S A DRAW!";

            if (drawMatchesPlayedText != null)
                drawMatchesPlayedText.text = matchesPlayed.ToString();

            if (drawMatchWinsText != null)
                drawMatchWinsText.text = matchWins.ToString();
        }
        else if (playerWon && winOverlayPanel != null)
        {
            overlayToShow = winOverlayPanel;
            canvasGroupToFade = winOverlayCanvasGroup;

            if (winMatchesPlayedText != null)
                winMatchesPlayedText.text = matchesPlayed.ToString();

            if (winMatchWinsText != null)
                winMatchWinsText.text = matchWins.ToString();
        }
        else if (!playerWon && lossOverlayPanel != null)
        {
            overlayToShow = lossOverlayPanel;
            canvasGroupToFade = lossOverlayCanvasGroup;

            if (lossMatchesPlayedText != null)
                lossMatchesPlayedText.text = matchesPlayed.ToString();

            if (lossMatchWinsText != null)
                lossMatchWinsText.text = matchWins.ToString();

            if (lossCrackOverlay != null)
            {
                lossCrackOverlay.SetActive(true);
            }
        }

        if (overlayToShow != null)
        {
            overlayToShow.SetActive(true);
        }

        if (canvasGroupToFade != null)
        {
            canvasGroupToFade.alpha = 0f;
            yield return StartCoroutine(FadeInOverlay(canvasGroupToFade));
        }
    }


    private IEnumerator BlurBackground()
    {
        if (resultsContentGroup == null) yield break;

        float elapsed = 0f;
        while (elapsed < blurDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / blurDuration;

            resultsContentGroup.alpha = Mathf.Lerp(1f, 0.3f, t);

            yield return null;
        }

        resultsContentGroup.alpha = 0.3f;
    }

    private IEnumerator FadeInOverlay(CanvasGroup canvasGroup)
    {
        if (canvasGroup == null) yield break;

        float elapsed = 0f;
        while (elapsed < overlayFadeDuration)
        {
            elapsed += Time.deltaTime;
            canvasGroup.alpha = elapsed / overlayFadeDuration;
            yield return null;
        }

        canvasGroup.alpha = 1f;
    }

    private void OnRematchClicked()
    {
        if (isMultiplayerMode)
        {
            HandleMultiplayerRematch();
        }
        else
        {
            HandleAIRematch();
        }
    }

    private void HandleAIRematch()
    {
        Debug.Log("<color=cyan>Starting AI rematch with same difficulty...</color>");
        LoadingScreenManager.LoadPractice();
    }

    private void HandleMultiplayerRematch()
    {
        Debug.Log("<color=yellow>⚠ Rematch feature coming soon for multiplayer matches!</color>");
        OnMainMenuClicked();
    }

    internal void OnMainMenuClicked()
{
    Debug.Log($"<color=magenta>🏠 OnMainMenuClicked() - isMultiplayerMode={isMultiplayerMode}, PhotonMatchStateController.Instance={PhotonMatchStateController.Instance != null}</color>");
    
    if (isMultiplayerMode && PhotonMatchStateController.Instance != null)
    {
        // The two-player results overlay can already be leaving the room when this is clicked.
        if (currentRoundData != null)
            PhotonMatchStateController.Instance.ReturnToMenu();
        else
            PhotonMatchStateController.Instance.FinishMatch();
    }
    else
    {
        Debug.Log("<color=yellow>⚠ Not multiplayer or no PhotonMatchStateController, loading menu directly...</color>");
        
        if (PhotonMatchManager.Instance != null)
        {
            PhotonMatchManager.Instance.CloseMatch();
        }

        if (GameManager.Instance != null)
        {
            Destroy(GameManager.Instance.gameObject);
        }

        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.LoadScene("Main Menu");
        }
        else
        {
            SceneManager.LoadScene("Main Menu");
        }
    }
}
    
    private void AwardXPForMatch(bool playerWon, bool isDraw, bool isBothLose)
    {
        if (XPManager.Instance == null)
        {
            Debug.LogWarning("<color=yellow>⚠️ XPManager not found, skipping XP award</color>");
            return;
        }
        
        MatchResult matchResult;
        if (isBothLose)
        {
            matchResult = MatchResult.Lose;
        }
        else if (isDraw)
        {
            matchResult = MatchResult.Draw;
        }
        else if (playerWon)
        {
            matchResult = MatchResult.Win;
        }
        else
        {
            matchResult = MatchResult.Lose;
        }
        
        GameDifficulty difficulty = GetCurrentDifficulty();
        int playerCount = GetPlayerCount();
        
        Debug.Log($"<color=cyan>📊 Awarding XP: {matchResult}, Difficulty: {difficulty}, Players: {playerCount}</color>");
        
        XPManager.Instance.AwardXP(matchResult, difficulty, playerCount);
        
        if (MatchStatsManager.Instance != null)
        {
            MatchStatsManager.Instance.RecordMatch(matchResult);
        }
        
        RecordMatchHistory(matchResult, difficulty, playerCount);
    }
    
    private GameDifficulty GetCurrentDifficulty()
    {
        string difficultyString = PlayerPrefs.GetString("Difficulty", "Medium");
        
        if (System.Enum.TryParse<GameDifficulty>(difficultyString, true, out GameDifficulty difficulty))
        {
            return difficulty;
        }
        
        if (GameManager.Instance != null && GameManager.Instance.aiOpponent != null)
        {
            AIDifficulty aiDiff = GameManager.Instance.aiOpponent.difficulty;
            return aiDiff switch
            {
                AIDifficulty.Easy => GameDifficulty.Easy,
                AIDifficulty.Medium => GameDifficulty.Medium,
                AIDifficulty.Hard => GameDifficulty.Hard,
                _ => GameDifficulty.Medium
            };
        }
        
        return GameDifficulty.Medium;
    }
    
    private int GetPlayerCount()
    {
        string gameMode = PlayerPrefs.GetString("GameMode", "AI");
        
        if (gameMode == "AI")
        {
            return 1;
        }
        
        int playerCount = PlayerPrefs.GetInt("PlayerCount", 2);
        return playerCount;
    }

    private async void RecordMatchHistory(MatchResult result, GameDifficulty difficulty, int playerCount)
    {
        EnsureMatchHistoryManagerExists();
        
        if (MatchHistoryManager.Instance == null)
        {
            Debug.LogWarning("<color=yellow>⚠️ MatchHistoryManager not found</color>");
            return;
        }
        
        int baseXP = 0;
        int bonusXP = 0;
        int totalXP = 0;
        
        if (XPManager.Instance != null && XPManager.Instance.LastXPResult != null)
        {
            totalXP = XPManager.Instance.LastXPResult.earnedXP;
            bonusXP = XPManager.Instance.LastXPResult.winStreakBonus;
            baseXP = totalXP - bonusXP;
        }
        
        Debug.Log($"<color=cyan>📊 Recording match: Difficulty={difficulty}, PlayerCount={playerCount}, TotalXP={totalXP}, BaseXP={baseXP}, BonusXP={bonusXP}</color>");
        
        var opponents = new List<OpponentData>();
        
        string gameMode = PlayerPrefs.GetString("GameMode", "AI");
        bool isAIMatch = (gameMode == "AI");
        
        if (isAIMatch)
        {
            opponents.Add(new OpponentData
            {
                userId = "AI",
                username = "AI Bot",
                profilePictureUrl = null
            });
        }
        else if (PhotonMatchManager.Instance != null)
        {
            var opponent = PhotonMatchManager.Instance.GetOpponentPlayer();
            if (opponent != null)
            {
                string opponentId = opponent.CustomProperties.TryGetValue("PlayFabId", out object playFabId)
                    ? playFabId as string
                    : opponent.UserId;
                // Pull avatar from cache — it was stored when the match room was joined
                string cachedAvatar = string.Empty;
                if (AvatarManager.Instance != null && !string.IsNullOrEmpty(opponentId))
                    cachedAvatar = AvatarManager.Instance.GetCachedPlayerAvatar(opponentId) ?? string.Empty;

                opponents.Add(new OpponentData
                {
                    userId             = opponentId,
                    username           = opponent.NickName ?? "Opponent",
                    profilePictureUrl  = null,
                    avatarName         = cachedAvatar
                });
            }
        }
        
        await MatchHistoryManager.Instance.RecordMatchResult(
            result: result,
            baseXP: baseXP,
            bonusXP: bonusXP,
            playerCount: playerCount,
            difficulty: difficulty,
            opponents: opponents,
            isAIMatch: isAIMatch
        );
        
        Debug.Log($"<color=lime>✅ Match history recorded: {result}, {totalXP} XP (Base: {baseXP}, Bonus: {bonusXP})</color>");
    }

    private void EnsureMatchHistoryManagerExists()
    {
        if (MatchHistoryManager.Instance == null)
        {
            Debug.LogWarning("<color=yellow>⚠️ MatchHistoryManager not found - creating it now</color>");
            GameObject historyManagerObj = new GameObject("MatchHistoryManager");
            historyManagerObj.AddComponent<MatchHistoryManager>();
        }
    }

}
