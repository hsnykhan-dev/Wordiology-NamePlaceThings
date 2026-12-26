using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;

public class FourPlayerResultManager : MonoBehaviour
{
    public static FourPlayerResultManager Instance { get; private set; }
    
    [Header("UI Panels")]
    [SerializeField] private GameObject resultsPanel;
    [SerializeField] private GameObject gameScreen;
    [SerializeField] private GameObject twoPlayerResultsPanel;
    
    [Header("Player Result Circles")]
    [SerializeField] private List<Image> playerCircles = new List<Image>();
    [SerializeField] private List<TextMeshProUGUI> playerScoreTexts = new List<TextMeshProUGUI>();
    [SerializeField] private List<TextMeshProUGUI> playerNameTexts = new List<TextMeshProUGUI>();
    
    [Header("Result Table")]
    [SerializeField] private Transform resultTableContainer;
    [SerializeField] private GameObject categoryRowPrefab;
    
    [Header("Overlays - Use Shared from ResultScreenManager")]
    [SerializeField] private ResultScreenManager resultScreenManager;
    
    [Header("Colors")]
    [SerializeField] private Color winnerColor = Color.green;
    [SerializeField] private Color loserColor = Color.red;
    [SerializeField] private Color drawColor = Color.yellow;
    
    [Header("Animation Settings")]
    [SerializeField] private float initialFadeDuration = 0.5f;
    [SerializeField] private float categoryRevealDelay = 0.8f;
    [SerializeField] private float scoreFlyDuration = 0.6f;
    [SerializeField] private float scoreUpdateDuration = 0.5f;
    [SerializeField] private float overlayDelay = 1.0f;
    
