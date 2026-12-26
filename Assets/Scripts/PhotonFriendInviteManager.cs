using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using ExitGames.Client.Photon;

public class PhotonFriendInviteManager : MonoBehaviourPunCallbacks
{
    public static PhotonFriendInviteManager Instance { get; private set; }
    
    public event Action<GameInvite> OnGameInviteReceived;
    public event Action<string> OnInviteFailed;
    public event Action<GameInvite> OnInviteAccepted;
    public event Action<GameInvite> OnInviteRejected;
    public event Action<GameInvite> OnInviteTimeout;
    
    private Dictionary<string, GameInvite> pendingInvites = new Dictionary<string, GameInvite>();
    private Dictionary<string, FriendInfo> onlineFriends = new Dictionary<string, FriendInfo>();
    private List<string> friendUserIds = new List<string>();
    private Dictionary<string, UserPublicProfile> friendProfiles = new Dictionary<string, UserPublicProfile>();
    private Dictionary<string, Coroutine> inviteTimeouts = new Dictionary<string, Coroutine>();
    
    private const float FRIEND_UPDATE_INTERVAL = 5f;
    private const float INVITE_TIMEOUT_SECONDS = 30f;
    private float friendUpdateTimer = 0f;

    private Dictionary<string, MultiPlayerInvite> activeMultiPlayerInvites = new Dictionary<string, MultiPlayerInvite>();

    public event Action<MultiPlayerInvite> OnMultiPlayerInviteComplete;

