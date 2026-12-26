using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;
using Photon.Pun;
using Photon.Realtime;

public class PlayFabInviteManager : MonoBehaviour
{
    public static PlayFabInviteManager Instance { get; private set; }
    
    public event Action<GameInvite> OnGameInviteReceived;
    public event Action<string> OnInviteFailed;
    public event Action<GameInvite> OnInviteTimeout;
    
    private Dictionary<string, GameInvite> pendingOutgoingInvites = new Dictionary<string, GameInvite>();
    private Dictionary<string, GameInvite> pendingIncomingInvites = new Dictionary<string, GameInvite>();
    private HashSet<string> processedInviteIds = new HashSet<string>();
    private RoomCreationData pendingRoomCreation;
    private string pendingRoomToJoin;
    
    private const float INVITE_POLL_INTERVAL = 1f;
    private const float INVITE_TIMEOUT_SECONDS = 30f;
    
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
        StartCoroutine(PollForInvites());
    }
    
    public void SendGameInvite(UserPublicProfile friend, GameDifficulty difficulty, int playerCount, string existingRoomName = null)
    {
        Debug.Log($"<color=cyan>═══ Sending invite to {friend.username} ═══</color>");
        
        if (!PlayFabAuthManager.Instance.IsAuthenticated)
        {
            Debug.LogError("Not authenticated!");
            OnInviteFailed?.Invoke("Not authenticated");
            return;
        }
        
        string roomName = string.IsNullOrEmpty(existingRoomName) 
            ? "Friend_" + Guid.NewGuid().ToString() 
            : existingRoomName;
        
        Debug.Log($"<color=yellow>• Room Name: {roomName} {(string.IsNullOrEmpty(existingRoomName) ? "(NEW)" : "(EXISTING)")}</color>");
        
        GameInvite invite = new GameInvite
        {
            senderId = PlayFabAuthManager.Instance.PlayFabId,
            senderUsername = PlayFabAuthManager.Instance.Username,
            receiverId = friend.userId,
            receiverUsername = friend.username,
            roomName = roomName,
            difficulty = difficulty.ToString(),
            playerCount = playerCount,
            bestOfThree = OnlineMatchSeries.IsActive && PhotonNetwork.CurrentRoom.Name == existingRoomName,
            status = GameInviteStatus.Pending
        };
        
        var stats = PlayFabDataManager.Instance.GetCurrentStats();
        if (stats != null)
        {
            invite.senderRank = stats.rank;
            invite.senderRankTier = stats.rankTier;
        }
        
        string inviteJson = JsonUtility.ToJson(invite);
        
        var request = new UpdateUserDataRequest
        {
            Data = new Dictionary<string, string>
            {
                { "Invite_" + friend.userId, inviteJson }
            },
            Permission = UserDataPermission.Public
        };
        
        PlayFabClientAPI.UpdateUserData(request,
            result => OnInviteSent(invite, difficulty, playerCount, !string.IsNullOrEmpty(existingRoomName)),
            error => OnInviteSendError(error, friend.username));
    }
    
    private void OnInviteSent(GameInvite invite, GameDifficulty difficulty, int playerCount, bool roomAlreadyCreated)
    {
        Debug.Log($"<color=lime>✓ Invite sent! RoomName={invite.roomName}</color>");
        
        pendingOutgoingInvites[invite.inviteId] = invite;
        
        PlayerPrefs.SetString("GameMode", "Friend");
        PlayerPrefs.SetString("Difficulty", invite.difficulty);
        PlayerPrefs.SetInt("PlayerCount", invite.playerCount);
        PlayerPrefs.SetString("OpponentId", invite.receiverId);
        PlayerPrefs.SetString("MatchId", invite.roomName);
        PlayerPrefs.Save();
        
        StartCoroutine(InviteTimeoutCoroutine(invite));

        if (roomAlreadyCreated)
            return;
        
        if (PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom.Name == "GLOBAL_LOBBY")
        {
            Debug.Log("<color=cyan>Sender: Leaving GLOBAL_LOBBY to create match room...</color>");
            
            pendingRoomCreation = new RoomCreationData
            {
                roomName = invite.roomName,
                difficulty = difficulty,
                playerCount = playerCount
            };
            
            PhotonNetworkManager.Instance.OnRoomLeft += OnSenderLeftRoom;
            PhotonNetworkManager.Instance.LeaveRoomWithoutAutoJoin();
        }
        else
        {
            Debug.Log($"<color=yellow>Not in GLOBAL_LOBBY (InRoom: {PhotonNetwork.InRoom}, Connected: {PhotonNetwork.IsConnectedAndReady}, InLobby: {PhotonNetwork.InLobby}). Waiting for connection...</color>");
            
            pendingRoomCreation = new RoomCreationData
            {
                roomName = invite.roomName,
                difficulty = difficulty,
                playerCount = playerCount
            };
            
            StartCoroutine(WaitForPhotonAndCreateRoom());
        }
    }
    
    private void OnSenderLeftRoom()
    {
        PhotonNetworkManager.Instance.OnRoomLeft -= OnSenderLeftRoom;
        
        if (pendingRoomCreation != null)
        {
            Debug.Log("<color=lime>✓ Sender left GLOBAL_LOBBY, waiting for lobby before creating room...</color>");
            StartCoroutine(WaitForLobbyAndCreateRoom());
        }
    }
    
    private IEnumerator WaitForLobbyAndCreateRoom()
    {
        float timeout = 10f;
        float elapsed = 0f;
        
        while (!PhotonNetwork.InLobby && elapsed < timeout)
        {
            yield return new WaitForSeconds(0.1f);
            elapsed += 0.1f;
        }
        
        if (PhotonNetwork.InLobby && pendingRoomCreation != null)
        {
            Debug.Log($"<color=lime>✓ Back in lobby! Creating room: {pendingRoomCreation.roomName}</color>");
            CreateMatchRoom(pendingRoomCreation.roomName, pendingRoomCreation.difficulty, pendingRoomCreation.playerCount);
            pendingRoomCreation = null;
        }
        else
        {
            Debug.LogError($"<color=red>Failed to rejoin lobby after leaving room! InLobby={PhotonNetwork.InLobby}, elapsed={elapsed:F1}s</color>");
            pendingRoomCreation = null;
        }
    }
    
    private void CreateMatchRoom(string roomName, GameDifficulty difficulty, int playerCount)
    {
        Debug.Log($"<color=cyan>SENDER: Creating match room via state controller: {roomName}</color>");
        Debug.Log($"<color=yellow>Photon State BEFORE CreateRoom: Connected={PhotonNetwork.IsConnected}, Ready={PhotonNetwork.IsConnectedAndReady}, InLobby={PhotonNetwork.InLobby}, InRoom={PhotonNetwork.InRoom}, State={PhotonNetwork.NetworkClientState}</color>");
        
        string opponentId = PlayerPrefs.GetString("OpponentId", "");
        
        if (PhotonMatchStateController.Instance != null)
        {
            PhotonMatchStateController.Instance.SenderCreateMatchRoom(opponentId, difficulty, playerCount, roomName);
        }
        else
        {
            Debug.LogError("<color=red>❌ PhotonMatchStateController.Instance is NULL!</color>");
        }
    }
    
    private IEnumerator WaitForPhotonAndCreateRoom()
    {
        Debug.Log($"<color=yellow>⏳ Waiting for Photon... [Connected: {PhotonNetwork.IsConnected}, InLobby: {PhotonNetwork.InLobby}, InRoom: {PhotonNetwork.InRoom}]</color>");
        
        float timeout = 30f;
        float elapsed = 0f;
        float lastLogTime = 0f;
        
        while (!PhotonNetwork.IsConnectedAndReady || !PhotonNetwork.InLobby || PhotonNetwork.InRoom)
        {
            yield return new WaitForSeconds(0.5f);
            elapsed += 0.5f;
            
            if (elapsed - lastLogTime >= 2f)
            {
                Debug.Log($"<color=cyan>⏳ Still waiting... [{elapsed:F1}s] Connected: {PhotonNetwork.IsConnected}, Ready: {PhotonNetwork.IsConnectedAndReady}, InLobby: {PhotonNetwork.InLobby}, InRoom: {PhotonNetwork.InRoom}</color>");
                lastLogTime = elapsed;
            }
            
            if (elapsed >= timeout)
            {
                Debug.LogError($"<color=red>❌ Photon connection timeout after {timeout}s! State: Connected={PhotonNetwork.IsConnected}, Ready={PhotonNetwork.IsConnectedAndReady}, InLobby={PhotonNetwork.InLobby}</color>");
                pendingRoomCreation = null;
                yield break;
            }
        }
        
        Debug.Log("<color=lime>✓ Photon ready! Now creating room...</color>");
        
        if (pendingRoomCreation != null)
        {
            CreateMatchRoom(pendingRoomCreation.roomName, pendingRoomCreation.difficulty, pendingRoomCreation.playerCount);
            pendingRoomCreation = null;
        }
    }
    
    private void OnInviteSendError(PlayFabError error, string friendUsername)
    {
        Debug.LogError($"<color=red>❌ Failed to send invite: {error.ErrorMessage}</color>");
        OnInviteFailed?.Invoke(error.ErrorMessage);
    }
    
    private IEnumerator InviteTimeoutCoroutine(GameInvite invite)
    {
        Debug.Log($"<color=yellow>⏱ Waiting {INVITE_TIMEOUT_SECONDS}s for {invite.receiverUsername}...</color>");
        
        yield return new WaitForSeconds(INVITE_TIMEOUT_SECONDS);
        
        if (pendingOutgoingInvites.ContainsKey(invite.inviteId))
        {
            Debug.LogWarning($"<color=red>⏱ Invite timed out!</color>");
            
            ClearInviteData("Invite_" + invite.receiverId);
            pendingOutgoingInvites.Remove(invite.inviteId);
            
            OnInviteTimeout?.Invoke(invite);
        }
    }
    
    private IEnumerator PollForInvites()
    {
        while (true)
        {
            yield return new WaitForSeconds(INVITE_POLL_INTERVAL);
            
            if (!PlayFabAuthManager.Instance.IsAuthenticated) continue;
            if (PlayFabFriendsManager.Instance == null) continue;
            
            var friends = PlayFabFriendsManager.Instance.GetFriendsList();
            if (friends == null || friends.Count == 0) continue;
            
            foreach (var friend in friends)
            {
                var request = new GetUserDataRequest
                {
                    PlayFabId = friend.playFabId,
                    Keys = new List<string> { "Invite_" + PlayFabAuthManager.Instance.PlayFabId }
                };
                
                PlayFabClientAPI.GetUserData(request,
                    result => OnFriendDataReceived(result, friend.playFabId),
                    error => { });
            }
        }
    }
    
    private void OnFriendDataReceived(GetUserDataResult result, string friendPlayFabId)
    {
        string inviteKey = "Invite_" + PlayFabAuthManager.Instance.PlayFabId;
        
        if (result.Data.ContainsKey(inviteKey))
        {
            string inviteJson = result.Data[inviteKey].Value;
            GameInvite invite = JsonUtility.FromJson<GameInvite>(inviteJson);
            
            if (invite.senderId == friendPlayFabId &&
                !pendingIncomingInvites.ContainsKey(invite.inviteId) &&
                !processedInviteIds.Contains(invite.inviteId))
            {
                pendingIncomingInvites[invite.inviteId] = invite;
                processedInviteIds.Add(invite.inviteId);
                
                Debug.Log($"<color=lime>✓ Received invite from {invite.senderUsername}!</color>");
                OnGameInviteReceived?.Invoke(invite);
                
                StartCoroutine(AutoRejectAfterTimeout(invite));
            }
        }
    }
    
    private IEnumerator AutoRejectAfterTimeout(GameInvite invite)
    {
        yield return new WaitForSeconds(INVITE_TIMEOUT_SECONDS + 5f);
        
        if (pendingIncomingInvites.ContainsKey(invite.inviteId))
        {
            Debug.LogWarning("<color=yellow>Auto-rejecting stale invite</color>");
            RejectInvite(invite);
        }
    }
    
    public void AcceptInvite(GameInvite invite)
    {
        Debug.Log($"<color=cyan>═══ Accepting invite from {invite.senderUsername} ═══</color>");
        
        invite.status = GameInviteStatus.Accepted;
        
        PlayerPrefs.SetString("GameMode", "Friend");
        PlayerPrefs.SetString("Difficulty", invite.difficulty);
        PlayerPrefs.SetInt("PlayerCount", invite.playerCount);
        PlayerPrefs.SetString("OpponentId", invite.senderId);
        PlayerPrefs.Save();
        
        if (pendingIncomingInvites.ContainsKey(invite.inviteId))
        {
            pendingIncomingInvites.Remove(invite.inviteId);
        }
        
        ClearInviteData("Invite_" + PlayFabAuthManager.Instance.PlayFabId);
        
        if (PhotonFriendInviteManager.Instance != null)
        {
            Debug.Log("<color=cyan>Delegating to PhotonFriendInviteManager...</color>");
            PhotonFriendInviteManager.Instance.AcceptInvite(invite);
        }
        else
        {
            Debug.LogError("<color=red>PhotonFriendInviteManager.Instance is null! Falling back to old flow...</color>");
            
            if (PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom.Name == "GLOBAL_LOBBY")
            {
                Debug.Log("<color=cyan>Receiver: Leaving GLOBAL_LOBBY to join match room...</color>");
                
                pendingRoomToJoin = invite.roomName;
                PhotonNetworkManager.Instance.OnRoomLeft += OnReceiverLeftRoom;
                PhotonNetworkManager.Instance.LeaveRoomWithoutAutoJoin();
            }
            else
            {
                Debug.Log($"<color=yellow>Not in GLOBAL_LOBBY (InRoom: {PhotonNetwork.InRoom}, Connected: {PhotonNetwork.IsConnectedAndReady}, InLobby: {PhotonNetwork.InLobby}). Waiting for connection...</color>");
                
                pendingRoomToJoin = invite.roomName;
                StartCoroutine(WaitForPhotonAndJoinRoom());
            }
        }
    }
    
    private IEnumerator WaitForPhotonAndJoinRoom()
    {
        Debug.Log($"<color=yellow>⏳ Waiting for Photon... [Connected: {PhotonNetwork.IsConnected}, InLobby: {PhotonNetwork.InLobby}, InRoom: {PhotonNetwork.InRoom}]</color>");
        
        float timeout = 30f;
        float elapsed = 0f;
        float lastLogTime = 0f;
        
        while (!PhotonNetwork.IsConnectedAndReady || !PhotonNetwork.InLobby || PhotonNetwork.InRoom)
        {
            yield return new WaitForSeconds(0.5f);
            elapsed += 0.5f;
            
            if (elapsed - lastLogTime >= 2f)
            {
                Debug.Log($"<color=cyan>⏳ Still waiting... [{elapsed:F1}s] Connected: {PhotonNetwork.IsConnected}, Ready: {PhotonNetwork.IsConnectedAndReady}, InLobby: {PhotonNetwork.InLobby}, InRoom: {PhotonNetwork.InRoom}</color>");
                lastLogTime = elapsed;
            }
            
            if (elapsed >= timeout)
            {
                Debug.LogError($"<color=red>❌ Photon connection timeout after {timeout}s! State: Connected={PhotonNetwork.IsConnected}, Ready={PhotonNetwork.IsConnectedAndReady}, InLobby={PhotonNetwork.InLobby}</color>");
                pendingRoomToJoin = null;
                yield break;
            }
        }
        
        Debug.Log("<color=lime>✓ Photon ready! Now joining room...</color>");
        
        if (!string.IsNullOrEmpty(pendingRoomToJoin))
        {
            PhotonNetworkManager.Instance.JoinRoom(pendingRoomToJoin);
            pendingRoomToJoin = null;
        }
    }
    
    private void OnReceiverLeftRoom()
    {
        PhotonNetworkManager.Instance.OnRoomLeft -= OnReceiverLeftRoom;
        
        if (!string.IsNullOrEmpty(pendingRoomToJoin))
        {
            Debug.Log($"<color=lime>✓ Receiver left GLOBAL_LOBBY, waiting for lobby before joining room...</color>");
            StartCoroutine(WaitForLobbyAndJoinRoom());
        }
    }
    
    private IEnumerator WaitForLobbyAndJoinRoom()
    {
        float timeout = 10f;
        float elapsed = 0f;
        
        while (!PhotonNetwork.InLobby && elapsed < timeout)
        {
            yield return new WaitForSeconds(0.1f);
            elapsed += 0.1f;
        }
        
        if (PhotonNetwork.InLobby && !string.IsNullOrEmpty(pendingRoomToJoin))
        {
            Debug.Log($"<color=lime>✓ Back in lobby! Joining room: {pendingRoomToJoin}</color>");
            PhotonNetworkManager.Instance.JoinRoom(pendingRoomToJoin);
            pendingRoomToJoin = null;
        }
        else
        {
            Debug.LogError($"<color=red>Failed to rejoin lobby after leaving room! InLobby={PhotonNetwork.InLobby}, elapsed={elapsed:F1}s</color>");
            pendingRoomToJoin = null;
        }
    }
    
    public void RejectInvite(GameInvite invite)
    {
        Debug.Log($"<color=yellow>Rejecting invite from {invite.senderUsername}</color>");
        
        if (pendingIncomingInvites.ContainsKey(invite.inviteId))
        {
            pendingIncomingInvites.Remove(invite.inviteId);
        }
        
        ClearInviteData("Invite_" + PlayFabAuthManager.Instance.PlayFabId);
    }
    
    private void ClearInviteData(string key)
    {
        var request = new UpdateUserDataRequest
        {
            KeysToRemove = new List<string> { key }
        };
        
        PlayFabClientAPI.UpdateUserData(request,
            result => Debug.Log($"<color=cyan>✓ Cleared invite data: {key}</color>"),
            error => Debug.LogWarning($"<color=yellow>Failed to clear data: {error.ErrorMessage}</color>"));
    }
    
    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
        
        if (PhotonNetworkManager.Instance != null)
        {
            PhotonNetworkManager.Instance.OnRoomLeft -= OnSenderLeftRoom;
            PhotonNetworkManager.Instance.OnRoomLeft -= OnReceiverLeftRoom;
        }
    }
}

public class RoomCreationData
{
    public string roomName;
    public GameDifficulty difficulty;
    public int playerCount;
}
