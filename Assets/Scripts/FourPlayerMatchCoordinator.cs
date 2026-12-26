using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using System.Collections.Generic;
using System.Linq;

public class FourPlayerMatchCoordinator : MonoBehaviour
{
    public static FourPlayerMatchCoordinator Instance { get; private set; }
    
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        Instance = this;
    }
    
    private void Start()
    {
        int playerCount = PlayerPrefs.GetInt("PlayerCount", 2);
        string gameMode = PlayerPrefs.GetString("GameMode", "");
        
        if (playerCount == 4)
        {
            if (gameMode == "AI")
            {
                InitializeFourPlayerAIMatch();
            }
            else if (PhotonNetwork.InRoom)
            {
                InitializeFourPlayerMultiplayerMatch();
            }
        }
    }
    
    private void InitializeFourPlayerAIMatch()
    {
        Debug.Log("<color=cyan>Initializing 4-player AI match...</color>");
        SetupAIPlayers();
    }
    
    private void InitializeFourPlayerMultiplayerMatch()
    {
        Debug.Log("<color=cyan>Initializing 4-player multiplayer match...</color>");
        
        if (PhotonMatchManager.Instance != null)
        {
            PhotonMatchManager.Instance.AssignPlayerSlots();
        }
    }
    
    private void SetupAIPlayers()
    {
        if (AIBotManager.Instance == null)
        {
            new GameObject("AIBotManager").AddComponent<AIBotManager>();
        }
        
        int botCount = 3; // Host + 3 bots for 4-player AI
        int difficultyLevel = GetDifficultyLevel();
        
        List<AIPlayerProfile> bots = AIBotManager.Instance.CreateBots(botCount, difficultyLevel);
        
        if (FourPlayerAIManager.Instance != null)
        {
            FourPlayerAIManager.Instance.SetActiveBots(bots);
            Debug.Log("<color=lime>✓ Registered bots with FourPlayerAIManager for answer generation</color>");
        }
        else
        {
            Debug.LogWarning("<color=yellow>FourPlayerAIManager not found! AI bots won't generate answers.</color>");
        }
        
        if (FourPlayerStatusUI.Instance != null)
        {
            for (int i = 0; i < bots.Count && i < 3; i++)
            {
                FourPlayerStatusUI.Instance.AssignPlayer(bots[i].botId, bots[i].botName, i + 1, false);
            }
        }
        
        Debug.Log($"<color=lime>✓ Created {bots.Count} AI bots</color>");
    }
    
    private int GetDifficultyLevel()
    {
        string difficulty = PlayerPrefs.GetString("Difficulty", "Easy");
        
        switch (difficulty.ToLower())
        {
            case "easy": return 1;
            case "medium": return 2;
            case "hard": return 3;
            default: return 1;
        }
    }
    
   public void OnAllPlayersReady()
{
    Debug.Log("<color=lime>All players ready - starting match!</color>");
    
    // The match will start via the normal game flow
    // RoundManager is initialized in the Game Screen scene
}

    
    public void OnPlayerAnswersSubmitted(string playerId)
{
    Debug.Log($"<color=cyan>Player {playerId} submitted answers</color>");
    
    // The submission tracking is handled by PhotonMatchManager
    // Results will be processed by the game flow
}

