using System.Collections.Generic;
using UnityEngine;
using System.Linq;

public class AIBotManager : MonoBehaviour
{
    public static AIBotManager Instance { get; private set; }
    
    [Header("Bot Names")]
    [SerializeField] private List<string> botNames = new List<string>
    {
        "QuickBot", "ThinkBot", "SmartBot", "FastBot", "CleverBot", 
        "BrainyBot", "SwiftBot", "WiseBot", "SharpBot", "GeniusBot"
    };
    
    [Header("Bot Avatars")]
    [SerializeField] private List<string> botAvatarPaths = new List<string>
    {
        "Avatars/Bot1", "Avatars/Bot2", "Avatars/Bot3", "Avatars/Bot4",
        "Avatars/Bot5", "Avatars/Bot6", "Avatars/Bot7", "Avatars/Bot8"
    };
    
    private List<AIPlayerProfile> activeBots = new List<AIPlayerProfile>();
    private System.Random random = new System.Random();
    
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }
    
    public List<AIPlayerProfile> CreateBots(int count, int difficultyLevel = 1)
    {
        activeBots.Clear();
        
        List<string> availableAvatars = new List<string>(botAvatarPaths);
        
        for (int i = 0; i < count && i < 3; i++)
        {
            string botName = $"AI Bot {i + 1}";
            string avatarPath = GetRandomAndRemove(availableAvatars);
            AIPersonality personality = GetRandomPersonality();
            
            AIPlayerProfile bot = new AIPlayerProfile(botName, avatarPath, personality)
            {
                difficultyLevel = difficultyLevel
            };
            
            activeBots.Add(bot);
            
            Debug.Log($"<color=cyan>Created AI Bot: {botName} ({personality})</color>");
        }
        
        return activeBots;
    }
    
    public List<AIPlayerProfile> GetActiveBots()
    {
        return activeBots;
    }
    
    public void ClearBots()
    {
        activeBots.Clear();
    }
    
    private string GetRandomAndRemove(List<string> list)
    {
        if (list.Count == 0)
            return "DefaultBot";
        
        int index = random.Next(list.Count);
        string item = list[index];
        list.RemoveAt(index);
        return item;
    }
    
    private AIPersonality GetRandomPersonality()
    {
        int value = random.Next(4);
        return (AIPersonality)value;
    }
    
    public Dictionary<string, string> SimulateBotAnswers(string category, AIPersonality personality, int difficultyLevel)
    {
        Dictionary<string, string> answers = new Dictionary<string, string>();
        
        // Simulate bot behavior based on personality
        float answerChance = GetAnswerChance(personality, difficultyLevel);
        float delay = GetTypingDelay(personality);
        
        // This would integrate with your word database
        // For now, return empty - you'll implement actual bot logic
        
        return answers;
    }
    
    private float GetAnswerChance(AIPersonality personality, int difficultyLevel)
    {
        switch (personality)
        {
            case AIPersonality.Fast:
                return 0.7f + (difficultyLevel * 0.05f);
            case AIPersonality.Accurate:
                return 0.85f + (difficultyLevel * 0.03f);
            case AIPersonality.Creative:
                return 0.75f + (difficultyLevel * 0.04f);
            case AIPersonality.Balanced:
                return 0.8f + (difficultyLevel * 0.04f);
            default:
                return 0.75f;
        }
    }
    
    private float GetTypingDelay(AIPersonality personality)
    {
        switch (personality)
        {
            case AIPersonality.Fast:
                return Random.Range(1f, 3f);
            case AIPersonality.Accurate:
                return Random.Range(5f, 8f);
            case AIPersonality.Creative:
                return Random.Range(3f, 6f);
            case AIPersonality.Balanced:
                return Random.Range(2f, 5f);
            default:
                return 3f;
        }
    }
}
