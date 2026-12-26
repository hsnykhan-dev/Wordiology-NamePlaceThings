using UnityEngine;
using System.Collections.Generic;

public class FourPlayerAIManager : MonoBehaviour
{
    public static FourPlayerAIManager Instance { get; private set; }
    
    private List<AIPlayerProfile> activeBots;
    
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        Instance = this;
    }
    
    public bool IsFourPlayerAIMode()
    {
        int playerCount = PlayerPrefs.GetInt("PlayerCount", 2);
        string gameMode = PlayerPrefs.GetString("GameMode", "AI");
        return playerCount == 4 && gameMode == "AI";
    }
    
    public void SetActiveBots(List<AIPlayerProfile> bots)
    {
        activeBots = bots;
        Debug.Log($"<color=lime>✓ FourPlayerAIManager: Registered {bots.Count} active bots</color>");
    }
    
    public void GenerateAllBotAnswers(
        List<Category> activeCategories,
        Dictionary<Category, List<PlayerAnswer>> allAnswers
    )
    {
        if (activeBots == null || activeBots.Count == 0)
        {
            Debug.LogWarning("<color=yellow>No active bots to generate answers for!</color>");
            return;
        }
        
        List<string> existingWords = new List<string>();
        
        foreach (var categoryAnswers in allAnswers.Values)
        {
            foreach (var answer in categoryAnswers)
            {
                if (!string.IsNullOrWhiteSpace(answer.answer))
                {
                    existingWords.Add(answer.answer.Trim().ToLower());
                }
            }
        }
        
        char selectedLetter = AlphabetManager.GetSelectedLetter();
        
        Debug.Log($"<color=cyan>🤖 Generating answers for {activeBots.Count} AI bots starting with '{selectedLetter}'</color>");
        Debug.Log($"<color=cyan>🤖 Excluding {existingWords.Count} existing words from player</color>");
        
        foreach (var bot in activeBots)
        {
            Debug.Log($"<color=cyan>🤖 Generating answers for {bot.botName} ({bot.personality}, Difficulty {bot.difficultyLevel})</color>");
            
            int answersGenerated = 0;
            
            foreach (Category category in activeCategories)
            {
                float answerChance = GetAnswerChance(bot);
                
                if (Random.value <= answerChance)
                {
                    string word = WordDatabase.Instance.GetRandomWordStartingWith(
                        category, 
                        selectedLetter, 
                        existingWords
                    );
                    
                    if (word != null)
                    {
                        PlayerAnswer botAnswer = new PlayerAnswer(bot.botName, category, word);
                        
                        if (!allAnswers.ContainsKey(category))
                        {
                            allAnswers[category] = new List<PlayerAnswer>();
                        }
                        
                        allAnswers[category].Add(botAnswer);
                        existingWords.Add(word.ToLower());
                        answersGenerated++;
                        
                        Debug.Log($"<color=lime>🤖 {bot.botName} answered '{word}' for {category}</color>");
                    }
                    else
                    {
                        Debug.LogWarning($"<color=yellow>🤖 {bot.botName} couldn't find unique word for {category}</color>");
                    }
                }
                else
                {
                    Debug.Log($"<color=yellow>🤖 {bot.botName} skipped {category} (personality-based behavior)</color>");
                }
            }
            
            Debug.Log($"<color=lime>✓ {bot.botName} completed {answersGenerated}/{activeCategories.Count} categories</color>");
        }
    }
    
    private float GetAnswerChance(AIPlayerProfile bot)
    {
        float baseChance = bot.personality switch
        {
            AIPersonality.Fast => 0.7f,
            AIPersonality.Accurate => 0.85f,
            AIPersonality.Creative => 0.75f,
            AIPersonality.Balanced => 0.8f,
            _ => 0.75f
        };
        
        float difficultyBonus = bot.difficultyLevel * 0.04f;
        
        float variation = Random.Range(-0.1f, 0.1f);
        
        return Mathf.Clamp01(baseChance + difficultyBonus + variation);
    }
}
