using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    private static GameManager instance;
    public static GameManager Instance => instance;

    [Header("Components")]
    public RoundManager roundManager;
    public AnswerValidator answerValidator;
    public AIOpponent aiOpponent;
    public GameUIManager uiManager;
    public NewGameUI newGameUI;
    public ResultScreenManager resultScreenManager;

    [Header("Settings")]
    public bool isSinglePlayer = true;

    private GameData gameData;
    private List<Category> activeCategories;

    
  private void Awake()
{
    Debug.Log("<color=magenta>GameManager Awake called</color>");
    
    if (instance != null && instance != this)
    {
        Debug.LogWarning("<color=orange>Duplicate GameManager detected. Destroying THIS instance!</color>");
        Destroy(gameObject);
        return;
    }

    instance = this;
    Debug.Log("<color=magenta>GameManager instance set successfully</color>");
    
    EnsureXPManagerExists();

    // Initialize gameData HERE
    gameData = new GameData();
    Debug.Log("<color=lime>✓ GameData initialized</color>");

    string gameMode = PlayerPrefs.GetString("GameMode", "AI");
    isSinglePlayer = (gameMode == "AI");
    
    Debug.Log($"<color=cyan>Game Mode: {gameMode}, isSinglePlayer: {isSinglePlayer}</color>");

    activeCategories = DifficultySettings.GetCurrentCategories();
    
    if (activeCategories == null || activeCategories.Count == 0)
    {
        Debug.LogWarning("No active categories from DifficultySettings! Defaulting to Easy difficulty.");
        DifficultySettings.SetDifficulty(Difficulty.Easy);
        var round = DifficultySettings.CreateRound(Difficulty.Easy);
        activeCategories = round.Categories;
        DifficultySettings.SetCategories(activeCategories);
        AlphabetManager.SetSelectedLetter(round.Letter);
    }
    
    Debug.Log($"<color=cyan>Game initialized with {activeCategories.Count} categories: {string.Join(", ", activeCategories)}</color>");
 
    if (gameMode == "Friend")
    {
        if (GetComponent<FriendMatchRoundController>() == null)
        {
            gameObject.AddComponent<FriendMatchRoundController>();
            Debug.Log("<color=lime>✓ FriendMatchRoundController added to GameManager</color>");
        }
    }
}






    private void Start()
    {
        Debug.Log($"<color=magenta>GameManager Start called</color>");
        
        if (roundManager != null)
        {
            roundManager.OnRoundEnded += HandleRoundEnded;
            StartNewGame();
        }
        else
        {
            Debug.LogError("RoundManager is null in GameManager!");
        }
    }

    private void OnDestroy()
    {
        Debug.Log($"<color=magenta>GameManager OnDestroy called</color>");
        
        if (roundManager != null)
        {
            roundManager.OnRoundEnded -= HandleRoundEnded;
        }
        
        if (instance == this)
        {
            instance = null;
            Debug.Log($"<color=magenta>GameManager instance cleared</color>");
        }
    }

    public List<Category> GetActiveCategories()
    {
        if (activeCategories == null || activeCategories.Count == 0)
        {
            Debug.LogError("activeCategories is null! Returning empty list.");
            return new List<Category>();
        }
        return new List<Category>(activeCategories);
    }

    public void StartNewGame()
    {
        Debug.Log("<color=lime>===== STARTING NEW GAME =====</color>");
    
        // Reset/Initialize gameData
        gameData = new GameData();
        Debug.Log("<color=lime>✓ GameData reset for new game</color>");
    
        // Reset power-up usage tracker for new game
        if (PowerUpManager.Instance != null)
        {
            PowerUpManager.Instance.ResetUsageTrackerForNewGame();
            Debug.Log("<color=lime>✓ Power-up usage tracker reset</color>");
        }
    
        // Reset RoundManager to clear old data
        if (roundManager != null)
        {
            roundManager.ResetForNewGame();
        }
    
        // Reset AnswerValidator
        if (answerValidator != null)
        {
            answerValidator.ResetGame();
        }

        if (newGameUI != null)
        {
            newGameUI.Initialize();
        }

        if (roundManager != null)
        {
            roundManager.StartRound(OnlineMatchSeries.RoundNumber, true);
        }
    }




    private void HandleRoundEnded(RoundData roundData)
{
    StartCoroutine(HandleRoundEndedWithTransition(roundData));
}

