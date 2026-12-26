using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;
using Newtonsoft.Json;

/// <summary>
/// Singleton that owns all mission/task logic.
/// Persists across scenes via DontDestroyOnLoad.
/// Assign all seven TaskDefinition assets in the Inspector.
/// </summary>
public class TaskManager : MonoBehaviour
{
    public static TaskManager Instance { get; private set; }

    [Header("Daily Task Definitions (assign all 7 in order)")]
    [SerializeField] private List<TaskDefinition> dailyTaskDefinitions;

    // ── PlayFab key ────────────────────────────────────────────────────────────
    private const string PLAYFAB_KEY        = "DailyTasksState";
    private const long   SECONDS_IN_A_DAY   = 86400L;

    // ── Runtime state ──────────────────────────────────────────────────────────
    private DailyTasksSaveData saveData;
    private long               serverUtcSeconds;   // server time at fetch
    private DateTime           localFetchTime;     // wall-clock time of fetch
    private bool               isInitialized;
    private bool               isSaving;

    // ── Events ─────────────────────────────────────────────────────────────────
    /// <summary>Fired whenever any progress value or claim state changes.</summary>
    public event Action         OnProgressUpdated;

    /// <summary>Fired after a task is successfully claimed. Passes the taskId.</summary>
    public event Action<string> OnTaskClaimed;

    // ── Unity lifecycle ────────────────────────────────────────────────────────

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

    private void Start()
    {
        if (PlayFabAuthManager.Instance != null)
            PlayFabAuthManager.Instance.OnLoginSuccess += OnLoginSuccess;

        StartCoroutine(TryInitOnStart());
    }

    private void OnDestroy()
    {
        if (PlayFabAuthManager.Instance != null)
            PlayFabAuthManager.Instance.OnLoginSuccess -= OnLoginSuccess;
    }

    // ── Initialization ─────────────────────────────────────────────────────────

    private IEnumerator TryInitOnStart()
    {
        // Wait until PlayFab auth is confirmed before loading
        float elapsed = 0f;
        while ((PlayFabAuthManager.Instance == null || !PlayFabAuthManager.Instance.IsAuthenticated) && elapsed < 10f)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (!isInitialized)
            _ = InitializeAsync();
    }

    private void OnLoginSuccess()
    {
        if (!isInitialized)
            _ = InitializeAsync();
    }

    /// <summary>Fetches server time and loads task state from PlayFab.</summary>
    public async Task InitializeAsync()
    {
        if (isInitialized) return;

        serverUtcSeconds = await FetchServerTimeAsync();
        localFetchTime   = DateTime.UtcNow;

        await LoadFromPlayFabAsync();

        isInitialized = true;
        Debug.Log("<color=lime>✅ TaskManager initialized.</color>");
    }