    // Stored invite waiting to notify sender once receiver has joined the match room
    private GameInvite pendingAcceptedInvite;

    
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
        if (PhotonNetwork.IsConnected)
        {
            UpdateFriendList();
        }
    }
    
    private void Update()
    {
        if (PhotonNetwork.IsConnected && 
            PhotonNetwork.NetworkClientState == ClientState.JoinedLobby &&
            PhotonNetwork.InLobby)
        {
            friendUpdateTimer += Time.deltaTime;
            
            if (friendUpdateTimer >= FRIEND_UPDATE_INTERVAL)
            {
                friendUpdateTimer = 0f;
                UpdateFriendList();
            }
        }
    }
    
    public void SetFriendsList(List<UserPublicProfile> friends)
    {
        friendUserIds.Clear();
        friendProfiles.Clear();
        
        foreach (var friend in friends)
        {
            string photonUserId = GetPhotonUserId(friend.userId);
            friendUserIds.Add(photonUserId);
            friendProfiles[friend.userId] = friend;
        }
        
        UpdateFriendList();
    }
    
    private void UpdateFriendList()
    {
        if (friendUserIds.Count > 0 && 
            PhotonNetwork.IsConnectedAndReady && 
            PhotonNetwork.NetworkClientState == ClientState.JoinedLobby &&
            PhotonNetwork.InLobby)
        {
            PhotonNetwork.FindFriends(friendUserIds.ToArray());
        }
    }
    
    public override void OnFriendListUpdate(List<FriendInfo> friendList)
    {
        onlineFriends.Clear();
        
        foreach (var friend in friendList)
        {
            onlineFriends[friend.UserId] = friend;
        }
    }
    
    public void SendGameInvite(UserPublicProfile friend, GameDifficulty difficulty, int playerCount)
    {
        Debug.Log($"<color=cyan>═══ SENDER: Sending invite to {friend.username} ═══</color>");
        
        if (!PhotonNetwork.IsConnected)
        {
            Debug.LogError("Not connected to Photon!");
            OnInviteFailed?.Invoke("Not connected to Photon");
            return;
        }
        
        if (!PhotonNetwork.InLobby)
        {
            Debug.LogError("<color=red>❌ Cannot send invite - not in lobby!</color>");
            OnInviteFailed?.Invoke("Not in lobby");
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
        
        string photonFriendId = GetPhotonUserId(friend.userId);
        bool isPhotonOnline = onlineFriends.ContainsKey(photonFriendId) && onlineFriends[photonFriendId].IsOnline;
        bool isPlayFabOnline = friend.isOnline;
        
        if (!isPhotonOnline && !isPlayFabOnline)
        {
            Debug.LogWarning($"<color=red>❌ Friend {friend.username} is offline!</color>");
            OnInviteFailed?.Invoke("Friend is offline");
            return;
        }
        
        string roomName = "Friend_" + Guid.NewGuid().ToString().Substring(0, 8);
        invite.matchId = roomName;
        
        SendInviteWhileInGlobalLobby(invite, friend, difficulty, playerCount);
    }
    
    private void SendInviteWhileInGlobalLobby(GameInvite invite, UserPublicProfile friend, GameDifficulty difficulty, int playerCount)
    {
        Debug.Log($"<color=cyan>═══ SENDER: Sending invite to {friend.username} (STAYING in GLOBAL_LOBBY) ═══</color>");
        
        if (!PhotonNetwork.InRoom || PhotonNetwork.CurrentRoom.Name != "GLOBAL_LOBBY")
        {
            Debug.LogError("<color=red>❌ SENDER: Not in GLOBAL_LOBBY! Cannot send invite.</color>");
            OnInviteFailed?.Invoke("Not in GLOBAL_LOBBY");
            return;
        }
        
        string inviteJson = JsonUtility.ToJson(invite);
        
        RaiseEventOptions options = new RaiseEventOptions
        {
            Receivers = ReceiverGroup.All
        };
        
        ExitGames.Client.Photon.Hashtable eventData = new ExitGames.Client.Photon.Hashtable
        {
            { "inviteData", inviteJson },
            { "receiverId", invite.receiverId }
        };
        
        bool eventSent = PhotonNetwork.RaiseEvent(
            1,
            eventData,
            options,
            ExitGames.Client.Photon.SendOptions.SendReliable
        );
        
        if (!eventSent)
        {
            Debug.LogError("<color=red>❌ SENDER: Failed to send invite event!</color>");
            OnInviteFailed?.Invoke("Failed to send event");
            return;
        }
        
        Debug.Log($"<color=lime>✓ SENDER: Invite sent! Room={invite.matchId}, WAITING in GLOBAL_LOBBY for {friend.username} to accept...</color>");
        
        PlayerPrefs.SetString("PendingInvite_" + invite.inviteId, inviteJson);
        PlayerPrefs.SetString("GameMode", "Friend");
        PlayerPrefs.SetString("Difficulty", invite.difficulty);
        PlayerPrefs.SetInt("PlayerCount", invite.playerCount);
        PlayerPrefs.SetString("OpponentId", friend.userId);
        PlayerPrefs.SetString("MatchId", invite.matchId);
        PlayerPrefs.Save();
        
        pendingInvites[invite.inviteId] = invite;
        
        Coroutine timeoutCoroutine = StartCoroutine(InviteTimeoutCoroutine(invite));
        inviteTimeouts[invite.inviteId] = timeoutCoroutine;
    }
    
    public void CancelInvite(GameInvite invite)
    {
        if (invite == null)
        {
            Debug.LogWarning("CancelInvite: invite is null");
            return;
        }
        
        Debug.Log($"<color=yellow>🚫 SENDER: Cancelling invite {invite.inviteId}</color>");
        
        CancelInviteTimeout(invite.inviteId);
        
        if (pendingInvites.ContainsKey(invite.inviteId))
        {
            pendingInvites.Remove(invite.inviteId);
        }
        
        PlayerPrefs.DeleteKey("PendingInvite_" + invite.inviteId);
        PlayerPrefs.Save();
        
        RaiseEventOptions options = new RaiseEventOptions
        {
            Receivers = ReceiverGroup.All
        };
        
        ExitGames.Client.Photon.Hashtable eventData = new ExitGames.Client.Photon.Hashtable
        {
            { "inviteId", invite.inviteId },
            { "receiverId", invite.receiverId }
        };
        
        PhotonNetwork.RaiseEvent(
            4,
            eventData,
            options,
            ExitGames.Client.Photon.SendOptions.SendReliable
        );
        
        Debug.Log($"<color=lime>✓ SENDER: Invite cancelled event sent</color>");
    }
    
    private IEnumerator JoinMatchRoomAfterAcceptance(GameInvite invite)
    {
        Debug.Log($"<color=cyan>HOST: Starting match room creation...</color>");
        
        PhotonNetworkManager.Instance?.LeaveRoomWithoutAutoJoin();
        
        bool leftRoom = false;
        System.Action onLeftRoom = null;
        onLeftRoom = () =>
        {
            PhotonNetworkManager.Instance.OnRoomLeft -= onLeftRoom;
            leftRoom = true;
        };
        PhotonNetworkManager.Instance.OnRoomLeft += onLeftRoom;
        
        float timeout = 10f;
        float elapsed = 0f;
        while (!leftRoom && elapsed < timeout)
        {
            yield return new WaitForSeconds(0.1f);
            elapsed += 0.1f;
        }
        
        if (!leftRoom)
        {
            Debug.LogError("<color=red>❌ HOST: Failed to leave GLOBAL_LOBBY!</color>");
            yield break;
        }
        
        Debug.Log("<color=cyan>✓ HOST: Left GLOBAL_LOBBY, joining lobby...</color>");
        
        PhotonNetwork.JoinLobby();
        
        bool joinedLobby = false;
        System.Action onJoinedLobby = null;
        onJoinedLobby = () =>
        {
            PhotonNetworkManager.Instance.OnLobbyJoined -= onJoinedLobby;
            joinedLobby = true;
        };
        PhotonNetworkManager.Instance.OnLobbyJoined += onJoinedLobby;
        
        elapsed = 0f;
        while (!joinedLobby && elapsed < timeout)
        {
            yield return new WaitForSeconds(0.1f);
            elapsed += 0.1f;
        }
        
        if (!joinedLobby || !PhotonNetwork.InLobby)
        {
            Debug.LogError("<color=red>❌ HOST: Failed to rejoin lobby!</color>");
            yield break;
        }
        
        Debug.Log($"<color=cyan>✓ HOST: In lobby, creating match room: {invite.matchId}...</color>");
        
        PhotonMatchStateController.Instance?.SenderCreateMatchRoom(
            invite.receiverId,
            ParseDifficulty(invite.difficulty),
            invite.playerCount,
            invite.matchId
        );
    }
    
    private IEnumerator InviteTimeoutCoroutine(GameInvite invite)
    {
        Debug.Log($"<color=yellow>⏱ SENDER: Waiting {INVITE_TIMEOUT_SECONDS}s for {invite.receiverUsername} to accept...</color>");
        
        yield return new WaitForSeconds(INVITE_TIMEOUT_SECONDS);
        
        Debug.LogWarning($"<color=red>⏱ SENDER: Invite timed out!</color>");
        
        inviteTimeouts.Remove(invite.inviteId);
        OnInviteTimeout?.Invoke(invite);
        
        PlayerPrefs.DeleteKey("PendingInvite_" + invite.inviteId);
    }
    
    private void CancelInviteTimeout(string inviteId)
    {
        if (inviteTimeouts.ContainsKey(inviteId))
        {
            StopCoroutine(inviteTimeouts[inviteId]);
            inviteTimeouts.Remove(inviteId);
            Debug.Log($"<color=lime>✓ Cancelled timeout for invite: {inviteId}</color>");
        }
    }
    
    public override void OnEnable()
    {
        base.OnEnable();
        PhotonNetwork.NetworkingClient.EventReceived += OnPhotonEvent;
        Debug.Log("<color=cyan>PhotonFriendInviteManager: Event callback registered</color>");
    }
    
    public override void OnDisable()
    {
        base.OnDisable();
        if (PhotonNetwork.NetworkingClient != null)
        {
            PhotonNetwork.NetworkingClient.EventReceived -= OnPhotonEvent;
        }
        Debug.Log("<color=cyan>PhotonFriendInviteManager: Event callback unregistered</color>");
    }
    
    private void OnPhotonEvent(ExitGames.Client.Photon.EventData photonEvent)
    {
        byte eventCode = photonEvent.Code;
        
        // EVENT CODE 1: Invite received
        if (eventCode == 1)
        {
            ExitGames.Client.Photon.Hashtable data = (ExitGames.Client.Photon.Hashtable)photonEvent.CustomData;
            
            if (data.ContainsKey("inviteData") && data.ContainsKey("receiverId"))
            {
                string receiverId = (string)data["receiverId"];
                
                if (receiverId == PlayFabAuthManager.Instance.PlayFabId)
                {
                    string inviteJson = (string)data["inviteData"];
                    GameInvite invite = JsonUtility.FromJson<GameInvite>(inviteJson);
                    
                    Debug.Log($"<color=lime>✓ RECEIVER: Received invite from {invite.senderUsername}!</color>");
                    
                    pendingInvites[invite.inviteId] = invite;
                    OnGameInviteReceived?.Invoke(invite);
                }
            }
        }
        
        // EVENT CODE 2: Invite accepted (unified for 2-4 players)
        else if (eventCode == 2)
        {
            ExitGames.Client.Photon.Hashtable data = (ExitGames.Client.Photon.Hashtable)photonEvent.CustomData;
            
            if (data.ContainsKey("inviteData") && data.ContainsKey("senderId"))
            {
                string senderId = (string)data["senderId"];
                
                if (senderId == PlayFabAuthManager.Instance.PlayFabId)
                {
                    string inviteJson = (string)data["inviteData"];
                    GameInvite invite = JsonUtility.FromJson<GameInvite>(inviteJson);
                    string joinedPlayerId = data.ContainsKey("joinedPlayerId") ? (string)data["joinedPlayerId"] : invite.receiverId;
                    int playerCount = data.ContainsKey("playerCount") ? (int)data["playerCount"] : 2;
                    
                    Debug.Log($"<color=lime>✓ SENDER: Player {joinedPlayerId} ACCEPTED ({playerCount} player match)!</color>");
                    
                    CancelInviteTimeout(invite.inviteId);
                    OnInviteAccepted?.Invoke(invite);
                    
                    UserPublicProfile receiverProfile = null;
                    if (PlayFabFriendsManager.Instance != null)
                    {
                        var friend = PlayFabFriendsManager.Instance.GetFriendsList()?.Find(f => f.playFabId == joinedPlayerId);
                        if (friend != null)
                        {
                            receiverProfile = new UserPublicProfile
                            {
                                userId = friend.playFabId,
                                username = friend.username,
                                displayId = friend.displayId,
                                rank = friend.rank,
                                rankTier = friend.rankTier,
                                avatarName = friend.avatarName
                            };
                            
                            invite.receiverId = receiverProfile.userId;
                            invite.receiverUsername = receiverProfile.username;
                        }
                    }
                    
                    // If the avatar name wasn't in the local friends cache, use the one the
                    // receiver included directly in the event payload.
                    if (receiverProfile != null && string.IsNullOrEmpty(receiverProfile.avatarName))
                    {
                        string payloadAvatar = data.ContainsKey("receiverAvatarName") ? (string)data["receiverAvatarName"] : string.Empty;
                        receiverProfile.avatarName = payloadAvatar;
                    }
                    else if (receiverProfile == null)
                    {
                        // Build a minimal profile from the payload so the UI slot still fills in
                        string payloadAvatar = data.ContainsKey("receiverAvatarName") ? (string)data["receiverAvatarName"] : string.Empty;
                        receiverProfile = new UserPublicProfile
                        {
                            userId = joinedPlayerId,
                            username = invite.receiverUsername ?? "Player",
                            avatarName = payloadAvatar
                        };
                    }
                    
                    // Cache the avatar so other UI components can reuse it without extra fetches
                    if (!string.IsNullOrEmpty(receiverProfile.avatarName) && AvatarManager.Instance != null)
                        AvatarManager.Instance.CachePlayerAvatar(joinedPlayerId, receiverProfile.avatarName);
                    
                    // Update sender's lobby UI for all player counts
                    if (FriendInviteLobbyManager.Instance != null && receiverProfile != null)
                    {
                        FriendInviteLobbyManager.Instance.OnPlayerJoined(joinedPlayerId, receiverProfile);
                    }
                    
                    SendInviteConsumedEvent(invite.inviteId);
                }
            }
        }
        
        // EVENT CODE 3: Invite rejected
        else if (eventCode == 3)
        {
            ExitGames.Client.Photon.Hashtable data = (ExitGames.Client.Photon.Hashtable)photonEvent.CustomData;
            
            if (data.ContainsKey("inviteData") && data.ContainsKey("receiverId"))
            {
                string senderId = (string)data["senderId"];
                string receiverId = (string)data["receiverId"];
                
                if (senderId == PlayFabAuthManager.Instance.PlayFabId)
                {
                    string inviteJson = (string)data["inviteData"];
                    GameInvite invite = JsonUtility.FromJson<GameInvite>(inviteJson);
                    
                    Debug.LogWarning($"<color=yellow>✗ SENDER: {invite.receiverUsername} REJECTED</color>");
                    
                    CancelInviteTimeout(invite.inviteId);
                    OnInviteRejected?.Invoke(invite);
                    
                    string receiverUsername = invite.receiverUsername;
                    if (PlayFabFriendsManager.Instance != null)
                    {
                        var friend = PlayFabFriendsManager.Instance.GetFriendsList()?.Find(f => f.playFabId == receiverId);
                        if (friend != null)
                            receiverUsername = friend.username;
                    }
                    
                    if (FriendInviteLobbyManager.Instance != null)
                    {
                        FriendInviteLobbyManager.Instance.OnInviteRejected(receiverId, receiverUsername);
                    }
                }
            }
        }
        
        // EVENT CODE 4: Invite cancelled
        else if (eventCode == 4)
        {
            ExitGames.Client.Photon.Hashtable data = (ExitGames.Client.Photon.Hashtable)photonEvent.CustomData;
            
            if (data.ContainsKey("inviteId") && data.ContainsKey("receiverId"))
            {
                string inviteId = (string)data["inviteId"];
                string receiverId = (string)data["receiverId"];
                
                if (receiverId == PlayFabAuthManager.Instance.PlayFabId)
                {
                    Debug.Log($"<color=yellow>🚫 RECEIVER: Invite {inviteId} was cancelled by sender</color>");
                    
                    if (pendingInvites.ContainsKey(inviteId))
                    {
                        pendingInvites.Remove(inviteId);
                    }
                }
            }
        }
        
        // EVENT CODE 5: Host started match
        else if (eventCode == 5)
        {
            ExitGames.Client.Photon.Hashtable data = (ExitGames.Client.Photon.Hashtable)photonEvent.CustomData;
            
            if (data.ContainsKey("hostId"))
            {
                string hostId = (string)data["hostId"];
                
                if (hostId != PlayFabAuthManager.Instance.PlayFabId)
                {
                    Debug.Log("<color=lime>✓ RECEIVER: Host started the match!</color>");
                    
                    if (FriendReceiverWaitingUI.Instance != null)
                    {
                        FriendReceiverWaitingUI.Instance.OnHostStartedMatch();
                    }
                    
                    if (Friend4PlayerWaitingUI.Instance != null)
                    {
                        Friend4PlayerWaitingUI.Instance.OnHostStartedMatch();
                    }
                    
                    StartCoroutine(ReceiverJoinMatchAfterDelay());
                }
            }
        }
        
        // EVENT CODE 6: Invite consumed (someone else accepted it)
        else if (eventCode == 6)
        {
            ExitGames.Client.Photon.Hashtable data = (ExitGames.Client.Photon.Hashtable)photonEvent.CustomData;
            
            if (data.ContainsKey("inviteId"))
            {
                string inviteId = (string)data["inviteId"];
                string senderId = data.ContainsKey("senderId") ? (string)data["senderId"] : null;
                
                if (senderId != PlayFabAuthManager.Instance.PlayFabId)
                {
                    Debug.Log($"<color=yellow>📭 Invite {inviteId} was accepted by someone else</color>");
                    
                    if (pendingInvites.ContainsKey(inviteId))
                    {
                        pendingInvites.Remove(inviteId);
                    }
                }
            }
        }
        
        // EVENT CODE 7: Player removed from lobby
        else if (eventCode == 7)
        {
            ExitGames.Client.Photon.Hashtable data = (ExitGames.Client.Photon.Hashtable)photonEvent.CustomData;
            
            if (data.ContainsKey("removedPlayerId"))
            {
                string removedPlayerId = (string)data["removedPlayerId"];
                
                if (removedPlayerId == PlayFabAuthManager.Instance.PlayFabId)
                {
                    Debug.LogWarning("<color=yellow>You were removed from the lobby by the host</color>");
                    
                    if (FriendReceiverWaitingUI.Instance != null)
                    {
                        FriendReceiverWaitingUI.Instance.HideWaitingScreen();
                    }
                    
                    if (Friend4PlayerWaitingUI.Instance != null)
                    {
                        Friend4PlayerWaitingUI.Instance.HideWaitingScreen();
                    }
                }
            }
        }
        
        // EVENT CODE 8: Receiver left lobby
        else if (eventCode == 8)
        {
            ExitGames.Client.Photon.Hashtable data = (ExitGames.Client.Photon.Hashtable)photonEvent.CustomData;
            
            if (data.ContainsKey("hostId") && data.ContainsKey("leavingPlayerId"))
            {
                string hostId = (string)data["hostId"];
                string leavingPlayerId = (string)data["leavingPlayerId"];
                
                if (hostId == PlayFabAuthManager.Instance.PlayFabId)
                {
                    Debug.Log($"<color=yellow>Player {leavingPlayerId} left the lobby</color>");
                    
                    if (FriendInviteLobbyManager.Instance != null)
                    {
                        FriendInviteLobbyManager.Instance.OnPlayerLeft(leavingPlayerId);
                    }
                }
            }
        }
        
        // EVENT CODE 9: Host cancelled match
        else if (eventCode == 9)
        {
            ExitGames.Client.Photon.Hashtable data = (ExitGames.Client.Photon.Hashtable)photonEvent.CustomData;
            
            if (data.ContainsKey("hostId"))
            {
                string hostId = (string)data["hostId"];
                
                // Only receivers should process this, not the host
                if (hostId != PlayFabAuthManager.Instance.PlayFabId)
                {
                    Debug.LogWarning("<color=yellow>🚨 Host cancelled the match!</color>");
                    
                    int playerCount = PlayerPrefs.GetInt("PlayerCount", 2);
                    
                    if (playerCount > 2)
                    {
                        // Notify Friend4PlayerWaitingUI for 4-player friend matches
                        if (Friend4PlayerWaitingUI.Instance != null)
                        {
                            Friend4PlayerWaitingUI.Instance.OnHostCancelledMatch();
                        }
                    }
                    else
                    {
                        // Notify FriendReceiverWaitingUI for 2-player friend matches
                        if (FriendReceiverWaitingUI.Instance != null)
                        {
                            FriendReceiverWaitingUI.Instance.OnHostCancelledMatch();
                        }
                    }
                }
            }
        }
    }
    
    /// <summary>Called by the receiver to accept a friend game invite and join the sender's match room.</summary>
    public void AcceptInvite(GameInvite invite)
    {
        string roomToJoin = !string.IsNullOrEmpty(invite.roomName) ? invite.roomName : invite.matchId;
        
        Debug.Log($"<color=cyan>═══ RECEIVER: Accepting invite from {invite.senderUsername}, Room={roomToJoin} ═══</color>");
        
        invite.status = GameInviteStatus.Accepted;
        
        PlayerPrefs.SetString("GameMode", "Friend");
        PlayerPrefs.SetString("Difficulty", invite.difficulty);
        PlayerPrefs.SetInt("PlayerCount", invite.playerCount);
        PlayerPrefs.SetString("OpponentId", invite.senderId);
        PlayerPrefs.SetString("MatchId", roomToJoin);
        PlayerPrefs.Save();
        
        if (pendingInvites.ContainsKey(invite.inviteId))
            pendingInvites.Remove(invite.inviteId);
        
        // Store invite — sender notification happens from OnJoinedRoom so both
        // players are in the same Photon room when the event fires.
        pendingAcceptedInvite = invite;
        
        if (invite.playerCount > 2)
        {
            if (Friend4PlayerWaitingUI.Instance != null)
            {
                MultiPlayerInvite multiInvite = new MultiPlayerInvite
                {
                    hostId = invite.senderId,
                    hostUsername = invite.senderUsername,
                    hostDisplayId = invite.senderDisplayId,
                    playerCount = invite.playerCount,
                    acceptedPlayerIds = new System.Collections.Generic.List<string>()
                };
                
                Friend4PlayerWaitingUI.Instance.ShowWaitingScreen(multiInvite);
                Debug.Log($"<color=lime>✓ FRIEND RECEIVER: Showing 4-player waiting screen...</color>");
            }
            else
            {
                Debug.LogError("<color=red>❌ Friend4PlayerWaitingUI.Instance is NULL!</color>");
            }
        }
        
        GameDifficulty difficulty = (GameDifficulty)System.Enum.Parse(typeof(GameDifficulty), invite.difficulty);
        
        if (PhotonMatchStateController.Instance != null)
        {
            Debug.Log($"<color=cyan>✓ FRIEND RECEIVER: Joining sender's room {roomToJoin}...</color>");
            PhotonMatchStateController.Instance.ReceiverJoinMatchRoom(roomToJoin, invite.senderId, difficulty, invite.playerCount, "Friend");
        }
        else
        {
            Debug.LogError("<color=red>❌ PhotonMatchStateController.Instance is NULL! Cannot join room!</color>");
        }
    }

    /// <summary>Fires the acceptance notification to the sender once the receiver has successfully joined the match room.</summary>
    public override void OnJoinedRoom()
    {
        base.OnJoinedRoom();

        if (pendingAcceptedInvite != null)
        {
            Debug.Log($"<color=lime>✓ RECEIVER: Joined room '{PhotonNetwork.CurrentRoom?.Name}' — notifying sender now.</color>");
            NotifySenderInviteAccepted(pendingAcceptedInvite);
            pendingAcceptedInvite = null;
        }
    }

    public void RejectInvite(GameInvite invite)
    {
        if (pendingInvites.ContainsKey(invite.inviteId))
        {
            pendingInvites.Remove(invite.inviteId);
        }
        
        Debug.Log($"<color=yellow>RECEIVER: Rejected invite from {invite.senderUsername}</color>");
        
        NotifySenderInviteRejected(invite);
    }
    
    private void NotifySenderInviteAccepted(GameInvite invite)
    {
        string inviteJson = JsonUtility.ToJson(invite);

        // Resolve the receiver's avatar name: check AvatarManager cache first, then friends list
        string receiverAvatarName = string.Empty;
        string myPlayFabId = PlayFabAuthManager.Instance.PlayFabId;
        if (AvatarManager.Instance != null)
            receiverAvatarName = AvatarManager.Instance.GetCurrentAvatarName() ?? string.Empty;

        // Fall back to the locally saved selected avatar key
        if (string.IsNullOrEmpty(receiverAvatarName))
            receiverAvatarName = PlayerPrefs.GetString("SelectedAvatar", string.Empty);

        RaiseEventOptions options = new RaiseEventOptions
        {
            Receivers = ReceiverGroup.All
        };
        
        ExitGames.Client.Photon.Hashtable eventData = new ExitGames.Client.Photon.Hashtable
        {
            { "inviteData", inviteJson },
            { "senderId", invite.senderId },
            { "joinedPlayerId", myPlayFabId },
            { "playerCount", invite.playerCount },
            { "receiverAvatarName", receiverAvatarName }
        };
        
        // Always use Event Code 2 for acceptance (unified for 2-4 players)
        byte eventCode = 2;
        
        bool sent = PhotonNetwork.RaiseEvent(
            eventCode,
            eventData,
            options,
            ExitGames.Client.Photon.SendOptions.SendReliable
        );
        
        if (sent)
        {
            Debug.Log($"<color=lime>✓ RECEIVER: Notified sender of acceptance (Event 2, {invite.playerCount} players, avatar={receiverAvatarName})!</color>");
        }
        else
        {
            Debug.LogError("<color=red>❌ RECEIVER: Failed to send acceptance event!</color>");
        }
    }
    
    private void NotifySenderInviteRejected(GameInvite invite)
    {
        string inviteJson = JsonUtility.ToJson(invite);
        
        RaiseEventOptions options = new RaiseEventOptions
        {
            Receivers = ReceiverGroup.All
        };
        
        ExitGames.Client.Photon.Hashtable eventData = new ExitGames.Client.Photon.Hashtable
        {
            { "inviteData", inviteJson },
            { "senderId", invite.senderId },
            { "receiverId", PlayFabAuthManager.Instance.PlayFabId }
        };
        
        bool sent = PhotonNetwork.RaiseEvent(
            3,
            eventData,
            options,
            ExitGames.Client.Photon.SendOptions.SendReliable
        );
        
        if (sent)
        {
            Debug.Log("<color=yellow>✓ RECEIVER: Notified sender of rejection via RaiseEvent!</color>");
        }
    }
    
    private void SendInviteConsumedEvent(string inviteId)
    {
        RaiseEventOptions options = new RaiseEventOptions
        {
            Receivers = ReceiverGroup.All
        };
        
        ExitGames.Client.Photon.Hashtable eventData = new ExitGames.Client.Photon.Hashtable
        {
            { "inviteId", inviteId },
            { "senderId", PlayFabAuthManager.Instance.PlayFabId }
        };
        
        bool sent = PhotonNetwork.RaiseEvent(
            6,
            eventData,
            options,
            ExitGames.Client.Photon.SendOptions.SendReliable
        );
        
        if (sent)
        {
            Debug.Log($"<color=lime>✓ SENDER: Sent invite consumed event for {inviteId}</color>");
        }
        else
        {
            Debug.LogWarning($"<color=yellow>⚠️ SENDER: Failed to send invite consumed event</color>");
        }
    }
    
    public void HostStartMatch(MultiPlayerInvite invite)
    {
        Debug.Log("<color=lime>═══ HOST: Starting match! ═══</color>");
        
        if (!PhotonNetwork.IsMasterClient)
        {
            Debug.LogError("<color=red>Only the host can start the match!</color>");
            return;
        }
        
        if (PhotonMatchStateController.Instance == null)
        {
            Debug.LogError("<color=red>PhotonMatchStateController not found!</color>");
            return;
        }
        
        // Close the lobby UI
        if (FriendInviteLobbyManager.Instance != null)
        {
            FriendInviteLobbyManager.Instance.CloseLobby();
        }
        
        // Trigger match state to start generating game data and load game scene
        Debug.Log("<color=cyan>HOST: Triggering match start via PhotonMatchStateController...</color>");
        PhotonMatchStateController.Instance.SetMatchState(MatchState.InviteAccepted);
    }
    
    private IEnumerator HostStartMatchAfterDelay(MultiPlayerInvite invite)
    {
        yield return new WaitForSeconds(1f);
        
        Debug.Log("<color=cyan>HOST: Creating match room after 1s delay...</color>");
        
        GameInvite gameInvite = new GameInvite
        {
            senderId = invite.hostId,
            senderUsername = invite.hostUsername,
            receiverId = invite.acceptedPlayerIds.Count > 0 ? invite.acceptedPlayerIds[0] : "",
            difficulty = invite.difficulty,
            playerCount = invite.playerCount,
            matchId = invite.matchId
        };
        
        StartCoroutine(JoinMatchRoomAfterAcceptance(gameInvite));
    }
    
    private IEnumerator ReceiverJoinMatchAfterDelay()
    {
        yield return new WaitForSeconds(1f);
        
        Debug.Log("<color=cyan>RECEIVER: Joining match room after 1s delay...</color>");
        
        string matchId = PlayerPrefs.GetString("MatchId", "");
        string opponentId = PlayerPrefs.GetString("OpponentId", "");
        string difficultyStr = PlayerPrefs.GetString("Difficulty", "Easy");
        int playerCount = PlayerPrefs.GetInt("PlayerCount", 2);
        
        if (FriendReceiverWaitingUI.Instance != null)
        {
            FriendReceiverWaitingUI.Instance.HideWaitingScreen();
        }
        
        if (Friend4PlayerWaitingUI.Instance != null)
        {
            Friend4PlayerWaitingUI.Instance.HideWaitingScreen();
        }
        
        PhotonNetworkManager.Instance?.LeaveRoomWithoutAutoJoin();
        
        bool leftRoom = false;
        System.Action onLeftRoom = null;
        onLeftRoom = () =>
        {
            PhotonNetworkManager.Instance.OnRoomLeft -= onLeftRoom;
            leftRoom = true;
        };
        PhotonNetworkManager.Instance.OnRoomLeft += onLeftRoom;
        
        float timeout = 10f;
        float elapsed = 0f;
        while (!leftRoom && elapsed < timeout)
        {
            yield return new WaitForSeconds(0.1f);
            elapsed += 0.1f;
        }
        
        if (!leftRoom)
        {
            Debug.LogError("<color=red>❌ RECEIVER: Failed to leave room!</color>");
            yield break;
        }
        
        Debug.Log("<color=cyan>✓ RECEIVER: Left room, joining lobby...</color>");
        
        PhotonNetwork.JoinLobby();
        
        System.Action onJoinedLobby = null;
        onJoinedLobby = () =>
        {
            PhotonNetworkManager.Instance.OnLobbyJoined -= onJoinedLobby;
            
            Debug.Log($"<color=cyan>✓ RECEIVER: In lobby, joining match room: {matchId}...</color>");
            
            if (PhotonMatchStateController.Instance != null)
            {
                PhotonMatchStateController.Instance.ReceiverJoinMatchRoom(
                    matchId, 
                    opponentId, 
                    ParseDifficulty(difficultyStr), 
                    playerCount,
                    "Friend"
                );
            }
        };
        
        PhotonNetworkManager.Instance.OnLobbyJoined += onJoinedLobby;
    }
    
    public void RemovePlayerFromLobby(string playerId)
    {
        Debug.Log($"<color=yellow>Removing player {playerId} from lobby</color>");
        
        RaiseEventOptions options = new RaiseEventOptions
        {
            Receivers = ReceiverGroup.All
        };
        
        ExitGames.Client.Photon.Hashtable eventData = new ExitGames.Client.Photon.Hashtable
        {
            { "removedPlayerId", playerId }
        };
        
        PhotonNetwork.RaiseEvent(
            6,
            eventData,
            options,
            ExitGames.Client.Photon.SendOptions.SendReliable
        );
    }
    
    public void ReceiverLeaveLobby(GameInvite invite)
    {
        Debug.Log("<color=yellow>RECEIVER: Leaving lobby</color>");
        
        RaiseEventOptions options = new RaiseEventOptions
        {
            Receivers = ReceiverGroup.All
        };
        
        ExitGames.Client.Photon.Hashtable eventData = new ExitGames.Client.Photon.Hashtable
        {
            { "hostId", invite.senderId },
            { "leavingPlayerId", PlayFabAuthManager.Instance.PlayFabId }
        };
        
        PhotonNetwork.RaiseEvent(
            7,
            eventData,
            options,
            ExitGames.Client.Photon.SendOptions.SendReliable
        );
    }
    
    public void HostCancelledMatch()
    {
        Debug.Log("<color=yellow>HOST: Broadcasting match cancellation to all players</color>");
        
        if (!PhotonNetwork.InRoom)
        {
            Debug.LogWarning("<color=yellow>Not in room, cannot send cancellation event</color>");
            return;
        }
        
        RaiseEventOptions options = new RaiseEventOptions
        {
            Receivers = ReceiverGroup.Others
        };
        
        ExitGames.Client.Photon.Hashtable eventData = new ExitGames.Client.Photon.Hashtable
        {
            { "hostId", PlayFabAuthManager.Instance.PlayFabId }
        };
        
        PhotonNetwork.RaiseEvent(
            8,
            eventData,
            options,
            ExitGames.Client.Photon.SendOptions.SendReliable
        );
        
        Debug.Log("<color=lime>✓ Cancellation event sent to all receivers</color>");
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
    
    private string GetPhotonUserId(string playFabId)
    {
        return "PF_" + playFabId;
    }
    
    public bool IsFriendOnline(string playFabId)
    {
        string photonUserId = GetPhotonUserId(playFabId);
        bool photonOnline = onlineFriends.ContainsKey(photonUserId) && onlineFriends[photonUserId].IsOnline;
        
        if (photonOnline)
        {
            return true;
        }
        
        if (friendProfiles.ContainsKey(playFabId) && friendProfiles[playFabId].isOnline)
        {
            return true;
        }
        
        return false;
    }
    
    public override void OnLeftRoom()
    {
        Debug.LogWarning($"<color=red>🚪 OnLeftRoom fired! Was in room, now left.</color>");
    }
    
    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        Debug.LogWarning($"<color=orange>👑 OnMasterClientSwitched! New Master: {newMasterClient.NickName}, Am I Master? {PhotonNetwork.IsMasterClient}</color>");
    }
    
    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
