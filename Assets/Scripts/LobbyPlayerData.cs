using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[Serializable]
public class LobbyPlayerData
{
    public string playerId;
    public string username;
    public string displayId;
    public string photoUrl;
    public string avatarName;
    public string rank;
    public int rankTier;
    public int playerSlotIndex;
    public bool isReady;
    public bool isHost;
    public long joinedTimestamp;
    
    public LobbyPlayerData()
    {
        joinedTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        isReady = false;
    }
    
    public Dictionary<string, object> ToDictionary()
    {
        return new Dictionary<string, object>
        {
            { "playerId", playerId },
            { "username", username },
            { "displayId", displayId },
            { "photoUrl", photoUrl ?? "" },
            { "avatarName", avatarName ?? "DefaultAvatar" },
            { "rank", rank },
            { "rankTier", rankTier },
            { "playerSlotIndex", playerSlotIndex },
            { "isReady", isReady },
            { "isHost", isHost },
            { "joinedTimestamp", joinedTimestamp }
        };
    }
}

[Serializable]
public class MultiPlayerInvite
{
    public string inviteId;
    public string matchId;
    public string hostId;
    public string hostUsername;
    public string hostDisplayId;
    public string hostPhotoUrl;
    public string hostAvatarName;
    public string hostRank;
    public int hostRankTier;
    public string difficulty;
    public int playerCount;
    public List<string> invitedPlayerIds;
    public List<string> acceptedPlayerIds;
    public MultiPlayerInviteStatus status;
    public long timestamp;
    public long expiresAt;
    
    public MultiPlayerInvite()
    {
        inviteId = Guid.NewGuid().ToString();
        matchId = "Friend_" + Guid.NewGuid().ToString().Substring(0, 8);
        timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        expiresAt = timestamp + 300;
        invitedPlayerIds = new List<string>();
        acceptedPlayerIds = new List<string>();
        status = MultiPlayerInviteStatus.Waiting;
    }
    
    public bool IsComplete()
    {
        return acceptedPlayerIds.Count == (playerCount - 1);
    }
    
    public int GetRemainingSlots()
    {
        return (playerCount - 1) - acceptedPlayerIds.Count;
    }
    
    public Dictionary<string, object> ToDictionary()
    {
        return new Dictionary<string, object>
        {
            { "inviteId", inviteId },
            { "matchId", matchId },
            { "hostId", hostId },
            { "hostUsername", hostUsername },
            { "hostDisplayId", hostDisplayId },
            { "hostPhotoUrl", hostPhotoUrl ?? "" },
            { "hostAvatarName", hostAvatarName ?? "DefaultAvatar" },
            { "hostRank", hostRank },
            { "hostRankTier", hostRankTier },
            { "difficulty", difficulty },
            { "playerCount", playerCount },
            { "invitedPlayerIds", string.Join(",", invitedPlayerIds) },
            { "acceptedPlayerIds", string.Join(",", acceptedPlayerIds) },
            { "status", status.ToString().ToLower() },
            { "timestamp", timestamp },
            { "expiresAt", expiresAt }
        };
    }
}

public enum MultiPlayerInviteStatus
{
    Waiting,
    Ready,
    Starting,
    Cancelled,
    Expired
}

[Serializable]
public class PlayerSlotInfo
{
    public int slotIndex;
    public string playerId;
    public string username;
    public string displayId;
    public string photoUrl;
    public string avatarName;
    public string rank;
    public int rankTier;
    public PlayerSlotStatus status;
    
    public PlayerSlotInfo(int index)
    {
        slotIndex = index;
        status = PlayerSlotStatus.Empty;
    }
    
    public void SetPlayer(UserPublicProfile profile)
    {
        playerId = profile.userId;
        username = profile.username;
        displayId = profile.displayId;
        photoUrl = profile.photoUrl;
        avatarName = profile.avatarName;
        rank = profile.rank;
        rankTier = profile.rankTier;
        status = PlayerSlotStatus.Filled;
    }
    
    public void Clear()
    {
        playerId = null;
        username = null;
        displayId = null;
        photoUrl = null;
        avatarName = null;
        rank = null;
        rankTier = 0;
        status = PlayerSlotStatus.Empty;
    }
}

public enum PlayerSlotStatus
{
    Empty,
    Invited,
    Filled
}

[Serializable]
public class AIPlayerProfile
{
    public string botId;
    public string botName;
    public string avatarPath;
    public AIPersonality personality;
    public int difficultyLevel;
    
    public AIPlayerProfile(string name, string avatar, AIPersonality aiPersonality)
    {
        botId = "BOT_" + Guid.NewGuid().ToString().Substring(0, 8);
        botName = name;
        avatarPath = avatar;
        personality = aiPersonality;
    }
}

public enum AIPersonality
{
    Fast,
    Accurate,
    Creative,
    Balanced
}

[Serializable]
public class FourPlayerMatchResult
{
    public List<PlayerMatchScore> playerScores;
    public List<string> winnerIds;
    public bool isDraw;
    public bool allLose;
    public int highestScore;
    
    public FourPlayerMatchResult()
    {
        playerScores = new List<PlayerMatchScore>();
        winnerIds = new List<string>();
    }
    
    public void DetermineWinners()
    {
        if (playerScores == null || playerScores.Count == 0)
            return;
        
        highestScore = playerScores.Max(p => p.totalScore);
        
        if (highestScore == 0)
        {
            allLose = true;
            isDraw = false;
            winnerIds.Clear();
            return;
        }
        
        winnerIds = playerScores
            .Where(p => p.totalScore == highestScore)
            .Select(p => p.playerId)
            .ToList();
        
        bool allSameScore = playerScores.All(p => p.totalScore == highestScore);
        
        if (allSameScore)
        {
            isDraw = true;
            allLose = false;
        }
        else
        {
            isDraw = false;
            allLose = false;
        }
    }
    
    public bool IsWinner(string playerId)
    {
        return winnerIds.Contains(playerId);
    }
}

[Serializable]
public class PlayerMatchScore
{
    public string playerId;
    public string username;
    public string avatarName;
    public int totalScore;
    public Dictionary<string, int> categoryScores;
    public Dictionary<string, string> categoryAnswers;
    
    public PlayerMatchScore()
    {
        categoryScores = new Dictionary<string, int>();
        categoryAnswers = new Dictionary<string, string>();
    }
}
