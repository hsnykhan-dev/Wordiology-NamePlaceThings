using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;

[Serializable]
public class PendingMatch
{
    public string timestamp;
    public int earnedXP;
    public MatchResult matchResult;
    public GameDifficulty difficulty;
    public int playerCount;
    
    public PendingMatch(int xp, MatchResult result, GameDifficulty diff, int players)
    {
        timestamp = DateTime.UtcNow.ToString("o");
        earnedXP = xp;
        matchResult = result;
        difficulty = diff;
        playerCount = players;
    }
    
    public DateTime GetTimestamp()
    {
        return DateTime.Parse(timestamp);
    }
}

[Serializable]
public class OfflineXPCache
{
    public List<PendingMatch> pendingMatches = new List<PendingMatch>();
    public int localTotalXP;
    public int localWinStreak;
    public string localLastWinDate;
}

[Serializable]
public class XPGainResult
{
    public int earnedXP;
    public int oldXP;
    public int newXP;
    public RankInfo oldRank;
    public RankInfo newRank;
    public bool isRankUp;
    public bool isTierUp;
    public bool isFirstWin;
    public int winStreakBonus;
    public int currentWinStreak;
}

public class XPManager : MonoBehaviour
{
    public static XPManager Instance { get; private set; }
    
    public event Action<XPGainResult> OnXPGained;
    public event Action<RankInfo> OnRankUpdated;
    public event Action OnXPSynced;
    
    private XPGainResult lastXPResult;
    public XPGainResult LastXPResult => lastXPResult;
    
    private const string LOCAL_XP_KEY = "LocalTotalXP";
    private const string WIN_STREAK_KEY = "WinStreak";
    private const string LAST_WIN_DATE_KEY = "LastWinDate";
    private const string OFFLINE_CACHE_KEY = "OfflineXPCache";
    
    private const string PLAYFAB_XP_KEY = "TotalXP";
    private const string PLAYFAB_STREAK_KEY = "WinStreak";
    private const string PLAYFAB_LAST_WIN_KEY = "LastWinDate";
    
    private const int BASE_XP_WIN = 30;
    private const int BASE_XP_DRAW = 15;
    private const int BASE_XP_LOSE = 5;
    
    private const float DIFFICULTY_EASY = 1.0f;
    private const float DIFFICULTY_MEDIUM = 1.5f;
    private const float DIFFICULTY_HARD = 2.0f;
    
    private const float PLAYER_COUNT_AI = 1.0f;
    private const float PLAYER_COUNT_2P = 1.4f;
    private const float PLAYER_COUNT_4P = 1.8f;
    
    private const int BONUS_FIRST_WIN = 50;
    private const int BONUS_STREAK_3 = 30;
    private const int BONUS_STREAK_5 = 60;
    private const int BONUS_STREAK_10 = 100;
    
    private const int MAX_XP_PER_MATCH = 500;
    private const int MAX_OFFLINE_DAYS = 7;
    
    private int currentTotalXP;
    private int currentWinStreak;
    private string lastWinDate;
    
    private OfflineXPCache offlineCache;
    private bool isSyncing;
    
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        Instance = this;
        DontDestroyOnLoad(gameObject);
        
