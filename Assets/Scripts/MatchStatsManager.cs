using System;
using System.Collections;
using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;
#if UNITY_EDITOR
using UnityEditor;
#endif

[Serializable]
public class MatchStats
{
    public int totalMatches;
    public int totalWins;
    public int totalLosses;
    public int totalDraws;
    
    public float GetWinRate()
    {
        if (totalMatches == 0) return 0f;
        return (float)totalWins / totalMatches * 100f;
    }
}

public class MatchStatsManager : MonoBehaviour
{
    public static MatchStatsManager Instance { get; private set; }
    
    public event Action<MatchStats> OnStatsUpdated;
    
    private MatchStats currentStats;
    
    private const string LOCAL_STATS_KEY = "LocalMatchStats";
    private const string PLAYFAB_TOTAL_MATCHES_KEY = "TotalMatches";
    private const string PLAYFAB_TOTAL_WINS_KEY = "TotalWins";
    private const string PLAYFAB_TOTAL_LOSSES_KEY = "TotalLosses";
    private const string PLAYFAB_TOTAL_DRAWS_KEY = "TotalDraws";
    
    private bool isLoadSyncing;
    private bool isSaveSyncing;
    private bool hasPendingSave;                   // queues a save requested while one was already in-flight
    private bool hasLoadedFromPlayFabThisSession;  // ensures PlayFab is loaded only once per session
    private bool hasRecordedMatchThisSession;      // blocks PlayFab reload after a match has been recorded

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        Instance = this;
        DontDestroyOnLoad(gameObject);
        
