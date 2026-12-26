using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;
using Newtonsoft.Json;

public class PlayFabFriendsManager : MonoBehaviour
{
    public static PlayFabFriendsManager Instance { get; private set; }
    
    public event Action<List<FriendData>> OnFriendsListUpdated;
    public event Action<List<FriendRequest>> OnFriendRequestsUpdated;
    
    private const string FRIEND_REQUESTS_KEY = "FriendRequests";
    
    private int nextFriendsListRequest;
    private int publishedFriendsListRequest;

    private List<FriendData> friendsList = new List<FriendData>();
    private List<FriendRequest> incomingFriendRequests = new List<FriendRequest>();
    private List<FriendRequest> outgoingFriendRequests = new List<FriendRequest>();
    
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
    
    public Task<PublicPlayerProfile> SearchPlayerByDisplayId(string displayId)
    {
        var tcs = new TaskCompletionSource<PublicPlayerProfile>();
        
        Debug.Log($"<color=cyan>Searching for player with Display ID: {displayId}</color>");
        
        var request = new GetAccountInfoRequest
        {
            TitleDisplayName = displayId
        };
        
        PlayFabClientAPI.GetAccountInfo(request,
            result =>
            {
                if (result.AccountInfo != null)
                {
                    string playFabId = result.AccountInfo.PlayFabId;
                    Debug.Log($"<color=lime>✓ Found player: {playFabId}</color>");
                    LoadPublicProfileForSearch(playFabId, displayId, tcs);
                }
                else
                {
                    Debug.LogWarning($"Player not found with Display ID: {displayId}");
                    tcs.SetResult(null);
                }
            },
            error =>
            {
                Debug.LogWarning($"Search failed for Display ID '{displayId}'. Trying DisplayID from UserData...");
                SearchByUserData(displayId, tcs);
            });
        
        return tcs.Task;
    }

    public Task<PublicPlayerProfile> SearchPlayerByUsername(string username)
    {
        var tcs = new TaskCompletionSource<PublicPlayerProfile>();
    
        Debug.Log($"<color=cyan>Searching for player with username: {username}</color>");
    
        var request = new GetAccountInfoRequest
        {
            Username = username
        };
    
        PlayFabClientAPI.GetAccountInfo(request,
            result =>
            {
                if (result.AccountInfo != null)
                {
                    string playFabId = result.AccountInfo.PlayFabId;
                    Debug.Log($"<color=lime>✓ Found player by username: {playFabId}</color>");
                    LoadPublicProfileForSearch(playFabId, username, tcs);
                }
            else
                {
                    Debug.LogWarning($"Player not found with username: {username}");
                    tcs.SetResult(null);
                }
            },
            error =>
            {
                Debug.LogError($"Search failed for username '{username}': {error.ErrorMessage}");
                tcs.SetResult(null);
            });
    
        return tcs.Task;
    }

    
    private void SearchByUserData(string displayId, TaskCompletionSource<PublicPlayerProfile> tcs)
    {
        var request = new ExecuteCloudScriptRequest
        {
            FunctionName = "SearchPlayerByDisplayId",
            FunctionParameter = new { displayId = displayId }
        };
        
        PlayFabClientAPI.ExecuteCloudScript(request,
            result =>
            {
                if (result.FunctionResult != null)
                {
                    try
                    {
                        var resultString = result.FunctionResult.ToString();
                        var resultData = JsonConvert.DeserializeObject<Dictionary<string, object>>(resultString);
                        
                        if (resultData != null && resultData.ContainsKey("playFabId"))
                        {
                            string playFabId = resultData["playFabId"].ToString();
                            LoadPublicProfileForSearch(playFabId, displayId, tcs);
                        }
                        else
                        {
                            Debug.LogWarning($"Player not found with Display ID: {displayId}");
                            ShowSearchSuggestion(displayId);
                            tcs.SetResult(null);
                        }
                    }
                    catch (Exception e)
                    {
                        Debug.LogError($"Error parsing search result: {e.Message}");
                        ShowSearchSuggestion(displayId);
                        tcs.SetResult(null);
                    }
                }
                else
                {
                    Debug.LogWarning($"No player found with Display ID: {displayId}");
                    ShowSearchSuggestion(displayId);
                    tcs.SetResult(null);
                }
            },
            error =>
            {
                Debug.LogError($"Search failed: {error.ErrorMessage}");
                Debug.LogError($"<color=yellow>CloudScript is not set up. Player search by DisplayID requires CloudScript or exact username match.</color>");
                ShowSearchSuggestion(displayId);
                tcs.SetResult(null);
            });
    }
    