private IEnumerator HandleRoundEndedWithTransition(RoundData roundData)
{
    Debug.Log("<color=cyan>===== ROUND ENDED =====</color>");
    
    int playerCount = PlayerPrefs.GetInt("PlayerCount", 2);
    string gameMode = PlayerPrefs.GetString("GameMode", "AI");
    
    // For 4-player multiplayer (Friend/World), route to FourPlayerMatchCoordinator
    if (playerCount == 4 && gameMode != "AI")
    {
        Debug.Log("<color=yellow>4-player multiplayer match detected - routing to FourPlayerMatchCoordinator</color>");
        
        if (FourPlayerMatchCoordinator.Instance != null)
        {
            FourPlayerMatchCoordinator.Instance.OnAllPlayersFinished();
        }
        else
        {
            Debug.LogError("<color=red>FourPlayerMatchCoordinator not found!</color>");
        }
        
        yield break;
    }
    
    // Generate AI answers for single-player modes
    if (isSinglePlayer)
    {
        if (playerCount == 4)
        {
            if (FourPlayerAIManager.Instance != null)
            {
                FourPlayerAIManager.Instance.GenerateAllBotAnswers(activeCategories, roundData.allAnswers);
                Debug.Log("<color=lime>✓ Generated answers for all 4-player AI bots</color>");
            }
            else
            {
                Debug.LogWarning("<color=yellow>FourPlayerAIManager not found for 4-player AI mode!</color>");
            }
        }
        else
        {
            if (aiOpponent != null)
            {
                var aiAnswers = aiOpponent.GenerateAnswers(activeCategories, roundData.allAnswers);
                foreach (var answer in aiAnswers)
                {
                    if (!roundData.allAnswers.ContainsKey(answer.category))
                    {
                        roundData.allAnswers[answer.category] = new List<PlayerAnswer>();
                    }
                    roundData.allAnswers[answer.category].Add(answer);
                }
                Debug.Log("<color=lime>✓ Generated answers for 2-player AI bot</color>");
            }
        }
    }
    
    if (PowerUpManager.Instance != null && PowerUpManager.Instance.isDoubleScoreActive)
    {
        string playerName = "Player";
        if (PlayFabAuthManager.Instance != null && PlayFabAuthManager.Instance.IsAuthenticated)
        {
            playerName = PlayFabAuthManager.Instance.Username ?? "Player";
        }
        roundData.MarkPlayerUsedDoubleScore(playerName);
    }

    answerValidator.ValidateAndScoreAnswers(roundData);
    gameData.rounds.Add(roundData);
    UpdateTotalScores(roundData);

    if (SceneTransitionManager.Instance != null)
    {
        SceneTransitionManager.Instance.FadeOut();
        yield return new WaitForSeconds(SceneTransitionManager.Instance.fadeOutDuration);
    }

    GameObject gameScreenToHide = null;
    
    if (newGameUI != null && newGameUI.gameScreen != null)
    {
        gameScreenToHide = newGameUI.gameScreen;
    }
    else if (uiManager != null && uiManager.gameScreen != null)
    {
        gameScreenToHide = uiManager.gameScreen;
    }
    
    if (gameScreenToHide != null)
    {
        gameScreenToHide.SetActive(false);
        Debug.Log("<color=yellow>Game screen hidden</color>");
    }

    if (playerCount == 4)
    {
        Debug.Log("<color=cyan>4-player mode detected - routing to FourPlayerResultManager</color>");
        
        if (FourPlayerResultManager.Instance != null)
        {
            FourPlayerMatchResult fourPlayerResult = new FourPlayerMatchResult
            {
                playerScores = new List<PlayerMatchScore>()
            };
            
            string localPlayerId = PlayFabAuthManager.Instance != null && PlayFabAuthManager.Instance.IsAuthenticated
                ? PlayFabAuthManager.Instance.PlayFabId
                : "Player";
            string localUsername = roundData.localPlayerName ?? "Player";
            
            PlayerMatchScore localPlayer = new PlayerMatchScore
            {
                playerId = localPlayerId,
                username = localUsername,
                categoryScores = new Dictionary<string, int>(),
                categoryAnswers = new Dictionary<string, string>(),
                totalScore = 0
            };
            
            foreach (var category in activeCategories)
            {
                int score = 0;
                string answer = "";
                
                if (roundData.allAnswers.ContainsKey(category))
                {
                    var playerAnswer = roundData.allAnswers[category].Find(a => a.playerName == localUsername);
                    
                    if (playerAnswer != null)
                    {
                        answer = playerAnswer.answer;
                        
                        score = playerAnswer.score;
                        if (score == 10 && roundData.DidPlayerUseDoubleScore(localUsername)) score *= 2;
                    }
                }
                
                localPlayer.categoryScores[category.ToString()] = score;
                localPlayer.categoryAnswers[category.ToString()] = answer;
                localPlayer.totalScore += score;
            }
            
            fourPlayerResult.playerScores.Add(localPlayer);
            
            if (AIBotManager.Instance != null && AIBotManager.Instance.GetActiveBots() != null)
            {
                foreach (var bot in AIBotManager.Instance.GetActiveBots())
                {
                    PlayerMatchScore botScore = new PlayerMatchScore
                    {
                        playerId = bot.botId,
                        username = bot.botName,
                        categoryScores = new Dictionary<string, int>(),
                        categoryAnswers = new Dictionary<string, string>(),
                        totalScore = 0
                    };
                    
                    foreach (var category in activeCategories)
                    {
                        int score = 0;
                        string answer = "";
                        
                        if (roundData.allAnswers.ContainsKey(category))
                        {
                            var botAnswer = roundData.allAnswers[category].Find(a => a.playerName == bot.botName);
                            
                            if (botAnswer != null)
                            {
                                answer = botAnswer.answer;
                                
                                score = botAnswer.score;
                            }
                        }
                        
                        botScore.categoryScores[category.ToString()] = score;
                        botScore.categoryAnswers[category.ToString()] = answer;
                        botScore.totalScore += score;
                    }
                    
                    fourPlayerResult.playerScores.Add(botScore);
                }
            }
            
            FourPlayerResultManager.Instance.DisplayResults(fourPlayerResult);
            Debug.Log("<color=lime>✓ 4-player AI results displayed</color>");
        }
        else
        {
            Debug.LogError("<color=red>FourPlayerResultManager not found!</color>");
        }
    }
    else
    {
        if (resultScreenManager != null)
        {
            resultScreenManager.ShowResults(roundData, activeCategories);
            Debug.Log("<color=lime>Results screen shown</color>");
        }
    }

    if (SceneTransitionManager.Instance != null)
    {
        SceneTransitionManager.Instance.FadeIn();
    }
}


    private void UpdateTotalScores(RoundData roundData)
    {
        foreach (var kvp in roundData.playerScores)
        {
            if (!gameData.finalScores.ContainsKey(kvp.Key))
            {
                gameData.finalScores[kvp.Key] = 0;
            }
            gameData.finalScores[kvp.Key] += kvp.Value;
        }
    }

    public void RestartGame()
    {
        StartNewGame();
    }
    
    private void EnsureXPManagerExists()
    {
        if (XPManager.Instance == null)
        {
            Debug.LogWarning("<color=yellow>⚠️ XPManager not found in Game Scene - creating it now (Bootstrap was skipped)</color>");
            GameObject xpManagerObj = new GameObject("XPManager");
            xpManagerObj.AddComponent<XPManager>();
        }
    }
}
