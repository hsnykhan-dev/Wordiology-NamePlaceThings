using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;

/// <summary>
/// Fetches and exposes leaderboard data from PlayFab.
/// Global  — uses GetLeaderboard("TotalXP") — all players in the title.
/// Friends — builds locally from the already-loaded PlayFabFriendsManager list
///           (TotalXP fetched per-friend in FetchSingleFriendOnlineStatus).
/// </summary>
public class LeaderboardManager : MonoBehaviour
{
    public static LeaderboardManager Instance { get; private set; }

    public event Action<List<LeaderboardEntry>> OnGlobalLeaderboardLoaded;
    public event Action<List<LeaderboardEntry>> OnFriendsLeaderboardLoaded;
    public event Action<string> OnLeaderboardError;

    private const string XP_STATISTIC_NAME = "TotalXP";
    private const int GLOBAL_MAX_RESULTS = 100; // PlayFab hard cap per request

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

    // ─────────────────────────────────────────────
    // Public API
    // ─────────────────────────────────────────────

    /// <summary>Fetches the global leaderboard from PlayFab Player Statistics, paging through all results.</summary>
    public Task FetchGlobalLeaderboard()
    {
        var tcs = new TaskCompletionSource<bool>();
        StartCoroutine(FetchGlobalLeaderboardCoroutine(tcs));
        return tcs.Task;
    }

    private IEnumerator FetchGlobalLeaderboardCoroutine(TaskCompletionSource<bool> tcs)
    {
        string localId = PlayFabAuthManager.Instance?.PlayFabId ?? string.Empty;
        var allEntries = new List<PlayerLeaderboardEntry>();
        int startPosition = 0;
        bool hasMore = true;

        while (hasMore)
        {
            bool done = false;
            bool success = false;
            List<PlayerLeaderboardEntry> page = null;

            PlayFabClientAPI.GetLeaderboard(
                new GetLeaderboardRequest
                {
                    StatisticName = XP_STATISTIC_NAME,
                    StartPosition = startPosition,
                    MaxResultsCount = GLOBAL_MAX_RESULTS,
                    ProfileConstraints = new PlayerProfileViewConstraints
                    {
                        ShowDisplayName = true,
                        ShowAvatarUrl   = false
                    }
                },
                result =>
                {
                    page    = result.Leaderboard;
                    success = true;
                    done    = true;
                },
                error =>
                {
                    Debug.LogError($"<color=red>❌ Failed to load global leaderboard (pos {startPosition}): {error.ErrorMessage}</color>");
                    done = true;
                });

            yield return new WaitUntil(() => done);

            if (!success || page == null || page.Count == 0)
            {
                hasMore = false;
            }
            else
            {
                allEntries.AddRange(page);
                if (page.Count < GLOBAL_MAX_RESULTS)
                    hasMore = false;   // last page — fewer results than the page size
                else
                    startPosition += page.Count;
            }
        }

        if (allEntries.Count == 0)
        {
            string msg = "Failed to load global leaderboard.";
            OnLeaderboardError?.Invoke(msg);
            tcs.SetResult(false);
            yield break;
        }

        var entries = BuildEntriesFromPlayFab(allEntries, localId);
        Debug.Log($"<color=lime>✅ Global leaderboard loaded: {entries.Count} entries</color>");
        OnGlobalLeaderboardLoaded?.Invoke(entries);
        tcs.SetResult(true);
    }

    /// <summary>
    /// Builds the friends leaderboard. Fetches TotalXP directly from each
    /// friend's PlayFab User Data so the list is always fresh, independent of
    /// whether PlayFabFriendsManager has finished its own per-friend status fetch.
    /// </summary>
    public void FetchFriendsLeaderboard()
    {
        if (PlayFabFriendsManager.Instance == null)
        {
            OnLeaderboardError?.Invoke("Friends list not ready. Please wait a moment and try again.");
            return;
        }

        StartCoroutine(FetchFriendsLeaderboardCoroutine());
    }

