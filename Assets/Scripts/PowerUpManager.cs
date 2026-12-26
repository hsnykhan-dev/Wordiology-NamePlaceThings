using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;

public class PowerUpManager : MonoBehaviour
{
    public static PowerUpManager Instance { get; private set; }

    public PowerUpUsageTracker usageTracker;

    public bool isDoubleScoreActive;
    public bool isTimeFreezeActive;

    public event Action OnInventoryUpdated;
    public event Action<PowerUpType> OnPowerUpUsed;
    public event Action<PowerUpUsageTracker> OnUsageTrackerUpdated;

    private const string CURRENCY_CODE_DOUBLE_SCORE = "PD";
    private const string CURRENCY_CODE_TIME_FREEZE = "PF";
    private const string CURRENCY_CODE_AUTO_FILL = "PA";

    private int doubleScoreCount;
    private int timeFreezeCount;
    private int autoFillCount;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        usageTracker = new PowerUpUsageTracker();

        Debug.Log("<color=cyan>✓ PowerUpManager initialized</color>");
    }

    public async Task LoadInventoryFromPlayFab()
    {
        if (!PlayFabAuthManager.Instance.IsAuthenticated)
        {
            Debug.LogWarning("Cannot load power-up inventory: not authenticated");
            return;
        }

        var tcs = new TaskCompletionSource<bool>();

        PlayFabClientAPI.GetUserInventory(new GetUserInventoryRequest(),
            result =>
            {
                if (result.VirtualCurrency.ContainsKey(CURRENCY_CODE_DOUBLE_SCORE))
                {
                    doubleScoreCount = result.VirtualCurrency[CURRENCY_CODE_DOUBLE_SCORE];
                }

                if (result.VirtualCurrency.ContainsKey(CURRENCY_CODE_TIME_FREEZE))
                {
                    timeFreezeCount = result.VirtualCurrency[CURRENCY_CODE_TIME_FREEZE];
                }

                if (result.VirtualCurrency.ContainsKey(CURRENCY_CODE_AUTO_FILL))
                {
                    autoFillCount = result.VirtualCurrency[CURRENCY_CODE_AUTO_FILL];
                }

                Debug.Log($"<color=lime>✓ Power-ups loaded: 2x={doubleScoreCount}, Freeze={timeFreezeCount}, Auto={autoFillCount}</color>");

                OnInventoryUpdated?.Invoke();
                tcs.SetResult(true);
            },
            error =>
            {
                Debug.LogError($"Failed to load power-ups: {error.ErrorMessage}");
                tcs.SetResult(false);
            });

        await tcs.Task;
    }

    public async Task<bool> AddPowerUp(PowerUpType type, int amount = 1)
    {
        var tcs = new TaskCompletionSource<bool>();

        string currencyCode = GetCurrencyCode(type);

        var request = new AddUserVirtualCurrencyRequest
        {
            VirtualCurrency = currencyCode,
            Amount = amount
        };

        PlayFabClientAPI.AddUserVirtualCurrency(request,
            result =>
            {
                UpdateLocalCount(type, result.Balance);
                OnInventoryUpdated?.Invoke();
                Debug.Log($"<color=lime>✓ Added {amount}x {type}. New balance: {result.Balance}</color>");
                tcs.SetResult(true);
            },
            error =>
            {
                Debug.LogError($"Failed to add {type}: {error.ErrorMessage}");
                tcs.SetResult(false);
            });

        return await tcs.Task;
    }

    public bool CanUsePowerUp(PowerUpType type)
    {
        string mode = PlayerPrefs.GetString("GameMode", "AI");
        if (type == PowerUpType.TimeFreeze && (mode == "Friend" || mode == "World")) return false;

        return usageTracker.CanUse(type) &&
            (IsGuestPractice || (IsSignedIn && GetInventoryCount(type) > 0));
    }

    private static bool IsSignedIn => PlayFabAuthManager.Instance != null && PlayFabAuthManager.Instance.IsAuthenticated;
    private static bool IsGuestPractice => !IsSignedIn && PlayerPrefs.GetString("GameMode", "AI") == "AI";

    public async void UsePowerUp(PowerUpType type)
    {
        var round = GameManager.Instance != null ? GameManager.Instance.roundManager : null;
        if (round == null || !round.IsInputEnabled() || !CanUsePowerUp(type))
        {
            return;
        }

        bool canActivate = IsGuestPractice || await DeductPowerUp(type);

        if (canActivate)
        {
            usageTracker.MarkUsed(type);

            switch (type)
            {
                case PowerUpType.DoubleScore:
                    ActivateDoubleScore();
                    break;
                case PowerUpType.TimeFreeze:
                    ActivateTimeFreeze();
                    break;
                case PowerUpType.AutoFill:
                    ActivateAutoFill();
                    break;
            }

            OnPowerUpUsed?.Invoke(type);
            OnUsageTrackerUpdated?.Invoke(usageTracker);

            // Report power-up usage to TaskManager for mission tracking
            TaskManager.Instance?.ReportPowerUpUsed();

            Debug.Log($"<color=lime>✓ Used {type}! Remaining: {GetInventoryCount(type)}, Used this game: {usageTracker.GetUsedCount(type)}/{usageTracker.GetLimit(type)}</color>");
        }
    }

    private async Task<bool> DeductPowerUp(PowerUpType type)
    {
        var tcs = new TaskCompletionSource<bool>();

        string currencyCode = GetCurrencyCode(type);

        var request = new SubtractUserVirtualCurrencyRequest
        {
            VirtualCurrency = currencyCode,
            Amount = 1
        };

        PlayFabClientAPI.SubtractUserVirtualCurrency(request,
            result =>
            {
                UpdateLocalCount(type, result.Balance);
                OnInventoryUpdated?.Invoke();
                tcs.SetResult(true);
            },
            error =>
            {
                Debug.LogError($"Failed to deduct {type}: {error.ErrorMessage}");
                tcs.SetResult(false);
            });

        return await tcs.Task;
    }

    private string GetCurrencyCode(PowerUpType type)
    {
        switch (type)
        {
            case PowerUpType.DoubleScore:
                return CURRENCY_CODE_DOUBLE_SCORE;
            case PowerUpType.TimeFreeze:
                return CURRENCY_CODE_TIME_FREEZE;
            case PowerUpType.AutoFill:
                return CURRENCY_CODE_AUTO_FILL;
            default:
                return "";
        }
    }

    private void UpdateLocalCount(PowerUpType type, int newCount)
    {
        switch (type)
        {
            case PowerUpType.DoubleScore:
                doubleScoreCount = newCount;
                break;
            case PowerUpType.TimeFreeze:
                timeFreezeCount = newCount;
                break;
            case PowerUpType.AutoFill:
                autoFillCount = newCount;
                break;
        }
    }

    public int GetInventoryCount(PowerUpType type)
    {
        switch (type)
        {
            case PowerUpType.DoubleScore:
                return doubleScoreCount;
            case PowerUpType.TimeFreeze:
                return timeFreezeCount;
            case PowerUpType.AutoFill:
                return autoFillCount;
            default:
                return 0;
        }
    }

    private void ActivateDoubleScore()
    {
        isDoubleScoreActive = true;
        Debug.Log("<color=yellow>⚡ 2x Score activated!</color>");
        
        string gameMode = PlayerPrefs.GetString("GameMode", "AI");
        bool isMultiplayerMode = (gameMode == "Friend" || gameMode == "World");
        
        if (isMultiplayerMode && PhotonMatchManager.Instance != null)
        {
            PhotonMatchManager.Instance.SyncDoubleScoreActivation(true);
        }
    }

    private void ActivateTimeFreeze()
    {
        isTimeFreezeActive = true;
        Debug.Log("<color=cyan>❄ Time Freeze activated! Adding 5 seconds...</color>");

        StartCoroutine(TimeFreezeCoroutine());
    }

    private System.Collections.IEnumerator TimeFreezeCoroutine()
    {
        yield return new WaitForSeconds(5f);
        isTimeFreezeActive = false;
        Debug.Log("<color=cyan>✓ Time Freeze ended</color>");
    }

    private void ActivateAutoFill()
    {
        Debug.Log("<color=lime>🔮 Auto-Fill activated! Filling empty categories...</color>");
        
        // Find the NewGameUI in the current scene
        NewGameUI gameUI = FindFirstObjectByType<NewGameUI>();
        
        if (gameUI != null)
        {
            gameUI.AutoFillEmptyCategories();
        }
        else
        {
            Debug.LogWarning("<color=yellow>NewGameUI not found - cannot auto-fill</color>");
        }
    }

    public void ResetUsageTrackerForNewGame()
    {
        usageTracker.Reset();
        isDoubleScoreActive = false;
        isTimeFreezeActive = false;

        OnUsageTrackerUpdated?.Invoke(usageTracker);

        Debug.Log("<color=cyan>✓ Power-up usage tracker reset for new game</color>");
        
        string gameMode = PlayerPrefs.GetString("GameMode", "AI");
        bool isMultiplayerMode = (gameMode == "Friend" || gameMode == "World");
        
        if (isMultiplayerMode && PhotonMatchManager.Instance != null)
        {
            PhotonMatchManager.Instance.SyncDoubleScoreActivation(false);
        }
    }

    public int GetUsedCount(PowerUpType type)
    {
        return usageTracker.GetUsedCount(type);
    }

    public int GetLimit(PowerUpType type)
    {
        return usageTracker.GetLimit(type);
    }
}
