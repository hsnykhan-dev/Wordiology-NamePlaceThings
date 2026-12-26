using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;
using Photon.Pun;

public class PhotonGameInviteManager : MonoBehaviour
{
    public static PhotonGameInviteManager Instance { get; private set; }
    
    public event Action<GameInvite> OnGameInviteReceived;
    public event Action<string> OnInviteFailed;
    public event Action OnInviteAccepted;
    
    private Dictionary<string, GameInvite> pendingInvites = new Dictionary<string, GameInvite>();
    private Dictionary<string, GameInvite> sentInvites = new Dictionary<string, GameInvite>();
    
    private const float POLL_INTERVAL = 3f;
    private float pollTimer = 0f;
    private bool isPolling = false;
    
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
    
    private IEnumerator Start()
    {
        yield return StartCoroutine(WaitForPlayFabAuthManager());
        
        if (PlayFabAuthManager.Instance != null && PlayFabAuthManager.Instance.IsAuthenticated)
        {
            isPolling = true;
        }
    }
    
    private IEnumerator WaitForPlayFabAuthManager()
    {
        float timeout = 10f;
        float elapsed = 0f;
        
        while (PlayFabAuthManager.Instance == null && elapsed < timeout)
        {
            yield return new WaitForSeconds(0.5f);
            elapsed += 0.5f;
        }
        
        if (PlayFabAuthManager.Instance == null)
        {
            Debug.LogError("PlayFabAuthManager not found after waiting!");
        }
    }
    
    private void Update()
    {
        if (isPolling && PlayFabAuthManager.Instance != null && PlayFabAuthManager.Instance.IsAuthenticated)
        {
            pollTimer += Time.deltaTime;
            
            if (pollTimer >= POLL_INTERVAL)
            {
                pollTimer = 0f;
                CheckForInvites();
                CheckForAcceptedInvites();
            }
        }
    }
    
    public void SendGameInvite(UserPublicProfile friend, GameDifficulty difficulty, int playerCount)
    {
        if (PlayFabAuthManager.Instance == null || !PlayFabAuthManager.Instance.IsAuthenticated)
        {
            Debug.LogError("Not authenticated!");
            OnInviteFailed?.Invoke("Not authenticated");
            return;
        }
        
        GameInvite invite = new GameInvite
        {
            senderId = PlayFabAuthManager.Instance.PlayFabId,
            senderUsername = PlayFabAuthManager.Instance.Username,
            senderDisplayId = PlayFabAuthManager.Instance.DisplayId,
            receiverId = friend.userId,
            receiverUsername = friend.username,
            difficulty = difficulty.ToString(),
            playerCount = playerCount,
            status = GameInviteStatus.Pending
        };
        
        var stats = PlayFabDataManager.Instance.GetCurrentStats();
        if (stats != null)
        {
            invite.senderRank = stats.rank;
            invite.senderRankTier = stats.rankTier;
        }
        
        string roomName = $"FriendMatch_{invite.inviteId}";
        invite.matchId = roomName;
        
        sentInvites[invite.inviteId] = invite;
        
        Debug.Log($"<color=cyan>Sending invite with room name: {invite.matchId}</color>");
        SaveInviteToPlayFab(invite);
    }
    
    private void SaveInviteToPlayFab(GameInvite invite)
    {
        string jsonData = JsonUtility.ToJson(invite);
        
        var request = new ExecuteCloudScriptRequest
        {
            FunctionName = "SendGameInvite",
            FunctionParameter = new
            {
                receiverId = invite.receiverId,
                inviteData = jsonData
            }
        };
        
        PlayFabClientAPI.ExecuteCloudScript(request,
            result =>
            {
                if (result.Error != null)
                {
                    Debug.LogError($"CloudScript Error sending invite: {result.Error.Error} - {result.Error.Message}");
                    OnInviteFailed?.Invoke(result.Error.Message);
                    return;
                }
                
                Debug.Log($"<color=lime>✓ Invite sent successfully to {invite.receiverUsername}</color>");
            },
            error =>
            {
                Debug.LogError($"Failed to send invite: {error.ErrorMessage}");
                OnInviteFailed?.Invoke(error.ErrorMessage);
            });
    }
    
    private void CheckForInvites()
    {
        if (PlayFabAuthManager.Instance == null) return;
        
        string playFabId = PlayFabAuthManager.Instance.PlayFabId;
        string key = $"GameInvite_{playFabId}";
        
        PlayFabClientAPI.GetUserData(new GetUserDataRequest { Keys = new List<string> { key } },
            result =>
            {
                if (result.Data != null && result.Data.ContainsKey(key))
                {
                    try
                    {
                        string jsonData = result.Data[key].Value;
                        GameInvite invite = JsonUtility.FromJson<GameInvite>(jsonData);
                        
                        if (!pendingInvites.ContainsKey(invite.inviteId))
                        {
                            pendingInvites[invite.inviteId] = invite;
                            OnGameInviteReceived?.Invoke(invite);
                            Debug.Log($"<color=lime>✓ New invite received from {invite.senderUsername}</color>");
                        }
                    }
                    catch (Exception e)
                    {
                        Debug.LogError($"Failed to parse invite: {e.Message}");
                    }
                }
            },
            error => { });
    }
    
