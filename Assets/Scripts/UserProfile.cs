using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class UserProfile
{
    public string userId;
    public string username;
    public string email;
    public string photoUrl;
    public string displayId;
    public string countryCode;
    public long createdAt;
    public string roomName;
    
    public Dictionary<string, object> ToDictionary()
    {
        return new Dictionary<string, object>
        {
            { "userId", userId },
            { "username", username },
            { "email", email ?? "" },
            { "photoUrl", photoUrl ?? "" },
            { "displayId", displayId },
            { "countryCode", countryCode },
            { "createdAt", createdAt }
        };
    }
}

[Serializable]
public class UserStats
{
    public int level;
    public int currentXP;
    public int xpForNextLevel;
    public string rank;
    public int rankTier;
    public int totalWins;
    public int totalLosses;
    public int totalMatches;
    public float winRate;
    
    public Dictionary<string, object> ToDictionary()
    {
        return new Dictionary<string, object>
        {
            { "level", level },
            { "currentXP", currentXP },
            { "xpForNextLevel", xpForNextLevel },
            { "rank", rank },
            { "rankTier", rankTier },
            { "totalWins", totalWins },
            { "totalLosses", totalLosses },
            { "totalMatches", totalMatches },
            { "winRate", winRate }
        };
    }
}

[Serializable]
public class UserCurrency
{
    public int coins;
    public int energyPoints;
    public long lastEnergyRegenTime;
    public int freezeTimePowerups;
    public int skipQuestionPowerups;
    public int doublePointsPowerups;
    
    public Dictionary<string, object> ToDictionary()
    {
        return new Dictionary<string, object>
        {
            { "coins", coins },
            { "energyPoints", energyPoints },
            { "lastEnergyRegenTime", lastEnergyRegenTime },
            { "freezeTimePowerups", freezeTimePowerups },
            { "skipQuestionPowerups", skipQuestionPowerups },
            { "doublePointsPowerups", doublePointsPowerups }
        };
    }
}

[Serializable]
public class UserPresence
{
    public bool isOnline;
    public long lastSeenTimestamp;
    public string currentActivity;
    
    public Dictionary<string, object> ToDictionary()
    {
        return new Dictionary<string, object>
        {
            { "isOnline", isOnline },
            { "lastSeenTimestamp", lastSeenTimestamp },
            { "currentActivity", currentActivity ?? "In Menu" }
        };
    }
}

[Serializable]
public class UserPublicProfile
{
    public string userId;
    public string username;
    public string displayId;
    public string photoUrl;
    public string avatarName;
    public string rank;
    public int rankTier;
    public int level;
    public bool isOnline;
    public long lastSeenTimestamp;
    
    public Dictionary<string, object> ToDictionary()
    {
        return new Dictionary<string, object>
        {
            { "userId", userId },
            { "username", username },
            { "displayId", displayId },
            { "photoUrl", photoUrl ?? "" },
            { "avatarName", avatarName ?? "DefaultAvatar" },
            { "rank", rank },
            { "rankTier", rankTier },
            { "level", level },
            { "isOnline", isOnline },
            { "lastSeenTimestamp", lastSeenTimestamp }
        };
    }
}

[Serializable]
public class FriendRequest
{
    public string requestId;
    public string senderId;
    public string senderUsername;
    public string senderDisplayId;
    public string senderPhotoUrl;
    public string senderAvatarName;
    public string senderRank;
    public int senderRankTier;
    public string receiverId;
    public string receiverUsername;
    public FriendRequestStatus status;
    public long timestamp;
    public long expiresAt;
    
    public FriendRequest()
    {
        requestId = Guid.NewGuid().ToString();
        timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        expiresAt = timestamp + 604800;
        status = FriendRequestStatus.Pending;
    }
    
    public Dictionary<string, object> ToDictionary()
    {
        return new Dictionary<string, object>
        {
            { "requestId", requestId },
            { "senderId", senderId },
            { "senderUsername", senderUsername },
            { "senderDisplayId", senderDisplayId },
            { "senderPhotoUrl", senderPhotoUrl ?? "" },
            { "senderAvatarName", senderAvatarName ?? "DefaultAvatar" },
            { "senderRank", senderRank },
            { "senderRankTier", senderRankTier },
            { "receiverId", receiverId },
            { "receiverUsername", receiverUsername },
            { "status", status.ToString().ToLower() },
            { "timestamp", timestamp },
            { "expiresAt", expiresAt }
        };
    }
}

public enum FriendRequestStatus
{
    Pending,
    Accepted,
    Rejected,
    Cancelled,
    Expired
}

[Serializable]
public class GameInvite
{
    public string inviteId;
    public string senderId;
    public string senderUsername;
    public string senderDisplayId;
    public string senderPhotoUrl;
    public string senderRank;
    public int senderRankTier;
    public string receiverId;
    public string receiverUsername;
    public string roomName;
    public string difficulty;
    public int playerCount;
    public bool bestOfThree;
    public string matchId;
    public GameInviteStatus status;
    public long timestamp;
    public long expiresAt;

