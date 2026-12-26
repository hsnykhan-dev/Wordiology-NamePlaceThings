using System;
using System.Collections.Generic;

[Serializable]
public class MatchHistoryEntry
{
    public string matchId;
    public long timestamp;
    public MatchResult result;
    public int totalXP;
    public int baseXP;
    public int bonusXP;
    public int playerCount;
    public GameDifficulty difficulty;
    public string opponentId;
    public string opponentUsername;
    public List<OpponentData> opponents;
    public bool isAIMatch;
    
    public MatchHistoryEntry()
    {
        opponents = new List<OpponentData>();
    }
}

[Serializable]
public class OpponentData
{
    public string userId;
    public string username;
    public string profilePictureUrl;
    public string avatarName;
}
