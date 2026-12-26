using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;
using System.Threading.Tasks;

public class MatchHistoryManager : MonoBehaviour
{
    public static MatchHistoryManager Instance { get; private set; }
    
    private const int MAX_HISTORY_ENTRIES = 50;
    private const string MATCH_HISTORY_KEY = "MatchHistory";
    
    private List<MatchHistoryEntry> matchHistory = new List<MatchHistoryEntry>();
    
    public event Action<List<MatchHistoryEntry>> OnMatchHistoryUpdated;
    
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
    
    public async Task LoadMatchHistory()
    {
        if (PlayFabAuthManager.Instance == null || !PlayFabAuthManager.Instance.IsAuthenticated)
        {
            Debug.LogWarning("Not authenticated. Cannot load match history.");
            return;
        }
        
        var tcs = new TaskCompletionSource<bool>();
        
        var request = new GetUserDataRequest();
        
        PlayFabClientAPI.GetUserData(request,
            result =>
            {
                if (result.Data.ContainsKey(MATCH_HISTORY_KEY))
                {
                    string json = result.Data[MATCH_HISTORY_KEY].Value;
                    try
                    {
                        matchHistory = JsonUtility.FromJson<MatchHistoryList>(json).entries;
                        Debug.Log($"<color=cyan>Loaded {matchHistory.Count} match history entries</color>");
                    }
                    catch (Exception e)
                    {
                        Debug.LogError($"Failed to parse match history: {e.Message}");
                        matchHistory = new List<MatchHistoryEntry>();
                    }
                }
                else
                {
                    matchHistory = new List<MatchHistoryEntry>();
                    Debug.Log("No match history found. Starting fresh.");
                }
                
                OnMatchHistoryUpdated?.Invoke(matchHistory);
                tcs.SetResult(true);
            },
            error =>
            {
                Debug.LogError($"Failed to load match history: {error.ErrorMessage}");
                matchHistory = new List<MatchHistoryEntry>();
                tcs.SetResult(false);
            });
        
        await tcs.Task;
    }
    
    public async Task SaveMatchHistory()
    {
        if (matchHistory.Count > MAX_HISTORY_ENTRIES)
        {
            matchHistory = matchHistory.Take(MAX_HISTORY_ENTRIES).ToList();
        }

        if (PlayFabAuthManager.Instance == null || !PlayFabAuthManager.Instance.IsAuthenticated)
        {
            Debug.LogWarning("Not authenticated. Cannot save match history.");
            return;
        }
        
        string json = JsonUtility.ToJson(new MatchHistoryList { entries = matchHistory });
        
        var tcs = new TaskCompletionSource<bool>();
        
        var request = new UpdateUserDataRequest
        {
            Data = new Dictionary<string, string>
            {
                { MATCH_HISTORY_KEY, json }
            }
        };
        
        PlayFabClientAPI.UpdateUserData(request,
            result =>
            {
                Debug.Log("<color=lime>Match history saved successfully</color>");
                tcs.SetResult(true);
            },
            error =>
            {
                Debug.LogError($"Failed to save match history: {error.ErrorMessage}");
                tcs.SetResult(false);
            });
        
        await tcs.Task;
    }
    
    public async Task AddMatchEntry(MatchHistoryEntry entry)
    {
        entry.matchId = System.Guid.NewGuid().ToString();
        entry.timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        
        matchHistory.Insert(0, entry);
        
        await SaveMatchHistory();
        
        OnMatchHistoryUpdated?.Invoke(matchHistory);
        
        Debug.Log($"<color=lime>Match entry added: {entry.result} vs {entry.opponents.Count} opponent(s), +{entry.totalXP} XP</color>");
    }
    
    public List<MatchHistoryEntry> GetMatchHistory()
    {
        return new List<MatchHistoryEntry>(matchHistory);
    }
    
    public async Task RecordMatchResult(
        MatchResult result,
        int baseXP,
        int bonusXP,
        int playerCount,
        GameDifficulty difficulty,
        List<OpponentData> opponents,
        bool isAIMatch = false)
    {
        var entry = new MatchHistoryEntry
        {
            result = result,
            baseXP = baseXP,
            bonusXP = bonusXP,
            totalXP = baseXP + bonusXP,
            playerCount = playerCount,
            difficulty = difficulty,
            opponents = opponents,
            isAIMatch = isAIMatch
        };
        
        await AddMatchEntry(entry);
    }
}

[Serializable]
public class MatchHistoryList
{
    public List<MatchHistoryEntry> entries = new List<MatchHistoryEntry>();
}