    private void CheckForAcceptedInvites()
    {
        if (PlayFabAuthManager.Instance == null) return;
        
        string playFabId = PlayFabAuthManager.Instance.PlayFabId;
        string key = $"InviteAccepted_{playFabId}";
        
        PlayFabClientAPI.GetUserData(new GetUserDataRequest { Keys = new List<string> { key } },
            result =>
            {
                if (result.Data != null && result.Data.ContainsKey(key))
                {
                    try
                    {
                        string jsonData = result.Data[key].Value;
                        GameInvite acceptedInvite = JsonUtility.FromJson<GameInvite>(jsonData);
                        
                        Debug.Log($"<color=lime>🎉 {acceptedInvite.receiverUsername} accepted your invite!</color>");
                        
                        ClearAcceptedInviteData();
                        
                        OnInviteAccepted?.Invoke();
                        
                        AutoLoadGameForSender(acceptedInvite);
                    }
                    catch (Exception e)
                    {
                        Debug.LogError($"Failed to parse accepted invite: {e.Message}");
                    }
                }
            },
            error => { });
    }
    
    private void AutoLoadGameForSender(GameInvite invite)
{
    Debug.Log("<color=cyan>Auto-loading game for sender...</color>");
    
    PlayerPrefs.SetString("GameMode", "Friend");
    PlayerPrefs.SetString("Difficulty", invite.difficulty);
    PlayerPrefs.SetInt("PlayerCount", invite.playerCount);
    PlayerPrefs.SetString("OpponentId", invite.receiverId);
    PlayerPrefs.SetString("MatchId", invite.matchId);
    
    if (PhotonMatchManager.Instance != null)
        {
            // JoinMatchByRoomName no longer exists - use PhotonNetworkManager directly
            Debug.Log($"<color=cyan>Joining room: {invite.matchId}</color>");
        }

        GameDifficulty difficulty = ParseDifficulty(invite.difficulty);
        PhotonNetworkManager.Instance.JoinRoom(invite.matchId);

    
    StartCoroutine(WaitAndLoadScene());
}


private GameDifficulty ParseDifficulty(string difficultyStr)
{
    switch (difficultyStr.ToLower())
    {
        case "easy": return GameDifficulty.Easy;
        case "medium": return GameDifficulty.Medium;
        case "hard": return GameDifficulty.Hard;
        default: return GameDifficulty.Easy;
    }
}

private IEnumerator WaitAndLoadScene()
{
    float waitTime = 0f;
    float maxWait = 5f;
    
    while (!PhotonNetwork.InRoom && waitTime < maxWait)
    {
        yield return new WaitForSeconds(0.2f);
        waitTime += 0.2f;
    }
    
    if (PhotonNetwork.InRoom)
    {
        Debug.Log("<color=lime>✓ Sender joined room successfully!</color>");
        UnityEngine.SceneManagement.SceneManager.LoadScene("Loading Screen");
    }
    else
    {
        Debug.LogError("<color=red>Sender failed to join room!</color>");
    }
}

    
    public void AcceptInvite(GameInvite invite)
    {
        invite.status = GameInviteStatus.Accepted;
        
        PlayerPrefs.SetString("GameMode", "Friend");
        PlayerPrefs.SetString("Difficulty", invite.difficulty);
        PlayerPrefs.SetInt("PlayerCount", invite.playerCount);
        PlayerPrefs.SetString("OpponentId", invite.senderId);
        PlayerPrefs.SetString("MatchId", invite.matchId);
        
        NotifySenderInviteAccepted(invite);
        
        ClearInviteData();
    }
    
    public void RejectInvite(GameInvite invite)
    {
        if (pendingInvites.ContainsKey(invite.inviteId))
        {
            pendingInvites.Remove(invite.inviteId);
        }
        
        ClearInviteData();
        
        Debug.Log($"<color=yellow>Rejected invite from {invite.senderUsername}</color>");
    }
    
    private void NotifySenderInviteAccepted(GameInvite invite)
    {
        string jsonData = JsonUtility.ToJson(invite);
        
        var request = new ExecuteCloudScriptRequest
        {
            FunctionName = "NotifyInviteAccepted",
            FunctionParameter = new
            {
                senderId = invite.senderId,
                inviteData = jsonData
            }
        };
        
        PlayFabClientAPI.ExecuteCloudScript(request,
            result =>
            {
                if (result.Error != null)
                {
                    Debug.LogError($"CloudScript Error notifying sender: {result.Error.Message}");
                    return;
                }
                
                Debug.Log("<color=lime>✓ Sender notified of acceptance</color>");
            },
            error =>
            {
                Debug.LogError($"Failed to notify sender: {error.ErrorMessage}");
            });
    }
    
    private void ClearInviteData()
    {
        if (PlayFabAuthManager.Instance == null) return;
        
        string playFabId = PlayFabAuthManager.Instance.PlayFabId;
        string key = $"GameInvite_{playFabId}";
        
        var request = new UpdateUserDataRequest
        {
            Data = new Dictionary<string, string>
            {
                { key, null }
            }
        };
        
        PlayFabClientAPI.UpdateUserData(request,
            result => Debug.Log("Invite data cleared"),
            error => Debug.LogError($"Failed to clear invite: {error.ErrorMessage}"));
    }
    
    private void ClearAcceptedInviteData()
    {
        if (PlayFabAuthManager.Instance == null) return;
        
        string playFabId = PlayFabAuthManager.Instance.PlayFabId;
        string key = $"InviteAccepted_{playFabId}";
        
        var request = new UpdateUserDataRequest
        {
            Data = new Dictionary<string, string>
            {
                { key, null }
            }
        };
        
        PlayFabClientAPI.UpdateUserData(request,
            result => Debug.Log("Accepted invite data cleared"),
            error => Debug.LogError($"Failed to clear accepted invite: {error.ErrorMessage}"));
    }
    
    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