    private FourPlayerMatchResult matchResult;
    private WordiologyResults presentation;
    private int[] currentTotalScores = new int[4];
    
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        Instance = this;
    }
    
    public void DisplayResults(FourPlayerMatchResult result)
    {
        Debug.Log("<color=magenta>══════ FourPlayerResultManager.DisplayResults CALLED ══════</color>");
        
        if (result == null)
        {
            Debug.LogError("<color=red>Result is NULL!</color>");
            return;
        }
        
        matchResult = result;
        Debug.Log($"<color=cyan>Processing results for {matchResult.playerScores.Count} players</color>");
        
        matchResult.DetermineWinners();
        Debug.Log($"<color=cyan>Winners determined: {matchResult.winnerIds.Count} winners</color>");
        
        HideGameScreen();
        ShowResultsPanel();
        if (resultScreenManager != null)
            presentation = WordiologyResults.ShowFour(resultsPanel.transform, result, resultScreenManager.OnMainMenuClicked);
        
        StartCoroutine(AnimateResultsSequence());
    }
    
    private IEnumerator AnimateResultsSequence()
    {
        Debug.Log("<color=cyan>Starting results animation sequence...</color>");
        
        yield return new WaitForSeconds(initialFadeDuration);
        
        DisplayPlayerScores();
        
        yield return new WaitForSeconds(0.3f);
        
        yield return StartCoroutine(AnimateResultTable());
        
        yield return new WaitForSeconds(overlayDelay);
        
        DisplayOverlay();
        
        Debug.Log($"<color=lime>✅ 4-Player Results Animation Complete!</color>");
    }
    
    private IEnumerator AnimateResultTable()
    {
        Debug.Log("<color=cyan>AnimateResultTable: Creating category rows...</color>");
        
        // Clear existing rows
        foreach (Transform child in resultTableContainer)
        {
            Destroy(child.gameObject);
        }
        
        // Get all categories
        if (matchResult.playerScores.Count == 0)
        {
            Debug.LogWarning("<color=orange>No player scores to display!</color>");
            yield break;
        }
        
        var firstPlayer = matchResult.playerScores[0];
        Debug.Log($"<color=cyan>Animating {firstPlayer.categoryScores.Keys.Count} category rows...</color>");
        
        // Create each category row with delay and animate scores
        foreach (var category in firstPlayer.categoryScores.Keys)
        {
            CreateCategoryRow(category);
            
            yield return new WaitForSeconds(0.3f);
            
            // Animate scores for this category
            yield return StartCoroutine(AnimateCategoryScores(category));
            
            yield return new WaitForSeconds(categoryRevealDelay);
        }
        
        // Update final colors based on winners/losers
        UpdateFinalCircleColors();
        
        Debug.Log("<color=lime>✓ All category rows revealed</color>");
    }
    
    private void HideGameScreen()
    {
        if (gameScreen != null)
        {
            gameScreen.SetActive(false);
            Debug.Log("<color=yellow>✓ Game screen hidden</color>");
        }
        else
        {
            Debug.LogWarning("<color=orange>⚠ gameScreen reference is NULL!</color>");
        }
    }
    
    private void ShowResultsPanel()
    {
        // Activate parent ResultsScreen first
        if (resultsPanel != null && resultsPanel.transform.parent != null)
        {
            resultsPanel.transform.parent.gameObject.SetActive(true);
            Debug.Log($"<color=lime>✓ Parent ResultsScreen activated</color>");
        }
        
        // Deactivate 2-player panel, activate 4-player panel
        if (twoPlayerResultsPanel != null)
        {
            twoPlayerResultsPanel.SetActive(false);
        }
        
        // Activate the 4-player results panel
        if (resultsPanel != null)
        {
            resultsPanel.SetActive(true);
            Debug.Log($"<color=lime>✓ Four-player results panel shown (active={resultsPanel.activeSelf})</color>");
        }
        else
        {
            Debug.LogError("<color=red>⚠ resultsPanel reference is NULL!</color>");
        }
    }
    
    private void DisplayPlayerScores()
    {
        Debug.Log($"<color=cyan>DisplayPlayerScores: {matchResult.playerScores.Count} players, {playerCircles.Count} circles</color>");
        
        // Initialize all scores to 0
        for (int i = 0; i < 4; i++)
        {
            currentTotalScores[i] = 0;
        }
        
        for (int i = 0; i < matchResult.playerScores.Count && i < playerCircles.Count; i++)
        {
            PlayerMatchScore playerScore = matchResult.playerScores[i];
            
            // Start with 0 score
            if (playerScoreTexts[i] != null)
                playerScoreTexts[i].text = "0";
            
            if (playerNameTexts[i] != null)
                playerNameTexts[i].text = playerScore.username;
            
            // Start with neutral color
            if (playerCircles[i] != null)
            {
                playerCircles[i].color = Color.gray;
            }
            
            Debug.Log($"<color=cyan>  Player {i+1}: {playerScore.username} - Starting at 0 pts</color>");
        }
    }
    
    private void CreateCategoryRow(string category)
    {
        if (categoryRowPrefab == null || resultTableContainer == null)
            return;
        
        GameObject rowObj = Instantiate(categoryRowPrefab, resultTableContainer);
        
        FourPlayerCategoryRowUI rowUI = rowObj.GetComponent<FourPlayerCategoryRowUI>();
        if (rowUI != null)
        {
            rowUI.Setup(category, matchResult.playerScores);
        }
        else
        {
            Debug.LogWarning($"<color=yellow>FourPlayerCategoryRowUI component not found on prefab!</color>");
        }
    }
    
    private IEnumerator AnimateCategoryScores(string category)
    {
        // Get scores for this category for all players
        int[] categoryScores = new int[4];
        
        for (int i = 0; i < matchResult.playerScores.Count && i < 4; i++)
        {
            if (matchResult.playerScores[i].categoryScores.ContainsKey(category))
            {
                categoryScores[i] = matchResult.playerScores[i].categoryScores[category];
            }
            else
            {
                categoryScores[i] = 0;
            }
        }
        
        // Animate score update for each player
        yield return StartCoroutine(UpdateTotalScores(categoryScores));
    }
    
    private IEnumerator UpdateTotalScores(int[] addScores)
    {
        int[] startScores = new int[4];
        int[] targetScores = new int[4];
        
        // Store start and calculate target scores
        for (int i = 0; i < 4; i++)
        {
            startScores[i] = currentTotalScores[i];
            targetScores[i] = currentTotalScores[i] + addScores[i];
        }
        
        float elapsed = 0f;
        while (elapsed < scoreUpdateDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / scoreUpdateDuration;
            
            // Update each player's score
            for (int i = 0; i < 4; i++)
            {
                currentTotalScores[i] = Mathf.RoundToInt(Mathf.Lerp(startScores[i], targetScores[i], t));
                
                if (i < playerScoreTexts.Count && playerScoreTexts[i] != null)
                {
                    playerScoreTexts[i].text = currentTotalScores[i].ToString();
                }
            }
            
            yield return null;
        }
        
        // Ensure final values are exact
        for (int i = 0; i < 4; i++)
        {
            currentTotalScores[i] = targetScores[i];
            
            if (i < playerScoreTexts.Count && playerScoreTexts[i] != null)
            {
                playerScoreTexts[i].text = currentTotalScores[i].ToString();
            }
        }
    }
    
    private void UpdateFinalCircleColors()
    {
        for (int i = 0; i < matchResult.playerScores.Count && i < playerCircles.Count; i++)
        {
            PlayerMatchScore playerScore = matchResult.playerScores[i];
            
            if (playerCircles[i] != null)
            {
                if (matchResult.IsWinner(playerScore.playerId))
                {
                    playerCircles[i].color = winnerColor;
                }
                else
                {
                    playerCircles[i].color = loserColor;
                }
            }
        }
        
        Debug.Log("<color=lime>✓ Final circle colors updated</color>");
    }
    
    private void DisplayOverlay()
    {
        if (resultScreenManager == null)
        {
            Debug.LogError("<color=red>ResultScreenManager reference is null! Cannot show overlay.</color>");
            return;
        }
        
        string myPlayerId = PlayFabAuthManager.Instance?.PlayFabId;
        if (string.IsNullOrEmpty(myPlayerId)) myPlayerId = "Player";
        MatchResult matchResult = MatchResult.Lose;
        bool isSharedVictory = false;
        
        if (this.matchResult.allLose)
        {
            matchResult = MatchResult.Lose;
            Debug.Log("<color=red>All players lose!</color>");
        }
        else if (this.matchResult.isDraw)
        {
            matchResult = MatchResult.Draw;
            Debug.Log("<color=yellow>It's a draw!</color>");
        }
        else
        {
            bool iAmWinner = this.matchResult.IsWinner(myPlayerId);
            
            if (iAmWinner)
            {
                isSharedVictory = this.matchResult.winnerIds.Count > 1;
                matchResult = MatchResult.Win;
                Debug.Log("<color=lime>You win!</color>");
            }
            else
            {
                matchResult = MatchResult.Lose;
                Debug.Log("<color=red>You lose!</color>");
            }
        }
        
        // Record match statistics first so the overlay reads already-updated values
        if (MatchStatsManager.Instance != null)
        {
            MatchStatsManager.Instance.RecordMatch(matchResult);
            Debug.Log($"<color=cyan>📊 4-Player Match Stats Recorded: {matchResult}</color>");
        }

        // Record full match history entry for 4-player match
        RecordFourPlayerMatchHistory(matchResult);
        
        // Use shared overlay from ResultScreenManager
        if (presentation != null)
        {
            string summary = matchResult == MatchResult.Draw ? "Draw" :
                matchResult == MatchResult.Win ? (isSharedVictory ? "Shared victory" : "You win!") :
                this.matchResult.allLose ? "All players lose" : "Round lost";
            presentation.SetAction(summary, "Home", resultScreenManager.OnMainMenuClicked);
        }
        else
        {
            resultScreenManager.ShowOverlayForResult(matchResult, isSharedVictory);
        }
    }

    /// <summary>Builds opponent list from match result player scores and saves to MatchHistoryManager.</summary>
    private async void RecordFourPlayerMatchHistory(MatchResult result)
    {
        if (MatchHistoryManager.Instance == null)
        {
            Debug.LogWarning("<color=yellow>⚠️ MatchHistoryManager not found — 4P match history not recorded.</color>");
            return;
        }

        string myPlayerId = PlayFabAuthManager.Instance?.PlayFabId;
        if (string.IsNullOrEmpty(myPlayerId)) myPlayerId = "Player";

        // Build opponent list from all players except the local player
        var opponents = new List<OpponentData>();
        foreach (var playerScore in this.matchResult.playerScores)
        {
            if (playerScore.playerId == myPlayerId) continue;

            string cachedAvatar = string.Empty;
            if (AvatarManager.Instance != null)
                cachedAvatar = AvatarManager.Instance.GetCachedPlayerAvatar(playerScore.playerId) ?? string.Empty;

            opponents.Add(new OpponentData
            {
                userId      = playerScore.playerId,
                username    = playerScore.username ?? "Player",
                avatarName  = !string.IsNullOrEmpty(playerScore.avatarName) ? playerScore.avatarName : cachedAvatar
            });
        }

        // Resolve XP earned this match
        int totalXP = 0, baseXP = 0, bonusXP = 0;
        if (XPManager.Instance?.LastXPResult != null)
        {
            totalXP = XPManager.Instance.LastXPResult.earnedXP;
            bonusXP = XPManager.Instance.LastXPResult.winStreakBonus;
            baseXP  = totalXP - bonusXP;
        }

        GameDifficulty difficulty = (GameDifficulty)System.Enum.Parse(
            typeof(GameDifficulty),
            PlayerPrefs.GetString("Difficulty", "Easy"), ignoreCase: true);

        await MatchHistoryManager.Instance.RecordMatchResult(
            result:      result,
            baseXP:      baseXP,
            bonusXP:     bonusXP,
            playerCount: 4,
            difficulty:  difficulty,
            opponents:   opponents,
            isAIMatch:   false
        );

        Debug.Log($"<color=lime>✅ 4-Player match history recorded: {result}, {opponents.Count} opponents, +{totalXP} XP</color>");
    }
    
    public FourPlayerMatchResult GetMatchResult()
    {
        return matchResult;
    }
}
