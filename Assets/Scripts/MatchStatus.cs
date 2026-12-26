using System;
using System.Collections.Generic;
using System.Linq;

public enum MatchStatus
{
    Waiting,
    WaitingForPlayers,
    InProgress,
    Completed,
    Cancelled
}


[Serializable]
public class MatchData
{
    public string matchId;
    public string player1Id;
    public string player2Id;
    public string difficulty;
    public int playerCount;
    public char selectedLetter;
    public List<string> selectedCategories;
    public MatchStatus status;
    public int currentRound;
    public long createdAt;
    public long startedAt;
    public long completedAt;
    public long roundStartTime;
    
    public MatchData()
    {
        matchId = Guid.NewGuid().ToString();
        createdAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        status = MatchStatus.WaitingForPlayers;
        currentRound = 1;
        selectedCategories = new List<string>();
        roundStartTime = 0;
    }
    
    public Dictionary<string, object> ToDictionary()
    {
        return new Dictionary<string, object>
        {
            { "matchId", matchId ?? "" },
            { "player1Id", player1Id ?? "" },
            { "player2Id", player2Id ?? "" },
            { "difficulty", difficulty ?? "Easy" },
            { "playerCount", playerCount },
            { "selectedLetter", selectedLetter == '\0' ? "" : selectedLetter.ToString() },
            { "selectedCategories", selectedCategories != null ? selectedCategories.ToArray() : new string[0] },
            { "status", status.ToString() },
            { "currentRound", currentRound },
            { "createdAt", createdAt },
            { "startedAt", startedAt },
            { "completedAt", completedAt },
            { "roundStartTime", roundStartTime }
        };
    }
}

[Serializable]
public class PlayerMatchAnswers
{
    public string playerId;
    public string matchId;
    public int round;
    public Dictionary<string, string> answers;
    public long submittedAt;
    
    public PlayerMatchAnswers()
    {
        answers = new Dictionary<string, string>();
        submittedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }
    
    public Dictionary<string, object> ToDictionary()
    {
        Dictionary<string, object> answersDict = new Dictionary<string, object>();
        foreach (var kvp in answers)
        {
            answersDict[kvp.Key] = kvp.Value;
        }
        
        return new Dictionary<string, object>
        {
            { "playerId", playerId },
            { "matchId", matchId },
            { "round", round },
            { "answers", answersDict },
            { "submittedAt", submittedAt }
        };
    }
}
