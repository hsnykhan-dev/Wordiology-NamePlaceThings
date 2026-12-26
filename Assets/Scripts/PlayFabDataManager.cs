using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;
using PlayFab.CloudScriptModels;
using Newtonsoft.Json;

public class PlayFabDataManager : MonoBehaviour
{
    public static PlayFabDataManager Instance { get; private set; }
    
    public event Action<PlayerStats> OnStatsUpdated;
    public event Action<int> OnCoinsUpdated;
    public event Action<int> OnEnergyUpdated;
    
    private PlayerStats currentStats;
    private int currentCoins;
    private int currentEnergy;
    
    private const string CURRENCY_CODE_COINS = "CO";
    private const string CURRENCY_CODE_ENERGY = "EN";
    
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
    
    public async Task InitializePlayerData()
    {
        if (!PlayFabAuthManager.Instance.IsAuthenticated)
        {
            Debug.LogError("Not authenticated!");
            return;
        }
        
        await LoadPlayerStatistics();
        await LoadVirtualCurrency();
        
        Debug.Log("<color=lime>✓ Player data loaded</color>");
    }
    
    public async Task LoadPlayerStatistics()
    {
        var tcs = new TaskCompletionSource<bool>();
        
        PlayFabClientAPI.GetPlayerStatistics(new GetPlayerStatisticsRequest(),
            result =>
            {
                currentStats = new PlayerStats();
                
                foreach (var stat in result.Statistics)
                {
                    switch (stat.StatisticName)
                    {
                        case "Level":
                            currentStats.level = stat.Value;
                            break;
                        case "CurrentXP":
                            currentStats.currentXP = stat.Value;
                            break;
                        // TotalWins, TotalLosses, TotalMatches are owned by MatchStatsManager
                        // via GetUserData — do not load them here to avoid divergence.
                        case "RankTier":
                            currentStats.rankTier = stat.Value;
                            currentStats.rank = GetRankFromTier(stat.Value);
                            break;
                    }
                }
                
                currentStats.xpForNextLevel = currentStats.level * 100;
                
                // Populate win-rate from the authoritative source so any UI bound to
                // PlayerStats still gets a correct value without duplicating storage.
                if (MatchStatsManager.Instance != null)
                {
                    currentStats.totalMatches = MatchStatsManager.Instance.GetTotalMatches();
                    currentStats.totalWins    = MatchStatsManager.Instance.GetTotalWins();
                    currentStats.totalLosses  = MatchStatsManager.Instance.GetTotalLosses();
                    currentStats.winRate      = MatchStatsManager.Instance.GetWinRate() / 100f;
                }
                
                Debug.Log($"<color=cyan>Stats loaded - Level: {currentStats.level}, XP: {currentStats.currentXP}</color>");
                
                OnStatsUpdated?.Invoke(currentStats);
                tcs.SetResult(true);
            },
            error =>
            {
                Debug.LogError($"Failed to load statistics: {error.ErrorMessage}");
                currentStats = new PlayerStats();
                tcs.SetResult(false);
            });
        
        await tcs.Task;
    }
    
    public async Task LoadVirtualCurrency()
    {
        var tcs = new TaskCompletionSource<bool>();
        
        PlayFabClientAPI.GetUserInventory(new GetUserInventoryRequest(),
            result =>
            {
                if (result.VirtualCurrency.ContainsKey(CURRENCY_CODE_COINS))
                {
                    currentCoins = result.VirtualCurrency[CURRENCY_CODE_COINS];
                }
                
                if (result.VirtualCurrency.ContainsKey(CURRENCY_CODE_ENERGY))
                {
                    currentEnergy = result.VirtualCurrency[CURRENCY_CODE_ENERGY];
                }
                
                Debug.Log($"<color=cyan>Currency loaded - Coins: {currentCoins}, Energy: {currentEnergy}</color>");
                
                OnCoinsUpdated?.Invoke(currentCoins);
                OnEnergyUpdated?.Invoke(currentEnergy);
                
                tcs.SetResult(true);
            },
            error =>
            {
                Debug.LogError($"Failed to load currency: {error.ErrorMessage}");
                tcs.SetResult(false);
            });
        
        await tcs.Task;
    }
    