    private IEnumerator FetchFriendsLeaderboardCoroutine()
    {
        string localId       = PlayFabAuthManager.Instance?.PlayFabId ?? string.Empty;
        string localUsername = PlayFabAuthManager.Instance?.Username ?? "You";
        string localAvatar   = AvatarManager.Instance != null
            ? AvatarManager.Instance.GetCurrentAvatarName()
            : PlayerPrefs.GetString("SelectedAvatar", string.Empty);
        int localXP = XPManager.Instance != null ? XPManager.Instance.GetCurrentXP() : 0;

        List<FriendData> friends = PlayFabFriendsManager.Instance.GetFriendsList();
        var raw = new List<LeaderboardEntry>();

        // Fetch TotalXP from Player Statistics (always public) and avatar from User Data.
        // GetPlayerCombinedInfo returns both in a single call per friend.
        foreach (var f in friends)
        {
            bool done = false;
            int fetchedXP = f.totalXP;           // cached fallback (may be 0 on first open)
            string fetchedAvatar = f.avatarName;  // cached fallback

            PlayFabClientAPI.GetPlayerCombinedInfo(
                new GetPlayerCombinedInfoRequest
                {
                    PlayFabId = f.playFabId,
                    InfoRequestParameters = new GetPlayerCombinedInfoRequestParams
                    {
                        GetPlayerStatistics     = true,  // TotalXP statistic — always public
                        GetUserData             = true,  // SelectedAvatar — public key
                        GetPlayerProfile        = false,
                        GetUserInventory        = false,
                        GetUserVirtualCurrency  = false,
                        GetCharacterList        = false,
                        GetCharacterInventories = false,
                        GetTitleData            = false,
                        GetUserAccountInfo      = false,
                        UserDataKeys            = new List<string> { "SelectedAvatar" }
                    }
                },
                result =>
                {
                    var payload = result.InfoResultPayload;

                    // Read XP from the public TotalXP statistic
                    if (payload?.PlayerStatistics != null)
                    {
                        foreach (var stat in payload.PlayerStatistics)
                        {
                            if (stat.StatisticName == XP_STATISTIC_NAME)
                            {
                                fetchedXP = stat.Value;
                                break;
                            }
                        }
                    }

                    // Read avatar from User Data (public key)
                    if (payload?.UserData != null &&
                        payload.UserData.ContainsKey("SelectedAvatar"))
                    {
                        fetchedAvatar = payload.UserData["SelectedAvatar"].Value;
                    }

                    done = true;
                },
                error =>
                {
                    Debug.LogWarning($"<color=yellow>⚠️ Could not fetch stats for {f.username}: {error.ErrorMessage}</color>");
                    done = true;
                });

            yield return new WaitUntil(() => done);

            // Update cached values so other systems benefit
            f.totalXP = fetchedXP;
            if (!string.IsNullOrEmpty(fetchedAvatar))
            {
                f.avatarName = fetchedAvatar;
                if (AvatarManager.Instance != null)
                    AvatarManager.Instance.CachePlayerAvatar(f.playFabId, fetchedAvatar);
            }

            raw.Add(new LeaderboardEntry
            {
                playFabId     = f.playFabId,
                username      = f.username ?? "Player",
                avatarName    = f.avatarName,
                totalXP       = fetchedXP,
                isLocalPlayer = f.playFabId == localId
            });
        }

        // Add local player if not already in the friends list
        if (!raw.Any(e => e.playFabId == localId))
        {
            raw.Add(new LeaderboardEntry
            {
                playFabId     = localId,
                username      = localUsername,
                avatarName    = localAvatar,
                totalXP       = localXP,
                isLocalPlayer = true
            });
        }
        else
        {
            var localEntry = raw.First(e => e.playFabId == localId);
            localEntry.totalXP       = Mathf.Max(localEntry.totalXP, localXP);
            localEntry.avatarName    = string.IsNullOrEmpty(localEntry.avatarName) ? localAvatar : localEntry.avatarName;
            localEntry.isLocalPlayer = true;
        }

        raw.Sort((a, b) => b.totalXP.CompareTo(a.totalXP));
        AssignRanks(raw);

        Debug.Log($"<color=lime>✅ Friends leaderboard built: {raw.Count} entries</color>");
        OnFriendsLeaderboardLoaded?.Invoke(raw);
    }

    private IEnumerator FireFriendsEventNextFrame(List<LeaderboardEntry> entries)
    {
        yield return null;
        OnFriendsLeaderboardLoaded?.Invoke(entries);
    }

    // ─────────────────────────────────────────────
    // Helpers
    // ─────────────────────────────────────────────

    private List<LeaderboardEntry> BuildEntriesFromPlayFab(
        List<PlayerLeaderboardEntry> playfabEntries, string localPlayFabId)
    {
        var result = new List<LeaderboardEntry>();

        foreach (var p in playfabEntries)
        {
            // Resolve avatar from AvatarManager cache (populated via FriendStatusFetch)
            string avatar = AvatarManager.Instance != null
                ? AvatarManager.Instance.GetCachedPlayerAvatar(p.PlayFabId) ?? string.Empty
                : string.Empty;

            result.Add(new LeaderboardEntry
            {
                playFabId    = p.PlayFabId,
                username     = p.DisplayName ?? "Player",
                avatarName   = avatar,
                totalXP      = p.StatValue,
                isLocalPlayer = p.PlayFabId == localPlayFabId
            });
        }

        // Assign 1-based display ranks with tie support
        AssignRanks(result);
        return result;
    }

    /// <summary>
    /// Assigns 1-based ranks. Ties share the same rank number, and the next
    /// unique rank skips accordingly (1, 2, 2, 4 …).
    /// Assumes the list is already sorted descending by totalXP.
    /// </summary>
    private void AssignRanks(List<LeaderboardEntry> entries)
    {
        for (int i = 0; i < entries.Count; i++)
        {
            if (i == 0 || entries[i].totalXP != entries[i - 1].totalXP)
                entries[i].rank = i + 1;
            else
                entries[i].rank = entries[i - 1].rank;
        }
    }
}
