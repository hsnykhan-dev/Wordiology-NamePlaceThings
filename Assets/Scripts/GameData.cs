using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public enum Category
{
    Person,
    Place,
    Food,
    AnimalBirds,
    Entertainment,
    Brands,
    Sports,
    Things,
    
    Countries,
    Cities,
    Landmarks,
    
    Vegetables,
    Fruits,
    CuisineDishes,
    SweetBakery,
    
    Mammals,
    Birds,
    Insects,
    SeaCreatures,
    
    Movies,
    TVShows,
    
    ClothingBrand,
    ShoesBrand,
    AutomobileBrand,
    PerfumeBrand,
    
    IndoorSports,
    OutdoorSports,
    VideoGames,
    
    HouseholdItems,
    Electronics,
    Tools,

    CommonName,
    Authors,
    HistoricalFigures,
    Actors,
    Reptiles,
    WatchesBrand,
    ElectronicsBrand
}

[Serializable]
public enum AnswerType
{
    Unique,
    Shared,
    Invalid
}

[Serializable]
public class PlayerAnswer
{
    public string playerName;
    public Category category;
    public string answer;
    public AnswerType answerType;
    public int score;

    public PlayerAnswer(string playerName, Category category, string answer)
    {
        this.playerName = playerName;
        this.category = category;
        this.answer = answer;
        this.answerType = AnswerType.Invalid;
        this.score = 0;
    }
}

[Serializable]
public class RoundData
{
    public int roundNumber;
    public Dictionary<Category, List<PlayerAnswer>> allAnswers;
    public Dictionary<string, int> playerScores;
    public HashSet<string> playersWithDoubleScore;

    public RoundData(int roundNumber)
    {
        this.roundNumber = roundNumber;
        this.allAnswers = new Dictionary<Category, List<PlayerAnswer>>();
        this.playerScores = new Dictionary<string, int>();
        this.playersWithDoubleScore = new HashSet<string>();
    }

    /// <summary>
    /// The exact name string used to store local player answers. Set by RoundManager
    /// and used as the single source of truth for score attribution in ResultScreenManager.
    /// </summary>
    public string localPlayerName;

    public void AddAnswer(PlayerAnswer answer)
    {
        if (!allAnswers.ContainsKey(answer.category))
        {
            allAnswers[answer.category] = new List<PlayerAnswer>();
        }
        allAnswers[answer.category].Add(answer);
    }
    
    public void MarkPlayerUsedDoubleScore(string playerName)
    {
        if (playersWithDoubleScore == null)
        {
            playersWithDoubleScore = new HashSet<string>();
        }
        playersWithDoubleScore.Add(playerName);
        Debug.Log($"<color=lime>✓ Marked {playerName} as using Double Score</color>");
    }
    
    public bool DidPlayerUseDoubleScore(string playerName)
    {
        if (playersWithDoubleScore == null)
        {
            return false;
        }
        return playersWithDoubleScore.Contains(playerName);
    }
}

[Serializable]
public class GameData
{
    public List<RoundData> rounds;
    public Dictionary<string, int> finalScores;

    public GameData()
    {
        rounds = new List<RoundData>();
        finalScores = new Dictionary<string, int>();
    }
}