    public async Task<bool> AddCoins(int amount)
    {
        var tcs = new TaskCompletionSource<bool>();
        
        var request = new AddUserVirtualCurrencyRequest
        {
            VirtualCurrency = CURRENCY_CODE_COINS,
            Amount = amount
        };
        
        PlayFabClientAPI.AddUserVirtualCurrency(request,
            result =>
            {
                currentCoins = result.Balance;
                OnCoinsUpdated?.Invoke(currentCoins);
                Debug.Log($"<color=lime>✓ Added {amount} coins. New balance: {currentCoins}</color>");
                tcs.SetResult(true);
            },
            error =>
            {
                Debug.LogError($"Failed to add coins: {error.ErrorMessage}");
                tcs.SetResult(false);
            });
        
        return await tcs.Task;
    }
    
    public async Task<bool> DeductCoins(int amount)
    {
        if (currentCoins < amount)
        {
            Debug.LogWarning("Not enough coins!");
            return false;
        }
        
        var tcs = new TaskCompletionSource<bool>();
        
        var request = new SubtractUserVirtualCurrencyRequest
        {
            VirtualCurrency = CURRENCY_CODE_COINS,
            Amount = amount
        };
        
        PlayFabClientAPI.SubtractUserVirtualCurrency(request,
            result =>
            {
                currentCoins = result.Balance;
                OnCoinsUpdated?.Invoke(currentCoins);
                Debug.Log($"<color=yellow>Deducted {amount} coins. New balance: {currentCoins}</color>");

                // Report coin spend to TaskManager for mission tracking
                TaskManager.Instance?.ReportCoinsSpent(amount);

                tcs.SetResult(true);
            },
            error =>
            {
                Debug.LogError($"Failed to deduct coins: {error.ErrorMessage}");
                tcs.SetResult(false);
            });
        
        return await tcs.Task;
    }
    
    public async Task<bool> AddEnergy(int amount)
    {
        var tcs = new TaskCompletionSource<bool>();
        
        var request = new AddUserVirtualCurrencyRequest
        {
            VirtualCurrency = CURRENCY_CODE_ENERGY,
            Amount = amount
        };
        
        PlayFabClientAPI.AddUserVirtualCurrency(request,
            result =>
            {
                currentEnergy = result.Balance;
                OnEnergyUpdated?.Invoke(currentEnergy);
                Debug.Log($"<color=lime>✓ Added {amount} energy. New balance: {currentEnergy}</color>");
                tcs.SetResult(true);
            },
            error =>
            {
                Debug.LogError($"Failed to add energy: {error.ErrorMessage}");
                tcs.SetResult(false);
            });
        
        return await tcs.Task;
    }
    
   public async Task<bool> DeductEnergy(int amount = 1)
{
    if (currentEnergy < amount)
    {
        Debug.LogWarning("Not enough energy!");
        return false;
    }
    
    var tcs = new TaskCompletionSource<bool>();
    
    var request = new SubtractUserVirtualCurrencyRequest
    {
        VirtualCurrency = CURRENCY_CODE_ENERGY,
        Amount = amount
    };
    
    PlayFabClientAPI.SubtractUserVirtualCurrency(request,
        result =>
        {
            currentEnergy = result.Balance;
            OnEnergyUpdated?.Invoke(currentEnergy);
            Debug.Log($"<color=yellow>✓ Deducted {amount} energy. New balance: {currentEnergy}</color>");
            tcs.SetResult(true);
        },
        error =>
        {
            Debug.LogError($"Failed to deduct energy: {error.ErrorMessage}");
            Debug.LogError($"Error Code: {error.Error}");
            tcs.SetResult(false);
        });
    
    return await tcs.Task;
}


    
    public async Task<bool> UpdateStatistic(string statisticName, int value)
    {
        var tcs = new TaskCompletionSource<bool>();
        
        var request = new UpdatePlayerStatisticsRequest
        {
            Statistics = new List<StatisticUpdate>
            {
                new StatisticUpdate
                {
                    StatisticName = statisticName,
                    Value = value
                }
            }
        };
        
        PlayFabClientAPI.UpdatePlayerStatistics(request,
            result =>
            {
                Debug.Log($"<color=lime>✓ Statistic updated: {statisticName} = {value}</color>");
                LoadPlayerStatistics();
                tcs.SetResult(true);
            },
            error =>
            {
                Debug.LogError($"Failed to update statistic: {error.ErrorMessage}");
                tcs.SetResult(false);
            });
        
        return await tcs.Task;
    }
    