private bool CheckAllPlayersSubmitted()
{
    if (!PhotonNetwork.InRoom)
        return false;
    
    foreach (var player in PhotonNetwork.PlayerList)
    {
        if (player.CustomProperties.ContainsKey("finished"))
        {
            bool finished = (bool)player.CustomProperties["finished"];
            if (!finished)
                return false;
        }
        else
        {
            return false;
        }
    }
    
    return true;
}

    public void OnAllPlayersFinished()
    {
        Debug.Log("<color=lime>✓ All players finished - processing results...</color>");
        
        CollectAndProcessResults();
    }
    
    private void CollectAndProcessResults()
    {
        Debug.Log("<color=magenta>══════ CollectAndProcessResults CALLED ══════</color>");
        
        if (PhotonMatchManager.Instance == null)
        {
            Debug.LogError("<color=red>PhotonMatchManager.Instance is NULL!</color>");
            return;
        }
        
        Debug.Log("<color=cyan>Getting all player answers...</color>");
        var allAnswers = PhotonMatchManager.Instance.GetAllPlayersAnswers(GameManager.Instance.roundManager.GetPlayerAnswers());
        Debug.Log($"<color=cyan>Retrieved answers for {allAnswers.Count} players</color>");
        
        List<Category> activeCategories = GetActiveCategories();
        
        if (activeCategories == null || activeCategories.Count == 0)
        {
            Debug.LogError("<color=red>No active categories found!</color>");
            return;
        }
        
        Debug.Log($"<color=cyan>Processing {activeCategories.Count} categories</color>");
        
        // Create result data structure
        FourPlayerMatchResult result = new FourPlayerMatchResult
        {
            playerScores = new List<PlayerMatchScore>()
        };
        
        // Initialize player scores
        foreach (var player in PhotonNetwork.PlayerList)
        {
            string playerId = player.CustomProperties.ContainsKey("PlayFabId") 
                ? player.CustomProperties["PlayFabId"].ToString() 
                : player.UserId;
            
            var playerScore = new PlayerMatchScore
            {
                playerId = playerId,
                username = player.NickName,
                categoryScores = new Dictionary<string, int>(),
                categoryAnswers = new Dictionary<string, string>(),
                totalScore = 0
            };
            
            result.playerScores.Add(playerScore);
            Debug.Log($"<color=cyan>Initialized score for player: {playerScore.username} ({playerId})</color>");
        }
        
        // Calculate scores for each category
        foreach (var category in activeCategories)
        {
            CalculateCategoryScores(result, category, allAnswers);
        }
        
        // Calculate total scores
        foreach (var playerScore in result.playerScores)
        {
            playerScore.totalScore = playerScore.categoryScores.Values.Sum();
            
            Debug.Log($"<color=lime>✓ Player: {playerScore.username}, Total Score: {playerScore.totalScore}</color>");
        }
        
        // Display results
        Debug.Log("<color=magenta>Checking FourPlayerResultManager.Instance...</color>");
        if (FourPlayerResultManager.Instance != null)
        {
            Debug.Log("<color=lime>✓ FourPlayerResultManager found, calling DisplayResults...</color>");
            FourPlayerResultManager.Instance.DisplayResults(result);
        }
        else
        {
            Debug.LogError("<color=red>⚠ FourPlayerResultManager.Instance is NULL!</color>");
        }
        
        Debug.Log("<color=lime>✓ Results processed and displayed</color>");
    }
    
    private void CalculateCategoryScores(FourPlayerMatchResult result, Category category, Dictionary<string, Dictionary<string, string>> allAnswers)
    {
        const int UniqueAnswerScore = 10;
        const int SharedAnswerScore = 5;
        const int InvalidAnswerScore = 0;

        string categoryName = category.ToString();
        var database = WordDatabase.Instance;
        var answerGroups = new Dictionary<string, List<PlayerMatchScore>>();

        foreach (var playerScore in result.playerScores)
        {
            string answer = "";
            if (allAnswers.TryGetValue(playerScore.playerId, out var playerAnswers) &&
                playerAnswers.TryGetValue(categoryName, out string submitted))
                answer = submitted;

            playerScore.categoryAnswers[categoryName] = answer;
            if (!AlphabetManager.StartsWithSelectedLetter(answer) ||
                !database.TryResolveAnswer(category, answer, out string answerId))
            {
                playerScore.categoryScores[categoryName] = InvalidAnswerScore;
                continue;
            }

            if (!answerGroups.TryGetValue(answerId, out var matches))
            {
                matches = new List<PlayerMatchScore>();
                answerGroups.Add(answerId, matches);
            }
            matches.Add(playerScore);
        }

        foreach (var matches in answerGroups.Values)
        {
            int score = matches.Count > 1 ? SharedAnswerScore : UniqueAnswerScore;
            foreach (var playerScore in matches)
                playerScore.categoryScores[categoryName] = score;
        }
    }

    private List<Category> GetActiveCategories()
    {
        // Try to get from GameManager
        if (GameManager.Instance != null)
        {
            return GameManager.Instance.GetActiveCategories();
        }
        
        // Fallback: use DifficultySettings
        List<Category> categories = DifficultySettings.GetCurrentCategories();
        if (categories != null && categories.Count > 0)
        {
            return categories;
        }
        
        // Last resort: default set
        Debug.LogWarning("Could not get active categories, using default set");
        return new List<Category> 
        { 
            Category.Person, 
            Category.Things, 
            Category.Brands, 
            Category.Sports, 
            Category.Food, 
            Category.AnimalBirds 
        };
    }
}