    public string receiverAvatarName;          // Avatar name of the receiver (populated on accept)

    public List<string> receiverIds;           // NEW: For 4-player support
    public List<string> receiverUsernames;     // NEW: For 4-player support  
    public List<string> acceptedPlayerIds;     // NEW: Track who accepted
    public bool isMultiPlayerInvite;           // NEW: Flag for 4-player invites
    
    public GameInvite()
    {
        inviteId = Guid.NewGuid().ToString();
        timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        expiresAt = timestamp + 300;
        status = GameInviteStatus.Pending;
        receiverIds = new List<string>();
        receiverUsernames = new List<string>();
        acceptedPlayerIds = new List<string>();
        isMultiPlayerInvite = false;
    }
    
    public Dictionary<string, object> ToDictionary()
    {
        return new Dictionary<string, object>
        {
            { "inviteId", inviteId },
            { "senderId", senderId },
            { "senderUsername", senderUsername },
            { "senderDisplayId", senderDisplayId },
            { "senderPhotoUrl", senderPhotoUrl ?? "" },
            { "senderRank", senderRank },
            { "senderRankTier", senderRankTier },
            { "receiverId", receiverId },
            { "receiverUsername", receiverUsername },
            { "roomName", roomName ?? "" },
            { "difficulty", difficulty },
            { "playerCount", playerCount },
            { "matchId", matchId ?? "" },
            { "status", status.ToString().ToLower() },
            { "timestamp", timestamp },
            { "expiresAt", expiresAt }
        };
    }
}


public enum GameInviteStatus
{
    Pending,
    Accepted,
    Rejected,
    Cancelled,
    Expired
}

[Serializable]
public class WorldChallenge
{
    public string challengeId;
    public string challengerId;
    public string challengerUsername;
    public string challengerDisplayId;
    public string challengerPhotoUrl;
    public string challengerRank;
    public int challengerRankTier;
    public string difficulty;
    public int playerCount;
    public bool bestOfThree;
    public string matchId;
    public string acceptedBy;
    public WorldChallengeStatus status;
    public long timestamp;
    public long expiresAt;
    
    public WorldChallenge()
    {
        challengeId = Guid.NewGuid().ToString();
        timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        expiresAt = timestamp + 300;
        status = WorldChallengeStatus.Pending;
    }
    
    public Dictionary<string, object> ToDictionary()
    {
        return new Dictionary<string, object>
        {
            { "challengeId", challengeId },
            { "challengerId", challengerId },
            { "challengerUsername", challengerUsername },
            { "challengerDisplayId", challengerDisplayId },
            { "challengerPhotoUrl", challengerPhotoUrl ?? "" },
            { "challengerRank", challengerRank },
            { "challengerRankTier", challengerRankTier },
            { "difficulty", difficulty },
            { "playerCount", playerCount },
            { "matchId", matchId ?? "" },
            { "acceptedBy", acceptedBy ?? "" },
            { "status", status.ToString().ToLower() },
            { "timestamp", timestamp },
            { "expiresAt", expiresAt }
        };
    }
}

public enum WorldChallengeStatus
{
    Pending,
    Accepted,
    Rejected,
    Expired
}

public enum GameDifficulty
{
    Easy,
    Medium,
    Hard
}

public enum OpponentType
{
    AI,
    Friend,
    World
}

[Serializable]
public class PlayerStats
{
    public int level;
    public int currentXP;
    public int xpForNextLevel;
    public string rank;
    public int rankTier;
    public int totalWins;
    public int totalLosses;
    public int totalMatches;
    public float winRate;
    
    public PlayerStats()
    {
        level = 1;
        currentXP = 0;
        xpForNextLevel = 100;
        rank = "Unranked";
        rankTier = 0;
        totalWins = 0;
        totalLosses = 0;
        totalMatches = 0;
        winRate = 0f;
    }
}

[Serializable]
public class FriendData
{
    public string playFabId;
    public string username;
    public string displayId;
    public string avatarName;
    public int level;
    public string rank;
    public int rankTier;
    public bool isOnline;
    public long friendedAt;
    public long lastSeenTimestamp;
    public int totalXP;   // Used for Friends leaderboard ranking
}

[Serializable]
public class PublicPlayerProfile
{
    public string playFabId;
    public string username;
    public string displayId;
    public string photoUrl;
    public string rank;
    public int rankTier;
    public int level;
    public bool isOnline;
    public long lastSeenTimestamp;
}

/// <summary>A single row of data used by the leaderboard UI.</summary>
[Serializable]
public class LeaderboardEntry
{
    public string playFabId;
    public string username;
    public string avatarName;
    public int rank;        // 1-based display rank (ties share the same number)
    public int totalXP;
    public bool isLocalPlayer;
}