        LoadLocalData();
        Debug.Log("<color=cyan>✓ XPManager initialized</color>");
    }
    
    private void Start()
    {
        if (PlayFabAuthManager.Instance != null)
        {
            PlayFabAuthManager.Instance.OnLoginSuccess += OnPlayFabLoginSuccess;
        }
        
        StartCoroutine(TrySyncOnStart());
    }
    
    private void OnDestroy()
    {
        if (PlayFabAuthManager.Instance != null)
        {
            PlayFabAuthManager.Instance.OnLoginSuccess -= OnPlayFabLoginSuccess;
        }
    }
    
    private void LoadLocalData()
    {
        currentTotalXP = PlayerPrefs.GetInt(LOCAL_XP_KEY, 0);
        currentWinStreak = PlayerPrefs.GetInt(WIN_STREAK_KEY, 0);
        lastWinDate = PlayerPrefs.GetString(LAST_WIN_DATE_KEY, "");
        
        string cacheJson = PlayerPrefs.GetString(OFFLINE_CACHE_KEY, "");
        if (!string.IsNullOrEmpty(cacheJson))
        {
            offlineCache = JsonUtility.FromJson<OfflineXPCache>(cacheJson);
        }
        else
        {
            offlineCache = new OfflineXPCache();
        }
        
        Debug.Log($"<color=yellow>📂 Loaded local XP: {currentTotalXP}, Streak: {currentWinStreak}</color>");
    }
    
    private void SaveLocalData()
    {
        PlayerPrefs.SetInt(LOCAL_XP_KEY, currentTotalXP);
        PlayerPrefs.SetInt(WIN_STREAK_KEY, currentWinStreak);
        PlayerPrefs.SetString(LAST_WIN_DATE_KEY, lastWinDate);
        
        string cacheJson = JsonUtility.ToJson(offlineCache);
        PlayerPrefs.SetString(OFFLINE_CACHE_KEY, cacheJson);
        PlayerPrefs.Save();
    }
    
    private IEnumerator TrySyncOnStart()
    {
        yield return new WaitForSeconds(2f);
        
        if (IsOnline())
        {
            yield return StartCoroutine(SyncOfflineXP());
        }
    }
    
    private void OnPlayFabLoginSuccess()
    {
        if (!isSyncing && HasPendingXP())
        {
            StartCoroutine(SyncOfflineXP());
        }
        else if (!isSyncing)
        {
            StartCoroutine(LoadXPFromPlayFab());
        }
    }
    
    public int CalculateXP(MatchResult result, GameDifficulty difficulty, int playerCount, out int bonusXP, out bool isFirstWin)
    {
        int baseXP = result switch
        {
            MatchResult.Win => BASE_XP_WIN,
            MatchResult.Draw => BASE_XP_DRAW,
            MatchResult.Lose => BASE_XP_LOSE,
            _ => 0
        };
        
        float difficultyMultiplier = difficulty switch
        {
            GameDifficulty.Easy => DIFFICULTY_EASY,
            GameDifficulty.Medium => DIFFICULTY_MEDIUM,
            GameDifficulty.Hard => DIFFICULTY_HARD,
            _ => 1.0f
        };
        
        float playerMultiplier = playerCount switch
        {
            1 => PLAYER_COUNT_AI,
            2 => PLAYER_COUNT_2P,
            4 => PLAYER_COUNT_4P,
            _ => 1.0f
        };
        
        int calculatedXP = Mathf.RoundToInt(baseXP * difficultyMultiplier * playerMultiplier);
        
        bonusXP = 0;
        isFirstWin = false;
        
        if (result == MatchResult.Win)
        {
            isFirstWin = IsFirstWinToday();
            if (isFirstWin)
            {
                bonusXP += BONUS_FIRST_WIN;
            }
            
            int newStreak = currentWinStreak + 1;
            
            if (newStreak == 10)
            {
                bonusXP += BONUS_STREAK_10;
            }
            else if (newStreak == 5)
            {
                bonusXP += BONUS_STREAK_5;
            }
            else if (newStreak == 3)
            {
                bonusXP += BONUS_STREAK_3;
            }
        }
        
        return calculatedXP + bonusXP;
    }
    
    public void AwardXP(MatchResult result, GameDifficulty difficulty, int playerCount)
    {
        CheckAndResetDailyStreak();
        
        int bonusXP;
        bool isFirstWin;
        int earnedXP = CalculateXP(result, difficulty, playerCount, out bonusXP, out isFirstWin);
        
        int oldXP = currentTotalXP;
        RankInfo oldRank = RankSystem.GetRankFromXP(oldXP);
        
        currentTotalXP += earnedXP;
        
        if (result == MatchResult.Win)
        {
            currentWinStreak++;
            lastWinDate = DateTime.UtcNow.ToString("yyyy-MM-dd");
        }
        else if (result == MatchResult.Lose)
        {
            currentWinStreak = 0;
            Debug.Log("<color=yellow>💔 Win streak reset due to loss</color>");
        }
        
        SaveLocalData();
        
        RankInfo newRank = RankSystem.GetRankFromXP(currentTotalXP);
        
        XPGainResult gainResult = new XPGainResult
        {
            earnedXP = earnedXP,
            oldXP = oldXP,
            newXP = currentTotalXP,
            oldRank = oldRank,
            newRank = newRank,
            isRankUp = RankSystem.IsRankUp(oldXP, currentTotalXP),
            isTierUp = RankSystem.IsTierUp(oldXP, currentTotalXP),
            isFirstWin = isFirstWin,
            winStreakBonus = bonusXP,
            currentWinStreak = currentWinStreak
        };
        
        lastXPResult = gainResult;
        OnXPGained?.Invoke(gainResult);
        OnRankUpdated?.Invoke(newRank);
        Debug.Log($"<color=lime>🎁 XP Awarded & Stored: +{gainResult.earnedXP} XP</color>");
        
        if (IsOnline())
        {
            StartCoroutine(SaveXPToPlayFab(earnedXP));
        }
        else
        {
            AddToPendingQueue(earnedXP, result, difficulty, playerCount);
            Debug.Log($"<color=yellow>⚠️ Offline mode: {earnedXP} XP queued for sync</color>");
        }
        
        Debug.Log($"<color=lime>💎 +{earnedXP} XP earned! Total: {currentTotalXP} | {newRank.GetFullRankName()}</color>");
    }
    
    private bool IsFirstWinToday()
    {
        if (string.IsNullOrEmpty(lastWinDate))
        {
            return true;
        }
        
        string today = DateTime.UtcNow.ToString("yyyy-MM-dd");
        return lastWinDate != today;
    }
    
    private void CheckAndResetDailyStreak()
    {
        if (string.IsNullOrEmpty(lastWinDate))
        {
            return;
        }
        
        string today = DateTime.UtcNow.ToString("yyyy-MM-dd");
        
        if (lastWinDate != today && currentWinStreak > 0)
        {
            int oldStreak = currentWinStreak;
            currentWinStreak = 0;
            SaveLocalData();
            Debug.Log($"<color=yellow>📅 New day detected! Win streak reset from {oldStreak} to 0</color>");
        }
    }
    
    private void AddToPendingQueue(int earnedXP, MatchResult result, GameDifficulty difficulty, int playerCount)
    {
        PendingMatch pending = new PendingMatch(earnedXP, result, difficulty, playerCount);
        offlineCache.pendingMatches.Add(pending);
        offlineCache.localTotalXP = currentTotalXP;
        offlineCache.localWinStreak = currentWinStreak;
        offlineCache.localLastWinDate = lastWinDate;
        SaveLocalData();
    }
    
    private bool HasPendingXP()
    {
        return offlineCache != null && offlineCache.pendingMatches.Count > 0;
    }
    
    private IEnumerator SyncOfflineXP()
    {
        if (isSyncing || !HasPendingXP())
        {
            yield break;
        }
        
        isSyncing = true;
        Debug.Log("<color=cyan>📤 Syncing offline XP to PlayFab...</color>");
        
        yield return StartCoroutine(LoadXPFromPlayFab());
        
        int totalPendingXP = 0;
        int validMatches = 0;
        
        foreach (var match in offlineCache.pendingMatches)
        {
            if (ValidatePendingMatch(match))
            {
                totalPendingXP += match.earnedXP;
                validMatches++;
            }
            else
            {
                Debug.LogWarning($"<color=red>⚠️ Invalid pending match rejected: {match.earnedXP} XP</color>");
            }
        }
        
        if (validMatches > 0)
        {
            int newTotalXP = currentTotalXP + totalPendingXP;
            
            yield return StartCoroutine(SaveXPToPlayFab(totalPendingXP));
            
            offlineCache.pendingMatches.Clear();
            SaveLocalData();
            
            Debug.Log($"<color=lime>✅ Synced {validMatches} matches ({totalPendingXP} XP) to cloud. New total: {newTotalXP}</color>");
            
            OnXPSynced?.Invoke();
        }
        
        isSyncing = false;
    }
    
    private bool ValidatePendingMatch(PendingMatch match)
    {
        if (match.earnedXP > MAX_XP_PER_MATCH)
        {
            return false;
        }
        
        DateTime matchTime = match.GetTimestamp();
        if (DateTime.UtcNow - matchTime > TimeSpan.FromDays(MAX_OFFLINE_DAYS))
        {
            return false;
        }
        
        return true;
    }
    
    private IEnumerator LoadXPFromPlayFab()
    {
        bool completed = false;
        
        var request = new GetUserDataRequest();
        
        PlayFabClientAPI.GetUserData(request, result =>
        {
            if (result.Data != null)
            {
                if (result.Data.ContainsKey(PLAYFAB_XP_KEY))
                {
                    currentTotalXP = int.Parse(result.Data[PLAYFAB_XP_KEY].Value);
                }
                
                if (result.Data.ContainsKey(PLAYFAB_STREAK_KEY))
                {
                    currentWinStreak = int.Parse(result.Data[PLAYFAB_STREAK_KEY].Value);
                }
                
                if (result.Data.ContainsKey(PLAYFAB_LAST_WIN_KEY))
                {
                    lastWinDate = result.Data[PLAYFAB_LAST_WIN_KEY].Value;
                }
                
                SaveLocalData();
                
                RankInfo rank = RankSystem.GetRankFromXP(currentTotalXP);
                OnRankUpdated?.Invoke(rank);
                
                Debug.Log($"<color=lime>✅ Loaded XP from PlayFab: {currentTotalXP}</color>");

                // Mirror current XP into the Player Statistic so the global leaderboard
                // is always populated — even before the next match is played.
                if (currentTotalXP > 0)
                {
                    PlayFabClientAPI.UpdatePlayerStatistics(
                        new UpdatePlayerStatisticsRequest
                        {
                            Statistics = new List<StatisticUpdate>
                            {
                                new StatisticUpdate { StatisticName = "TotalXP", Value = currentTotalXP }
                            }
                        },
                        _ => Debug.Log($"<color=lime>✅ TotalXP statistic synced on login: {currentTotalXP}</color>"),
                        err => Debug.LogWarning($"<color=yellow>⚠️ TotalXP statistic sync failed: {err.ErrorMessage}</color>")
                    );
                }
            }
            
            completed = true;
        },
        error =>
        {
            Debug.LogError($"<color=red>❌ Failed to load XP from PlayFab: {error.ErrorMessage}</color>");
            completed = true;
        });
        
        yield return new WaitUntil(() => completed);
    }
    
    private IEnumerator SaveXPToPlayFab(int earnedXP)
    {
        bool completed = false;
        
        var data = new Dictionary<string, string>
        {
            { PLAYFAB_XP_KEY, currentTotalXP.ToString() },
            { PLAYFAB_STREAK_KEY, currentWinStreak.ToString() },
            { PLAYFAB_LAST_WIN_KEY, lastWinDate }
        };
        
        var request = new UpdateUserDataRequest
        {
            Data = data
        };
        
        PlayFabClientAPI.UpdateUserData(request, result =>
        {
            Debug.Log($"<color=lime>✅ Saved {earnedXP} XP to PlayFab. Total: {currentTotalXP}</color>");
            completed = true;
        },
        error =>
        {
            Debug.LogError($"<color=red>❌ Failed to save XP to PlayFab: {error.ErrorMessage}</color>");
            AddToPendingQueue(earnedXP, MatchResult.Win, GameDifficulty.Medium, 1);
            completed = true;
        });
        
        yield return new WaitUntil(() => completed);
        
        // Mirror TotalXP into a Player Statistic so PlayFab can serve a global leaderboard.
        // This fires independently — a failure here does not affect the user data save above.
        PlayFabClientAPI.UpdatePlayerStatistics(
            new UpdatePlayerStatisticsRequest
            {
                Statistics = new List<StatisticUpdate>
                {
                    new StatisticUpdate { StatisticName = "TotalXP", Value = currentTotalXP }
                }
            },
            _ => Debug.Log("<color=lime>✅ TotalXP statistic updated for leaderboard</color>"),
            err => Debug.LogWarning($"<color=yellow>⚠️ TotalXP statistic update failed: {err.ErrorMessage}</color>")
        );
    }
    
    private bool IsOnline()
    {
        return Application.internetReachability != NetworkReachability.NotReachable &&
               PlayFabAuthManager.Instance != null &&
               PlayFabAuthManager.Instance.IsAuthenticated;
    }
    
    public int GetCurrentXP()
    {
        return currentTotalXP;
    }
    
    public RankInfo GetCurrentRank()
    {
        return RankSystem.GetRankFromXP(currentTotalXP);
    }
    
    public int GetCurrentWinStreak()
    {
        return currentWinStreak;
    }
    
    public bool HasPendingOfflineXP()
    {
        return HasPendingXP();
    }
    
    public int GetPendingXPCount()
    {
        return offlineCache?.pendingMatches.Count ?? 0;
    }
}