    private async Task<long> FetchServerTimeAsync()
    {
        var tcs = new TaskCompletionSource<long>();

        PlayFabClientAPI.GetTime(new GetTimeRequest(),
            result =>
            {
                long utc = (long)result.Time
                    .Subtract(new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc))
                    .TotalSeconds;
                tcs.SetResult(utc);
            },
            error =>
            {
                Debug.LogWarning($"<color=yellow>⚠️ Server time fetch failed — using local time. {error.ErrorMessage}</color>");
                long utc = (long)DateTime.UtcNow
                    .Subtract(new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc))
                    .TotalSeconds;
                tcs.SetResult(utc);
            });

        return await tcs.Task;
    }

    private async Task LoadFromPlayFabAsync()
    {
        var tcs = new TaskCompletionSource<bool>();

        PlayFabClientAPI.GetUserData(
            new GetUserDataRequest { Keys = new List<string> { PLAYFAB_KEY } },
            result =>
            {
                if (result.Data != null && result.Data.ContainsKey(PLAYFAB_KEY))
                {
                    try
                    {
                        saveData = JsonConvert.DeserializeObject<DailyTasksSaveData>(result.Data[PLAYFAB_KEY].Value);
                        Debug.Log("<color=cyan>📥 Daily tasks loaded from PlayFab.</color>");
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning($"<color=yellow>⚠️ Task data parse error — creating fresh data. {e.Message}</color>");
                        saveData = BuildFreshSaveData();
                    }
                }
                else
                {
                    saveData = BuildFreshSaveData();
                    Debug.Log("<color=cyan>📥 No task data found — starting fresh.</color>");
                }

                tcs.SetResult(true);
            },
            error =>
            {
                Debug.LogError($"<color=red>❌ Failed to load task data: {error.ErrorMessage}</color>");
                saveData = BuildFreshSaveData();
                tcs.SetResult(false);
            });

        await tcs.Task;

        CheckAndResetIfNewDay();
        CompleteDailyLogin();

        OnProgressUpdated?.Invoke();
    }

    private void CheckAndResetIfNewDay()
    {
        long currentServerTime = GetCurrentApproxServerTime();

        if (currentServerTime - saveData.lastResetUtcSeconds >= SECONDS_IN_A_DAY)
        {
            Debug.Log("<color=cyan>📅 New day detected — resetting daily tasks.</color>");
            saveData                   = BuildFreshSaveData();
            saveData.lastResetUtcSeconds = currentServerTime;
            _ = SaveToPlayFabAsync();
        }
    }

    /// <summary>Auto-completes the DailyLogin task on the first load of each day.</summary>
    private void CompleteDailyLogin()
    {
        TaskDefinition loginDef = GetDefinitionByType(TaskType.DailyLogin);
        if (loginDef == null) return;

        TaskProgressData progress = GetOrCreateProgress(loginDef.taskId);
        if (!progress.IsComplete(loginDef.targetCount))
        {
            progress.currentProgress = loginDef.targetCount;
            _ = SaveToPlayFabAsync();
            Debug.Log("<color=lime>✅ Daily Login task auto-completed.</color>");
        }
    }

    private DailyTasksSaveData BuildFreshSaveData()
    {
        var data = new DailyTasksSaveData
        {
            lastResetUtcSeconds = GetCurrentApproxServerTime(),
            progressList        = new List<TaskProgressData>()
        };

        foreach (TaskDefinition def in dailyTaskDefinitions)
        {
            if (def != null)
                data.progressList.Add(new TaskProgressData { taskId = def.taskId });
        }

        return data;
    }

    // ── Progress Reporting ─────────────────────────────────────────────────────

    /// <summary>
    /// Call after every match ends. Reads GameMode from PlayerPrefs automatically.
    /// </summary>
    public void ReportMatchPlayed(MatchResult result, GameDifficulty difficulty)
    {
        if (!isInitialized || saveData == null) return;

        string gameMode = PlayerPrefs.GetString("GameMode", "AI");
        bool   isWin    = result == MatchResult.Win;
        bool   isAI     = gameMode == "AI";
        bool   isMulti  = gameMode == "Friend" || gameMode == "World";
        bool   isHard   = difficulty == GameDifficulty.Hard;

        if (isWin)           IncrementProgress(TaskType.WinMatches, 1);
        if (isAI)            IncrementProgress(TaskType.PlayAIMatches, 1);
        if (isMulti)         IncrementProgress(TaskType.PlayMultiplayerMatches, 1);
        if (isWin && isHard) IncrementProgress(TaskType.WinHardMatches, 1);

        _ = SaveToPlayFabAsync();
        OnProgressUpdated?.Invoke();
    }

    /// <summary>Call each time any power-up is used in a match.</summary>
    public void ReportPowerUpUsed()
    {
        if (!isInitialized || saveData == null) return;

        IncrementProgress(TaskType.UsePowerUps, 1);
        _ = SaveToPlayFabAsync();
        OnProgressUpdated?.Invoke();
    }

    /// <summary>Call each time coins are spent, passing the exact amount deducted.</summary>
    public void ReportCoinsSpent(int amount)
    {
        if (!isInitialized || saveData == null) return;

        IncrementProgress(TaskType.SpendCoins, amount);
        _ = SaveToPlayFabAsync();
        OnProgressUpdated?.Invoke();
    }

    private void IncrementProgress(TaskType type, int amount)
    {
        TaskDefinition def = GetDefinitionByType(type);
        if (def == null) return;

        TaskProgressData progress = GetOrCreateProgress(def.taskId);
        if (progress.isClaimed || progress.IsComplete(def.targetCount)) return;

        progress.currentProgress = Mathf.Min(progress.currentProgress + amount, def.targetCount);
        Debug.Log($"<color=cyan>📋 Task [{def.displayName}] progress: {progress.currentProgress}/{def.targetCount}</color>");
    }

    // ── Claiming ───────────────────────────────────────────────────────────────

    /// <summary>Grants the reward for a specific task and marks it claimed.</summary>
    public async Task<bool> ClaimTaskAsync(string taskId)
    {
        TaskDefinition def = GetDefinitionById(taskId);
        if (def == null) return false;

        TaskProgressData progress = GetOrCreateProgress(taskId);
        if (!progress.IsClaimable(def.targetCount))
        {
            Debug.LogWarning($"<color=yellow>⚠️ Task [{taskId}] is not claimable.</color>");
            return false;
        }

        bool rewarded = await GrantRewardAsync(def);
        if (!rewarded) return false;

        progress.isClaimed = true;
        await SaveToPlayFabAsync();

        OnTaskClaimed?.Invoke(taskId);
        OnProgressUpdated?.Invoke();

        Debug.Log($"<color=lime>✅ Task [{def.displayName}] claimed — rewarded {def.rewardAmount}x {def.rewardType}.</color>");
        return true;
    }

    /// <summary>Claims every completed, unclaimed daily task in sequence.</summary>
    public async Task ClaimAllAsync()
    {
        foreach (TaskDefinition def in dailyTaskDefinitions)
        {
            if (def == null) continue;
            TaskProgressData progress = GetOrCreateProgress(def.taskId);
            if (progress.IsClaimable(def.targetCount))
                await ClaimTaskAsync(def.taskId);
        }
    }

    private async Task<bool> GrantRewardAsync(TaskDefinition def)
    {
        switch (def.rewardType)
        {
            case TaskRewardType.Coins:
                return await PlayFabDataManager.Instance.AddCoins(def.rewardAmount);

            case TaskRewardType.Energy:
                return await PlayFabDataManager.Instance.AddEnergy(def.rewardAmount);

            case TaskRewardType.DoubleScore:
                return await PowerUpManager.Instance.AddPowerUp(PowerUpType.DoubleScore, def.rewardAmount);

            case TaskRewardType.TimeFreeze:
                return await PowerUpManager.Instance.AddPowerUp(PowerUpType.TimeFreeze, def.rewardAmount);

            case TaskRewardType.AutoFill:
                return await PowerUpManager.Instance.AddPowerUp(PowerUpType.AutoFill, def.rewardAmount);

            default:
                Debug.LogWarning($"<color=yellow>⚠️ Unknown reward type: {def.rewardType}</color>");
                return false;
        }
    }

    // ── Persistence ────────────────────────────────────────────────────────────

    private async Task SaveToPlayFabAsync()
    {
        if (saveData == null || isSaving) return;

        isSaving = true;
        string json = JsonConvert.SerializeObject(saveData);
        var tcs = new TaskCompletionSource<bool>();

        PlayFabClientAPI.UpdateUserData(
            new UpdateUserDataRequest
            {
                Data = new Dictionary<string, string> { { PLAYFAB_KEY, json } }
            },
            _ =>
            {
                Debug.Log("<color=cyan>💾 Task data saved to PlayFab.</color>");
                tcs.SetResult(true);
            },
            error =>
            {
                Debug.LogError($"<color=red>❌ Failed to save task data: {error.ErrorMessage}</color>");
                tcs.SetResult(false);
            });

        await tcs.Task;
        isSaving = false;
    }

    // ── Helpers ────────────────────────────────────────────────────────────────

    /// <summary>Returns approximate current server time in UTC seconds.</summary>
    public long GetCurrentApproxServerTime()
    {
        long elapsed = (long)(DateTime.UtcNow - localFetchTime).TotalSeconds;
        return serverUtcSeconds + elapsed;
    }

    /// <summary>Returns seconds remaining until the next daily reset.</summary>
    public long GetSecondsUntilReset()
    {
        if (saveData == null) return 0;
        long nextReset = saveData.lastResetUtcSeconds + SECONDS_IN_A_DAY;
        return Math.Max(0L, nextReset - GetCurrentApproxServerTime());
    }

    /// <summary>Returns progress data for the given taskId, creating a default entry if absent.</summary>
    public TaskProgressData GetProgress(string taskId) => GetOrCreateProgress(taskId);

    /// <summary>Returns the ordered list of all daily task definitions.</summary>
    public List<TaskDefinition> GetDailyTaskDefinitions() => dailyTaskDefinitions;

    public bool IsInitialized => isInitialized;

    private TaskDefinition GetDefinitionByType(TaskType type) =>
        dailyTaskDefinitions.Find(d => d != null && d.taskType == type);

    private TaskDefinition GetDefinitionById(string taskId) =>
        dailyTaskDefinitions.Find(d => d != null && d.taskId == taskId);

    private TaskProgressData GetOrCreateProgress(string taskId)
    {
        TaskProgressData progress = saveData.progressList.Find(p => p.taskId == taskId);
        if (progress == null)
        {
            progress = new TaskProgressData { taskId = taskId };
            saveData.progressList.Add(progress);
        }
        return progress;
    }
}