    public async Task<bool> AddXP(int xpAmount)
    {
        int newXP = currentStats.currentXP + xpAmount;
        int newLevel = currentStats.level;
        
        while (newXP >= newLevel * 100 && newLevel < 99)
        {
            newXP -= newLevel * 100;
            newLevel++;
        }
        
        var updates = new List<StatisticUpdate>
        {
            new StatisticUpdate
            {
                StatisticName = "CurrentXP",
                Value = newXP
            },
            new StatisticUpdate
            {
                StatisticName = "Level",
                Value = newLevel
            }
        };
        
        var request = new UpdatePlayerStatisticsRequest
        {
            Statistics = updates
        };
        
        var tcs = new TaskCompletionSource<bool>();
        
        PlayFabClientAPI.UpdatePlayerStatistics(request,
            result =>
            {
                Debug.Log($"<color=lime>✓ XP added! New Level: {newLevel}, XP: {newXP}</color>");
                LoadPlayerStatistics();
                tcs.SetResult(true);
            },
            error =>
            {
                Debug.LogError($"Failed to add XP: {error.ErrorMessage}");
                tcs.SetResult(false);
            });
        
        return await tcs.Task;
    }
    
    /// <summary>
    /// Obsolete — match stats are owned exclusively by MatchStatsManager.
    /// Call MatchStatsManager.Instance.RecordMatch(MatchResult) instead.
    /// This method is kept to avoid breaking any serialized references but does nothing.
    /// </summary>
    [Obsolete("Use MatchStatsManager.Instance.RecordMatch instead.")]
    public async Task<bool> RecordMatchResult(bool won)
    {
        Debug.LogWarning("<color=yellow>⚠️ PlayFabDataManager.RecordMatchResult is obsolete. Use MatchStatsManager.Instance.RecordMatch instead.</color>");
        if (MatchStatsManager.Instance != null)
        {
            MatchStatsManager.Instance.RecordMatch(won ? MatchResult.Win : MatchResult.Lose);
        }
        await System.Threading.Tasks.Task.CompletedTask;
        return true;
    }
    
    public async Task<PublicPlayerProfile> GetPublicProfile(string playFabId)
    {
        var tcs = new TaskCompletionSource<PublicPlayerProfile>();
        
        var request = new GetPlayerCombinedInfoRequest
        {
            PlayFabId = playFabId,
            InfoRequestParameters = new GetPlayerCombinedInfoRequestParams
            {
                GetPlayerProfile = true,
                GetPlayerStatistics = true,
                GetUserData = true
            }
        };
        
        PlayFabClientAPI.GetPlayerCombinedInfo(request,
            result =>
            {
                var profile = new PublicPlayerProfile
                {
                    playFabId = playFabId,
                    username = result.InfoResultPayload.PlayerProfile?.DisplayName ?? "Player"
                };
                
                if (result.InfoResultPayload.UserData != null && 
                    result.InfoResultPayload.UserData.ContainsKey("DisplayID"))
                {
                    profile.displayId = result.InfoResultPayload.UserData["DisplayID"].Value;
                }
                
                foreach (var stat in result.InfoResultPayload.PlayerStatistics)
                {
                    if (stat.StatisticName == "Level")
                        profile.level = stat.Value;
                    else if (stat.StatisticName == "RankTier")
                    {
                        profile.rankTier = stat.Value;
                        profile.rank = GetRankFromTier(stat.Value);
                    }
                }
                
                tcs.SetResult(profile);
            },
            error =>
            {
                Debug.LogError($"Failed to get public profile: {error.ErrorMessage}");
                tcs.SetResult(null);
            });
        
        return await tcs.Task;
    }
    
    private string GetRankFromTier(int tier)
    {
        if (tier < 10) return "Bronze";
        if (tier < 20) return "Silver";
        if (tier < 30) return "Gold";
        if (tier < 40) return "Platinum";
        return "Diamond";
    }
    
    public PlayerStats GetCurrentStats() => currentStats;
    public int GetCurrentCoins() => currentCoins;
    public int GetCurrentEnergy() => currentEnergy;
    
    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