        LoadLocalStats();
        Debug.Log("<color=cyan>✓ MatchStatsManager initialized</color>");
    }
    
    private void Start()
    {
        if (PlayFabAuthManager.Instance != null)
        {
            PlayFabAuthManager.Instance.OnLoginSuccess += OnPlayFabLoginSuccess;
        }
        
        StartCoroutine(TryLoadStatsOnStart());
    }
    
    private void OnDestroy()
    {
        if (PlayFabAuthManager.Instance != null)
        {
            PlayFabAuthManager.Instance.OnLoginSuccess -= OnPlayFabLoginSuccess;
        }
    }
    
    private void LoadLocalStats()
    {
        string statsJson = PlayerPrefs.GetString(LOCAL_STATS_KEY, "");
        
        if (!string.IsNullOrEmpty(statsJson))
        {
            currentStats = JsonUtility.FromJson<MatchStats>(statsJson);
        }
        else
        {
            currentStats = new MatchStats();
        }
        
        Debug.Log($"<color=yellow>📂 Loaded local stats: Matches={currentStats.totalMatches}, Wins={currentStats.totalWins}, Losses={currentStats.totalLosses}, Draws={currentStats.totalDraws}</color>");
    }
    
    private void SaveLocalStats()
    {
        string statsJson = JsonUtility.ToJson(currentStats);
        PlayerPrefs.SetString(LOCAL_STATS_KEY, statsJson);
        PlayerPrefs.Save();
    }
    
    private IEnumerator TryLoadStatsOnStart()
    {
        yield return new WaitForSeconds(2f);
        
        if (IsOnline() && !isLoadSyncing && !isSaveSyncing)
        {
            yield return StartCoroutine(LoadStatsFromPlayFab());
        }
    }
    
    private void OnPlayFabLoginSuccess()
    {
        // Only load once per session and never after a match has already been recorded —
        // prevents mid-session token refresh events from overwriting freshly recorded stats.
        if (hasLoadedFromPlayFabThisSession || hasRecordedMatchThisSession) return;

        if (!isLoadSyncing && !isSaveSyncing)
            StartCoroutine(LoadStatsFromPlayFab());
    }
    
    public void RecordMatch(MatchResult result)
    {
        hasRecordedMatchThisSession = true;
        currentStats.totalMatches++;

        // Report to TaskManager — reads GameMode + Difficulty from PlayerPrefs internally
        if (TaskManager.Instance != null)
        {
            string difficultyStr = PlayerPrefs.GetString("Difficulty", "Easy");
            if (System.Enum.TryParse(difficultyStr, ignoreCase: true, out GameDifficulty difficulty))
                TaskManager.Instance.ReportMatchPlayed(result, difficulty);
        }

        switch (result)
        {
            case MatchResult.Win:
                currentStats.totalWins++;
                Debug.Log($"<color=lime>🏆 Win recorded! Total Wins: {currentStats.totalWins}/{currentStats.totalMatches}</color>");
                break;
            case MatchResult.Lose:
                currentStats.totalLosses++;
                Debug.Log($"<color=red>💔 Loss recorded! Total Losses: {currentStats.totalLosses}/{currentStats.totalMatches}</color>");
                break;
            case MatchResult.Draw:
                currentStats.totalDraws++;
                Debug.Log($"<color=yellow>🤝 Draw recorded! Total Draws: {currentStats.totalDraws}/{currentStats.totalMatches}</color>");
                break;
        }
        
        SaveLocalStats();
        OnStatsUpdated?.Invoke(currentStats);
        
        if (IsOnline())
        {
            if (isSaveSyncing)
            {
                // A save is already running — mark pending so it re-saves with latest values when done
                hasPendingSave = true;
                Debug.Log("<color=yellow>⚠️ Save in-flight — match queued for next save pass</color>");
            }
            else
            {
                StartCoroutine(SaveStatsToPlayFab());
            }
        }
        else
        {
            Debug.Log("<color=yellow>⚠️ Offline mode: Stats will sync when online</color>");
        }
        
        Debug.Log($"<color=cyan>📊 Match Stats: {currentStats.totalMatches} played | W:{currentStats.totalWins} L:{currentStats.totalLosses} D:{currentStats.totalDraws} | Win Rate: {currentStats.GetWinRate():F1}%</color>");
    }
    
    private IEnumerator LoadStatsFromPlayFab()
    {
        if (isLoadSyncing)
        {
            yield break;
        }
        
        // Do not overwrite local stats while a save is in-flight — the save has fresher data
        if (isSaveSyncing)
        {
            Debug.Log("<color=yellow>⚠️ Save in-flight — deferring PlayFab load to avoid overwriting fresh stats</color>");
            yield break;
        }
        
        isLoadSyncing = true;
        bool completed = false;
        
        var request = new GetUserDataRequest();
        
        PlayFabClientAPI.GetUserData(request, result =>
        {
            if (result.Data != null)
            {
                MatchStats loaded = new MatchStats();
                bool hasAnyKey = false;

                if (result.Data.ContainsKey(PLAYFAB_TOTAL_MATCHES_KEY))
                {
                    loaded.totalMatches = int.Parse(result.Data[PLAYFAB_TOTAL_MATCHES_KEY].Value);
                    hasAnyKey = true;
                }
                
                if (result.Data.ContainsKey(PLAYFAB_TOTAL_WINS_KEY))
                {
                    loaded.totalWins = int.Parse(result.Data[PLAYFAB_TOTAL_WINS_KEY].Value);
                    hasAnyKey = true;
                }
                
                if (result.Data.ContainsKey(PLAYFAB_TOTAL_LOSSES_KEY))
                {
                    loaded.totalLosses = int.Parse(result.Data[PLAYFAB_TOTAL_LOSSES_KEY].Value);
                    hasAnyKey = true;
                }
                
                if (result.Data.ContainsKey(PLAYFAB_TOTAL_DRAWS_KEY))
                {
                    loaded.totalDraws = int.Parse(result.Data[PLAYFAB_TOTAL_DRAWS_KEY].Value);
                    hasAnyKey = true;
                }

                if (hasAnyKey)
                {
                    // PlayFab is authoritative. Only keep local stats when they have
                    // strictly more matches — meaning the player recorded matches while
                    // offline that have not been pushed to PlayFab yet.
                    if (loaded.totalMatches >= currentStats.totalMatches)
                    {
                        currentStats = loaded;
                        Debug.Log("<color=cyan>📥 PlayFab stats accepted as authoritative.</color>");
                    }
                    else
                    {
                        Debug.Log($"<color=cyan>📥 Local stats kept (offline matches pending sync): local={currentStats.totalMatches} > cloud={loaded.totalMatches}</color>");
                    }

                    // Integrity guard: cap individual outcomes if their sum exceeds
                    // totalMatches — never inflate totalMatches to hide corrupt data.
                    EnforceStatsIntegrity();

                    SaveLocalStats();
                    OnStatsUpdated?.Invoke(currentStats);
                    
                    Debug.Log($"<color=lime>✅ Loaded stats from PlayFab: {currentStats.totalMatches} matches, {currentStats.totalWins} wins</color>");
                }
            }
            
            completed = true;
        },
        error =>
        {
            Debug.LogError($"<color=red>❌ Failed to load stats from PlayFab: {error.ErrorMessage}</color>");
            completed = true;
        });
        
        yield return new WaitUntil(() => completed);
        hasLoadedFromPlayFabThisSession = true;
        isLoadSyncing = false;
    }
    
    private IEnumerator SaveStatsToPlayFab()
    {
        // Snapshot the values we are about to save so a concurrent RecordMatch
        // can keep incrementing currentStats without corrupting this request.
        isSaveSyncing = true;
        hasPendingSave = false;

        int matchesSnapshot = currentStats.totalMatches;
        int winsSnapshot    = currentStats.totalWins;
        int lossesSnapshot  = currentStats.totalLosses;
        int drawsSnapshot   = currentStats.totalDraws;

        bool completed = false;
        
        var data = new System.Collections.Generic.Dictionary<string, string>
        {
            { PLAYFAB_TOTAL_MATCHES_KEY, matchesSnapshot.ToString() },
            { PLAYFAB_TOTAL_WINS_KEY,    winsSnapshot.ToString()    },
            { PLAYFAB_TOTAL_LOSSES_KEY,  lossesSnapshot.ToString()  },
            { PLAYFAB_TOTAL_DRAWS_KEY,   drawsSnapshot.ToString()   }
        };
        
        var request = new UpdateUserDataRequest { Data = data };
        
        PlayFabClientAPI.UpdateUserData(request, result =>
        {
            Debug.Log($"<color=lime>✅ Match stats saved to PlayFab: M={matchesSnapshot} W={winsSnapshot} L={lossesSnapshot} D={drawsSnapshot}</color>");
            completed = true;
        },
        error =>
        {
            Debug.LogError($"<color=red>❌ Failed to save stats to PlayFab: {error.ErrorMessage}</color>");
            // Keep hasPendingSave true so the next RecordMatch triggers a retry
            hasPendingSave = true;
            completed = true;
        });
        
        yield return new WaitUntil(() => completed);
        isSaveSyncing = false;

        // If RecordMatch was called while this save was in-flight, run another save now
        if (hasPendingSave && IsOnline())
        {
            Debug.Log("<color=cyan>🔄 Pending save detected — flushing queued stats to PlayFab</color>");
            yield return StartCoroutine(SaveStatsToPlayFab());
        }
    }
    
    private bool IsOnline()
    {
        return Application.internetReachability != NetworkReachability.NotReachable &&
               PlayFabAuthManager.Instance != null &&
               PlayFabAuthManager.Instance.IsAuthenticated;
    }

    /// <summary>
    /// Clamps wins, losses and draws so they never sum above totalMatches.
    /// Removes corruption rather than inflating totalMatches to hide it.
    /// </summary>
    private void EnforceStatsIntegrity()
    {
        int outcomes = currentStats.totalWins + currentStats.totalLosses + currentStats.totalDraws;
        if (outcomes <= currentStats.totalMatches) return;

        Debug.LogWarning($"<color=yellow>⚠️ Integrity fix: outcomes ({outcomes}) > totalMatches ({currentStats.totalMatches}). Capping outcomes.</color>");

        // Scale each counter proportionally down to totalMatches
        float scale = currentStats.totalMatches > 0 ? (float)currentStats.totalMatches / outcomes : 0f;
        currentStats.totalWins   = Mathf.FloorToInt(currentStats.totalWins   * scale);
        currentStats.totalLosses = Mathf.FloorToInt(currentStats.totalLosses * scale);
        currentStats.totalDraws  = currentStats.totalMatches - currentStats.totalWins - currentStats.totalLosses;
        if (currentStats.totalDraws < 0) currentStats.totalDraws = 0;
    }

    /// <summary>
    /// Resets all match stats to zero locally and on PlayFab.
    /// Useful for clearing corrupted or test data on a specific account.
    /// </summary>
    public void ResetStats()
    {
        currentStats = new MatchStats();
        SaveLocalStats();
        OnStatsUpdated?.Invoke(currentStats);

        if (IsOnline())
            StartCoroutine(SaveStatsToPlayFab());

        Debug.Log("<color=magenta>🔄 Match stats reset to zero.</color>");
    }

    public MatchStats GetCurrentStats()
    {
        return currentStats;
    }
    
    public int GetTotalMatches()
    {
        return currentStats.totalMatches;
    }
    
    public int GetTotalWins()
    {
        return currentStats.totalWins;
    }
    
    public int GetTotalLosses()
    {
        return currentStats.totalLosses;
    }
    
    public int GetTotalDraws()
    {
        return currentStats.totalDraws;
    }
    
    public float GetWinRate()
    {
        return currentStats.GetWinRate();
    }

#if UNITY_EDITOR
    [MenuItem("Debug/Reset Match Stats (Current Account)")]
    private static void EditorResetStats()
    {
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog("Reset Match Stats", "Enter Play Mode first, then run this menu item.", "OK");
            return;
        }

        if (Instance == null)
        {
            Debug.LogError("MatchStatsManager instance not found.");
            return;
        }

        Instance.ResetStats();
        Debug.Log("<color=magenta>🔄 Match stats wiped via editor menu.</color>");
    }
#endif
}