    private void ShowSearchSuggestion(string searchTerm)
    {
        Debug.Log($"<color=cyan>💡 Search Tips:</color>");
        Debug.Log($"  - Make sure the Display ID is correct (case-sensitive)");
        Debug.Log($"  - Try searching by exact username instead");
        Debug.Log($"  - The player must have set their DisplayID in their profile");
    }
    
    private void LoadPublicProfileForSearch(string playFabId, string displayId, TaskCompletionSource<PublicPlayerProfile> tcs)
    {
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
                    username = result.InfoResultPayload.PlayerProfile.DisplayName ?? "Player"
                };
                
                if (result.InfoResultPayload.UserData != null && 
                    result.InfoResultPayload.UserData.ContainsKey("DisplayID"))
                {
                    profile.displayId = result.InfoResultPayload.UserData["DisplayID"].Value;
                    
                    if (profile.displayId != displayId)
                    {
                        Debug.LogWarning($"DisplayID mismatch. Searched: {displayId}, Found: {profile.displayId}");
                        tcs.SetResult(null);
                        return;
                    }
                }
                else
                {
                    Debug.LogWarning($"Player {playFabId} doesn't have a DisplayID set");
                    profile.displayId = "N/A";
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
                
                Debug.Log($"<color=lime>✓ Profile loaded: {profile.username} (ID: {profile.displayId})</color>");
                tcs.SetResult(profile);
            },
            error =>
            {
                Debug.LogError($"Failed to load profile: {error.ErrorMessage}");
                tcs.SetResult(null);
            });
    }
    
    public Task<bool> SendFriendRequest(string friendPlayFabId, string friendUsername)
    {
        var tcs = new TaskCompletionSource<bool>();
        
        Debug.Log($"<color=cyan>═══ SEND FRIEND REQUEST DEBUG ═══</color>");
        Debug.Log($"Sender: {PlayFabAuthManager.Instance.Username} ({PlayFabAuthManager.Instance.PlayFabId})");
        Debug.Log($"Receiver: {friendUsername} ({friendPlayFabId})");
        
        if (PlayFabAuthManager.Instance.PlayFabId == friendPlayFabId)
        {
            Debug.LogWarning("Cannot send friend request to yourself");
            tcs.SetResult(false);
            return tcs.Task;
        }
        
        var stats = PlayFabDataManager.Instance?.GetCurrentStats();
        
        var functionParams = new
        {
            receiverId = friendPlayFabId,
            senderUsername = PlayFabAuthManager.Instance.Username ?? "Player",
            senderDisplayId = PlayFabAuthManager.Instance.DisplayId ?? "N/A",
            senderRank = stats?.rank ?? "Unranked",
            senderRankTier = stats?.rankTier ?? 0
        };
        
        Debug.Log($"CloudScript Parameters: {JsonConvert.SerializeObject(functionParams)}");
        
        var request = new ExecuteCloudScriptRequest
        {
            FunctionName = "SendFriendRequest",
            FunctionParameter = functionParams,
            GeneratePlayStreamEvent = true
        };
        
        PlayFabClientAPI.ExecuteCloudScript(request,
            result =>
            {
                Debug.Log($"<color=yellow>CloudScript Response Received</color>");
                Debug.Log($"FunctionResult: {(result.FunctionResult != null ? JsonConvert.SerializeObject(result.FunctionResult) : "NULL")}");
                
                if (result.Error != null)
                {
                    Debug.LogError($"CloudScript Error: {result.Error.Error}");
                    Debug.LogError($"Error Message: {result.Error.Message}");
                    Debug.LogError($"Stack Trace: {result.Error.StackTrace}");
                }
                
                if (result.Logs != null && result.Logs.Count > 0)
                {
                    Debug.Log($"<color=cyan>CloudScript Logs:</color>");
                    foreach (var log in result.Logs)
                    {
                        Debug.Log($"  [{log.Level}] {log.Message}");
                    }
                }
                
                if (result.FunctionResult != null)
                {
                    try
                    {
                        var resultJson = JsonConvert.SerializeObject(result.FunctionResult);
                        Debug.Log($"Parsed Result JSON: {resultJson}");
                        
                        var resultDict = JsonConvert.DeserializeObject<Dictionary<string, object>>(resultJson);
                        
                        if (resultDict != null && resultDict.ContainsKey("success"))
                        {
                            bool success = Convert.ToBoolean(resultDict["success"]);
                            Debug.Log($"Success: {success}");
                            
                            if (success)
                            {
                                Debug.Log($"<color=lime>✓ Friend request sent to {friendUsername}</color>");
                                
                                string requestId = resultDict.ContainsKey("requestId") ? resultDict["requestId"].ToString() : Guid.NewGuid().ToString();
                                
                                outgoingFriendRequests.Add(new FriendRequest
                                {
                                    senderId = PlayFabAuthManager.Instance.PlayFabId,
                                    senderUsername = PlayFabAuthManager.Instance.Username,
                                    receiverId = friendPlayFabId,
                                    receiverUsername = friendUsername,
                                    status = FriendRequestStatus.Pending,
                                    requestId = requestId
                                });
                                
                                tcs.SetResult(true);
                            }
                            else
                            {
                                string message = resultDict.ContainsKey("message") ? resultDict["message"].ToString() : "Unknown error";
                                Debug.LogWarning($"<color=yellow>Friend request failed: {message}</color>");
                                tcs.SetResult(false);
                            }
                        }
                        else
                        {
                            Debug.LogError("CloudScript response missing 'success' field");
                            tcs.SetResult(false);
                        }
                    }
                    catch (Exception e)
                    {
                        Debug.LogError($"<color=red>Error parsing CloudScript result: {e.Message}</color>");
                        Debug.LogError($"Stack: {e.StackTrace}");
                        tcs.SetResult(false);
                    }
                }
                else
                {
                    Debug.LogError("<color=red>CloudScript returned null FunctionResult</color>");
                    tcs.SetResult(false);
                }
                
                Debug.Log($"<color=cyan>═══ END DEBUG ═══</color>");
            },
            error =>
            {
                Debug.LogError($"<color=red>CloudScript execution failed!</color>");
                Debug.LogError($"Error: {error.Error}");
                Debug.LogError($"Message: {error.ErrorMessage}");
                Debug.LogError($"Details: {error.ErrorDetails}");
                Debug.LogError($"<color=yellow>Make sure 'SendFriendRequest' CloudScript is deployed as LIVE!</color>");
                tcs.SetResult(false);
            });
        
        return tcs.Task;
    }

    
    private void SaveFriendRequestToReceiver(FriendRequest request, TaskCompletionSource<bool> tcs)
    {
        var getRequest = new GetUserDataRequest
        {
            PlayFabId = request.receiverId,
            Keys = new List<string> { FRIEND_REQUESTS_KEY }
        };
        
        PlayFabClientAPI.GetUserData(getRequest,
            result =>
            {
                List<FriendRequest> existingRequests = new List<FriendRequest>();
                
                if (result.Data != null && result.Data.ContainsKey(FRIEND_REQUESTS_KEY))
                {
                    string jsonData = result.Data[FRIEND_REQUESTS_KEY].Value;
                    try
                    {
                        existingRequests = JsonConvert.DeserializeObject<List<FriendRequest>>(jsonData) ?? new List<FriendRequest>();
                    }
                    catch
                    {
                        existingRequests = new List<FriendRequest>();
                    }
                }
                
                bool alreadyExists = existingRequests.Exists(r => r.senderId == request.senderId && r.status == FriendRequestStatus.Pending);
                
                if (alreadyExists)
                {
                    Debug.LogWarning("Friend request already sent");
                    tcs.SetResult(false);
                    return;
                }
                
                existingRequests.Add(request);
                
                string updatedJson = JsonConvert.SerializeObject(existingRequests);
                
                var updateRequest = new UpdateUserDataRequest
                {
                    Data = new Dictionary<string, string>
                    {
                        { FRIEND_REQUESTS_KEY, updatedJson }
                    }
                };
                
                PlayFabClientAPI.UpdateUserData(updateRequest,
                    updateResult =>
                    {
                        Debug.Log($"<color=lime>✓ Friend request sent to {request.receiverUsername}</color>");
                        
                        outgoingFriendRequests.Add(request);
                        
                        tcs.SetResult(true);
                    },
                    error =>
                    {
                        Debug.LogError($"Failed to send friend request: {error.ErrorMessage}");
                        tcs.SetResult(false);
                    });
            },
            error =>
            {
                Debug.LogError($"Failed to get user data: {error.ErrorMessage}");
                tcs.SetResult(false);
            });
    }
    
    public void LoadFriendRequests()
    {
        Debug.Log($"<color=cyan>═══ LOADING FRIEND REQUESTS ═══</color>");
        Debug.Log($"Current Player: {PlayFabAuthManager.Instance.Username} ({PlayFabAuthManager.Instance.PlayFabId})");
        
        var request = new GetUserDataRequest
        {
            Keys = new List<string> { FRIEND_REQUESTS_KEY }
        };
        
        PlayFabClientAPI.GetUserData(request,
            result =>
            {
                Debug.Log($"<color=yellow>GetUserData Response Received</color>");
                
                incomingFriendRequests.Clear();
                
                if (result.Data != null && result.Data.Count > 0)
                {
                    Debug.Log($"Data keys found: {result.Data.Count}");
                    
                    if (result.Data.ContainsKey(FRIEND_REQUESTS_KEY))
                    {
                        string jsonData = result.Data[FRIEND_REQUESTS_KEY].Value;
                        Debug.Log($"FriendRequests JSON: {jsonData}");
                        
                        try
                        {
                            var requests = JsonConvert.DeserializeObject<List<FriendRequest>>(jsonData);
                            if (requests != null)
                            {
                                Debug.Log($"Total requests in JSON: {requests.Count}");
                                
                                incomingFriendRequests = requests.Where(r => r.status == FriendRequestStatus.Pending).ToList();
                                
                                Debug.Log($"<color=lime>✓ Pending requests: {incomingFriendRequests.Count}</color>");
                                foreach (var req in incomingFriendRequests)
                                {
                                    Debug.Log($"  - From: {req.senderUsername} ({req.senderId})");
                                }
                            }
                            else
                            {
                                Debug.LogWarning("Deserialized requests list is null");
                            }
                        }
                        catch (Exception e)
                        {
                            Debug.LogError($"Failed to parse friend requests: {e.Message}");
                        }
                    }
                    else
                    {
                        Debug.Log($"<color=yellow>No FriendRequests key found</color>");
                    }
                }
                else
                {
                    Debug.Log($"<color=yellow>No data returned</color>");
                }
                
                Debug.Log($"<color=cyan>Invoking OnFriendRequestsUpdated event with {incomingFriendRequests.Count} requests</color>");
                OnFriendRequestsUpdated?.Invoke(incomingFriendRequests);
                Debug.Log($"<color=cyan>═══ END LOADING ═══</color>");
            },
            error =>
            {
                Debug.LogError($"Failed to load friend requests: {error.ErrorMessage}");
                OnFriendRequestsUpdated?.Invoke(new List<FriendRequest>());
            });
    }

    
    public Task<bool> AcceptFriendRequest(FriendRequest request)
    {
        var tcs = new TaskCompletionSource<bool>();
        
        Debug.Log($"<color=cyan>Accepting friend request from {request.senderUsername} (ID: {request.senderId})...</color>");
        
        var cloudScriptRequest = new ExecuteCloudScriptRequest
        {
            FunctionName = "AcceptFriendRequest",
            FunctionParameter = new
            {
                senderId = request.senderId,
                receiverId = PlayFabAuthManager.Instance.PlayFabId,
                requestId = request.requestId
            }
        };
        
        PlayFabClientAPI.ExecuteCloudScript(cloudScriptRequest,
            result =>
            {
                Debug.Log($"<color=yellow>════════ CLOUDSCRIPT RESPONSE ════════</color>");
                Debug.Log($"FunctionResult: {result.FunctionResult}");
                Debug.Log($"Logs count: {result.Logs?.Count ?? 0}");
                
                if (result.Logs != null && result.Logs.Count > 0)
                {
                    Debug.Log("<color=cyan>CloudScript Logs:</color>");
                    foreach (var log in result.Logs)
                    {
                        Debug.Log($"  [{log.Level}] {log.Message}");
                    }
                }
                
                if (result.Error != null)
                {
                    Debug.LogError($"<color=red>CloudScript Error: {result.Error.Error}</color>");
                    Debug.LogError($"Message: {result.Error.Message}");
                    Debug.LogError($"StackTrace: {result.Error.StackTrace}");
                    tcs.SetResult(false);
                    return;
                }
                
                if (result.FunctionResult == null)
                {
                    Debug.LogError("<color=red>CloudScript returned null result (no error reported)</color>");
                    Debug.LogWarning("This usually means the CloudScript function didn't return anything or wasn't deployed to Live.");
                    tcs.SetResult(false);
                    return;
                }
                
                try
                {
                    var response = JsonConvert.DeserializeObject<Dictionary<string, object>>(result.FunctionResult.ToString());
                    
                    if (response != null && response.ContainsKey("success") && (bool)response["success"])
                    {
                        Debug.Log($"<color=lime>✓ Accepted friend request! You and {request.senderUsername} are now friends.</color>");
                        
                        LoadFriendsList();
                        LoadFriendRequests();
                        tcs.SetResult(true);
                    }
                    else
                    {
                        string error = response != null && response.ContainsKey("error") 
                            ? response["error"].ToString() 
                            : "Unknown error";
                        Debug.LogError($"CloudScript failed: {error}");
                        tcs.SetResult(false);
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogError($"Failed to parse CloudScript response: {ex.Message}");
                    Debug.LogError($"Raw FunctionResult: {result.FunctionResult}");
                    tcs.SetResult(false);
                }
                
                Debug.Log($"<color=yellow>════════ END RESPONSE ════════</color>");
            },
            error =>
            {
                Debug.LogError($"Failed to call CloudScript: {error.ErrorMessage}");
                Debug.LogError($"Error: {error.Error}");
                tcs.SetResult(false);
            });
        
        return tcs.Task;
    }

    
    public Task<bool> RejectFriendRequest(FriendRequest request)
    {
        var tcs = new TaskCompletionSource<bool>();
        
        Debug.Log($"<color=yellow>Rejected friend request from {request.senderUsername}</color>");
        
        RemoveFriendRequest(request.requestId, () =>
        {
            LoadFriendRequests();
            tcs.SetResult(true);
        });
        
        return tcs.Task;
    }
    
    private void RemoveFriendRequest(string requestId, Action onComplete)
    {
        var getRequest = new GetUserDataRequest
        {
            Keys = new List<string> { FRIEND_REQUESTS_KEY }
        };
        
        PlayFabClientAPI.GetUserData(getRequest,
            result =>
            {
                List<FriendRequest> requests = new List<FriendRequest>();
                
                if (result.Data != null && result.Data.ContainsKey(FRIEND_REQUESTS_KEY))
                {
                    string jsonData = result.Data[FRIEND_REQUESTS_KEY].Value;
                    try
                    {
                        requests = JsonConvert.DeserializeObject<List<FriendRequest>>(jsonData) ?? new List<FriendRequest>();
                    }
                    catch { }
                }
                
                requests.RemoveAll(r => r.requestId == requestId);
                
                string updatedJson = JsonConvert.SerializeObject(requests);
                
                var updateRequest = new UpdateUserDataRequest
                {
                    Data = new Dictionary<string, string>
                    {
                        { FRIEND_REQUESTS_KEY, updatedJson }
                    }
                };
                
                PlayFabClientAPI.UpdateUserData(updateRequest,
                    updateResult =>
                    {
                        onComplete?.Invoke();
                    },
                    error =>
                    {
                        Debug.LogError($"Failed to remove friend request: {error.ErrorMessage}");
                        onComplete?.Invoke();
                    });
            },
            error =>
            {
                Debug.LogError($"Failed to get user data: {error.ErrorMessage}");
                onComplete?.Invoke();
            });
    }
    
    private bool IsRequestExpired(FriendRequest request)
    {
        long currentTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        return currentTime > request.expiresAt;
    }
    
    public Task<bool> AddFriend(string friendPlayFabId)
    {
        return SendFriendRequest(friendPlayFabId, "Player");
    }
    
    public Task<bool> RemoveFriend(string friendPlayFabId)
    {
        var tcs = new TaskCompletionSource<bool>();
        
        var request = new RemoveFriendRequest
        {
            FriendPlayFabId = friendPlayFabId
        };
        
        PlayFabClientAPI.RemoveFriend(request,
            result =>
            {
                Debug.Log("<color=yellow>Friend removed</color>");
                LoadFriendsList();
                tcs.SetResult(true);
            },
            error =>
            {
                Debug.LogError($"Failed to remove friend: {error.ErrorMessage}");
                tcs.SetResult(false);
            });
        
        return tcs.Task;
    }
    
    public void LoadFriendsList()
    {
        Debug.Log("<color=cyan>Loading friends list with online status...</color>");

        int request = ++nextFriendsListRequest;
        var friendsRequest = new GetFriendsListRequest
        {
            ProfileConstraints = new PlayerProfileViewConstraints
            {
                ShowDisplayName = true,
                ShowAvatarUrl = true,
                ShowStatistics = true
            }
        };

        PlayFabClientAPI.GetFriendsList(friendsRequest, async result =>
        {
            var refreshedFriends = new List<FriendData>();
            var refreshedRequests = new List<FriendRequest>();
            Debug.Log($"<color=yellow>Fetched {result.Friends.Count} friends, checking online status...</color>");

            foreach (var friend in result.Friends)
            {
                bool isPendingRequest = friend.Tags != null && friend.Tags.Contains("pending_request");
                var friendData = new FriendData
                {
                    playFabId = friend.FriendPlayFabId,
                    username = friend.Profile?.DisplayName ?? "Player"
                };

                if (friend.Profile?.Statistics != null)
                {
                    foreach (var stat in friend.Profile.Statistics)
                    {
                        if (stat.Name == "Level")
                            friendData.level = stat.Value;
                        else if (stat.Name == "RankTier")
                        {
                            friendData.rankTier = stat.Value;
                            friendData.rank = GetRankFromTier(stat.Value);
                        }
                    }
                }

                if (isPendingRequest)
                {
                    refreshedRequests.Add(new FriendRequest
                    {
                        senderId = friend.FriendPlayFabId,
                        senderUsername = friendData.username,
                        receiverId = PlayFabAuthManager.Instance.PlayFabId,
                        status = FriendRequestStatus.Pending
                    });
                }
                else
                {
                    refreshedFriends.Add(friendData);
                }
            }

            await FetchFriendsOnlineStatus(refreshedFriends);
            if (request < publishedFriendsListRequest) return;

            publishedFriendsListRequest = request;
            friendsList.Clear();
            friendsList.AddRange(refreshedFriends);
            incomingFriendRequests.Clear();
            incomingFriendRequests.AddRange(refreshedRequests);
            OnFriendsListUpdated?.Invoke(friendsList);

            if (PhotonFriendInviteManager.Instance != null)
            {
                var profiles = refreshedFriends.Select(friend => new UserPublicProfile
                {
                    userId = friend.playFabId,
                    username = friend.username,
                    displayId = friend.displayId,
                    avatarName = friend.avatarName,
                    level = friend.level,
                    rank = friend.rank,
                    rankTier = friend.rankTier,
                    isOnline = friend.isOnline
                }).ToList();
                PhotonFriendInviteManager.Instance.SetFriendsList(profiles);
            }

            Debug.Log($"<color=cyan>✓ Loaded {friendsList.Count} friends and {incomingFriendRequests.Count} requests</color>");
        },
        error => Debug.LogError($"Failed to load friends list: {error.ErrorMessage}"));
    }

    public Task FetchFriendsOnlineStatus() => FetchFriendsOnlineStatus(friendsList);

    private Task FetchFriendsOnlineStatus(IEnumerable<FriendData> friends) =>
        Task.WhenAll(friends.Select(FetchSingleFriendOnlineStatus));

    private Task FetchSingleFriendOnlineStatus(FriendData friend)
    {
        var tcs = new TaskCompletionSource<bool>();
        
        var request = new GetUserDataRequest
        {
            PlayFabId = friend.playFabId,
            Keys = new List<string> { "LastSeen", "IsOnline", "SelectedAvatar", "TotalXP" }
        };
        
        PlayFabClientAPI.GetUserData(request,
            result =>
            {
                // --- Avatar ---
                if (result.Data != null && result.Data.ContainsKey("SelectedAvatar"))
                {
                    friend.avatarName = result.Data["SelectedAvatar"].Value;
                    
                    if (AvatarManager.Instance != null)
                        AvatarManager.Instance.CachePlayerAvatar(friend.playFabId, friend.avatarName);
                }
                
                // --- TotalXP (for Friends leaderboard) ---
                if (result.Data != null && result.Data.ContainsKey("TotalXP"))
                {
                    if (int.TryParse(result.Data["TotalXP"].Value, out int xp))
                        friend.totalXP = xp;
                }
                
                // --- Online status ---
                bool isOnlineFlagSet = false;
                
                if (result.Data != null && result.Data.ContainsKey("IsOnline"))
                {
                    string isOnlineStr = result.Data["IsOnline"].Value;
                    if (isOnlineStr == "false")
                    {
                        friend.isOnline = false;
                        Debug.Log($"<color=red>{friend.username}: IsOnline flag = false → OFFLINE</color>");
                        tcs.SetResult(true);
                        return;
                    }
                    isOnlineFlagSet = isOnlineStr == "true";
                }
                
                if (result.Data != null && result.Data.ContainsKey("LastSeen"))
                {
                    string lastSeenStr = result.Data["LastSeen"].Value;
                    
                    if (long.TryParse(lastSeenStr, out long lastSeenTimestamp))
                    {
                        long currentTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                        long timeDiff = currentTime - lastSeenTimestamp;
                        
                        friend.isOnline = isOnlineFlagSet && timeDiff < 150;
                        
                        Debug.Log($"<color=yellow>{friend.username}: LastSeen {timeDiff}s ago, Flag={isOnlineFlagSet} → {(friend.isOnline ? "ONLINE" : "OFFLINE")}</color>");
                    }
                }
                else
                {
                    Debug.LogWarning($"{friend.username} has no LastSeen data");
                    friend.isOnline = false;
                }
                
                tcs.SetResult(true);
            },
            error =>
            {
                Debug.LogWarning($"Failed to get online status for {friend.username}: {error.ErrorMessage}");
                friend.isOnline = false;
                tcs.SetResult(false);
            });
        
        return tcs.Task;
    }
    
    public List<FriendData> GetFriendsList() => friendsList;
    
    public List<FriendRequest> GetIncomingFriendRequests() => incomingFriendRequests;
    
    public List<FriendRequest> GetOutgoingFriendRequests() => outgoingFriendRequests;
    
    private string GetRankFromTier(int tier)
    {
        if (tier < 10) return "Bronze";
        if (tier < 20) return "Silver";
        if (tier < 30) return "Gold";
        if (tier < 40) return "Platinum";
        return "Diamond";
    }
    
    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    
}
