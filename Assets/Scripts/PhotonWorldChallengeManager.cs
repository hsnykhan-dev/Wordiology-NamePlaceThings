using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using ExitGames.Client.Photon;

public class PhotonWorldChallengeManager : MonoBehaviourPunCallbacks
{
    public static PhotonWorldChallengeManager Instance { get; private set; }
    
    public event Action<WorldChallenge> OnWorldChallengeReceived;
    public event Action<WorldChallenge> OnChallengeAccepted;
    public event Action<string> OnChallengeSent;
    public event Action<string> OnChallengeFailed;
    
    private const byte WORLD_CHALLENGE_EVENT_CODE = 10;
    private const byte WORLD_CHALLENGE_CANCEL_EVENT_CODE = 11;
    private const byte WORLD_ACCEPT_EVENT_CODE = 12;
    private const string GLOBAL_LOBBY_ROOM_NAME = "GLOBAL_LOBBY";
    
    private Dictionary<string, WorldChallenge> activeChallenges = new Dictionary<string, WorldChallenge>();
    private WorldChallenge mySentChallenge;
    private WorldRoomCreationData pendingRoomCreation;
    private string pendingRoomToJoin;
    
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
    
    private void OnEnable()
    {
        if (PhotonNetwork.NetworkingClient != null)
        {
            PhotonNetwork.NetworkingClient.EventReceived += OnPhotonEvent;
        }
    }
    
    private void OnDisable()
    {
        if (PhotonNetwork.NetworkingClient != null)
        {
            PhotonNetwork.NetworkingClient.EventReceived -= OnPhotonEvent;
        }
    }
    
    private void Start()
    {
        Debug.Log("<color=cyan>PhotonWorldChallengeManager initialized</color>");
    }
    
    public void SendWorldChallenge(GameDifficulty difficulty, int playerCount)
    {
        if (PlayFabAuthManager.Instance == null || !PlayFabAuthManager.Instance.IsAuthenticated)
        {
            Debug.LogError("<color=red>Not authenticated!</color>");
            OnChallengeFailed?.Invoke("Not authenticated");
            return;
        }
        
        if (!PhotonNetwork.InRoom || PhotonNetwork.CurrentRoom.Name != GLOBAL_LOBBY_ROOM_NAME)
        {
            Debug.LogError("<color=red>Not in GLOBAL_LOBBY room!</color>");
            OnChallengeFailed?.Invoke("Not connected. Please wait and try again.");
            return;
        }
        
        if (PhotonNetwork.CurrentRoom.PlayerCount < 2)
        {
            Debug.LogError("<color=red>No other players online!</color>");
            OnChallengeFailed?.Invoke("No other players online right now");
            return;
        }
        
        WorldChallenge challenge = new WorldChallenge
        {
            challengerId = PlayFabAuthManager.Instance.PlayFabId,
            challengerUsername = PlayFabAuthManager.Instance.Username,
            challengerDisplayId = PlayFabAuthManager.Instance.DisplayId,
            difficulty = difficulty.ToString(),
            playerCount = playerCount,
            status = WorldChallengeStatus.Pending
        };
        
        if (PlayFabDataManager.Instance != null)
        {
            var stats = PlayFabDataManager.Instance.GetCurrentStats();
            if (stats != null)
            {
                challenge.challengerRank = stats.rank;
                challenge.challengerRankTier = stats.rankTier;
            }
        }
        
        challenge.matchId = "WorldMatch_" + challenge.challengeId;
        
        Debug.Log($"<color=magenta>🔑 Generated MatchId: {challenge.matchId}</color>");
        Debug.Log($"<color=magenta>🆔 Challenge ID: {challenge.challengeId}</color>");
        
        mySentChallenge = challenge;
        
        PlayerPrefs.SetString("GameMode", "World");
        PlayerPrefs.SetString("Difficulty", challenge.difficulty);
        PlayerPrefs.SetInt("PlayerCount", challenge.playerCount);
        PlayerPrefs.SetString("MatchId", challenge.matchId);
        PlayerPrefs.Save();
        
        BroadcastChallengeToAll(challenge);
        StartCoroutine(ExpireChallengeAfterDelay(challenge.challengeId, 30f));
        
        if (playerCount == 2 && World2PlayerSenderWindow.Instance != null)
        {
            World2PlayerSenderWindow.Instance.ShowWaitingForAcceptor(challenge);
        }
        
        Debug.Log($"<color=cyan>👑 CHALLENGER: Challenge broadcasted! STAYING in GLOBAL_LOBBY waiting for acceptance...</color>");
        Debug.Log($"<color=yellow>⏳ Will leave GLOBAL_LOBBY only AFTER someone accepts the challenge</color>");
    }
    
    private void BroadcastChallengeToAll(WorldChallenge challenge)
    {
        Debug.Log($"<color=cyan>📡 Broadcasting challenge to all players in GLOBAL_LOBBY...</color>");
        Debug.Log($"<color=magenta>🔑 Challenge MatchId: {challenge.matchId}</color>");
        Debug.Log($"<color=magenta>🆔 Challenge ID: {challenge.challengeId}</color>");
        Debug.Log($"<color=magenta>👤 Challenger: {challenge.challengerUsername} ({challenge.challengerId})</color>");
        
        string jsonData = JsonUtility.ToJson(challenge);
        
        object[] content = new object[] { jsonData };
        
        RaiseEventOptions raiseEventOptions = new RaiseEventOptions
        {
            Receivers = ReceiverGroup.Others,
            CachingOption = EventCaching.DoNotCache
        };
        
        SendOptions sendOptions = new SendOptions
        {
            Reliability = true
        };
        
        bool sent = PhotonNetwork.RaiseEvent(WORLD_CHALLENGE_EVENT_CODE, content, raiseEventOptions, sendOptions);
        
        if (sent)
        {
            Debug.Log($"<color=lime>✓ World challenge broadcasted to {PhotonNetwork.CurrentRoom.PlayerCount - 1} players</color>");
            OnChallengeSent?.Invoke(challenge.challengeId);
        }
        else
        {
            Debug.LogError("<color=red>Failed to broadcast world challenge!</color>");
            OnChallengeFailed?.Invoke("Failed to broadcast");
        }
    }
    
    private void OnChallengerLeftRoom()
    {
        PhotonNetworkManager.Instance.OnRoomLeft -= OnChallengerLeftRoom;
        
        if (pendingRoomCreation != null)
        {
            Debug.Log("<color=lime>✓ Challenger left GLOBAL_LOBBY, waiting for lobby before creating room...</color>");
            StartCoroutine(WaitForLobbyAndCreateWorldRoom());
        }
    }
    
    private IEnumerator WaitForLobbyAndCreateWorldRoom()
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
            Debug.Log($"<color=lime>✓ Back in lobby! Creating room: {pendingRoomCreation.matchId}</color>");
            CreateWorldMatchRoom(pendingRoomCreation.challenge);
            pendingRoomCreation = null;
        }
        else
        {
            Debug.LogError($"<color=red>Failed to rejoin lobby after leaving room! InLobby={PhotonNetwork.InLobby}, elapsed={elapsed:F1}s</color>");
            pendingRoomCreation = null;
        }
    }
    
    private void CreateWorldMatchRoom(WorldChallenge challenge)
    {
        Debug.Log($"<color=cyan>👑 CHALLENGER: Creating world match room: {challenge.matchId}</color>");
        Debug.Log($"<color=yellow>Photon State: Connected={PhotonNetwork.IsConnected}, InLobby={PhotonNetwork.InLobby}, InRoom={PhotonNetwork.InRoom}</color>");
        Debug.Log($"<color=magenta>🔑 Room Key (MatchId): {challenge.matchId}</color>");
        Debug.Log($"<color=magenta>🆔 Challenge ID: {challenge.challengeId}</color>");
        
        GameDifficulty difficulty = ParseDifficulty(challenge.difficulty);
        
        RoomOptions roomOptions = new RoomOptions
        {
            MaxPlayers = (byte)challenge.playerCount,
            IsVisible = false,
            IsOpen = true,
            PlayerTtl = 30000,
            EmptyRoomTtl = 30000,
            PublishUserId = true,
            CustomRoomProperties = new ExitGames.Client.Photon.Hashtable
            {
                { "Difficulty", challenge.difficulty },
                { "Mode", "World" }
            }
        };
        
        PhotonNetworkManager.Instance.CreateRoom(challenge.matchId, roomOptions);
    }
    
    private void OnPhotonEvent(EventData photonEvent)
    {
        byte code = photonEvent.Code;
        
        if (code == WORLD_CHALLENGE_EVENT_CODE)
        {
            HandleChallengeReceived(photonEvent);
        }
        else if (code == WORLD_CHALLENGE_CANCEL_EVENT_CODE)
        {
            HandleChallengeCancelled(photonEvent);
        }
        else if (code == WORLD_ACCEPT_EVENT_CODE)
        {
            HandleWorldAcceptEvent(photonEvent);
        }
    }
    
    private void HandleChallengeReceived(EventData photonEvent)
    {
        try
        {
            object[] data = photonEvent.CustomData as object[];
            if (data == null || data.Length == 0)
            {
                Debug.LogWarning("<color=yellow>World challenge event had no data</color>");
                return;
            }
            
            string jsonData = data[0] as string;
            if (string.IsNullOrEmpty(jsonData))
            {
                Debug.LogWarning("<color=yellow>World challenge json empty</color>");
                return;
            }
            
            WorldChallenge challenge = JsonUtility.FromJson<WorldChallenge>(jsonData);
            
            Debug.Log($"<color=cyan>📨 ACCEPTOR: Received challenge!</color>");
            Debug.Log($"<color=magenta>🔑 Challenge MatchId: {challenge.matchId}</color>");
            Debug.Log($"<color=magenta>🆔 Challenge ID: {challenge.challengeId}</color>");
            Debug.Log($"<color=magenta>👤 From: {challenge.challengerUsername} ({challenge.challengerId})</color>");
            
            if (ShouldReceiveChallenge(challenge))
            {
                activeChallenges[challenge.challengeId] = challenge;
                OnWorldChallengeReceived?.Invoke(challenge);
                Debug.Log($"<color=lime>🌍 World challenge from {challenge.challengerUsername}!</color>");
            }
            else
            {
                Debug.Log($"<color=yellow>Ignoring challenge from {challenge.challengerUsername} (friend or self)</color>");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"<color=red>Failed to parse challenge: {e.Message}</color>");
        }
    }
    
    private void HandleChallengeCancelled(EventData photonEvent)
    {
        try
        {
            object[] data = photonEvent.CustomData as object[];
            if (data == null || data.Length == 0) return;
            
            string challengeId = data[0] as string;
            if (string.IsNullOrEmpty(challengeId)) return;
            
            if (activeChallenges.ContainsKey(challengeId))
            {
                activeChallenges.Remove(challengeId);
                Debug.Log($"<color=yellow>Challenge {challengeId} was cancelled/accepted by someone else</color>");
            }
            
            if (WorldChallengeBellIcon.Instance != null)
            {
                WorldChallengeBellIcon.Instance.RemoveChallenge(challengeId);
            }
            
            if (WorldChallengeNotificationUI.Instance != null)
            {
                WorldChallengeNotificationUI.Instance.HideNotificationIfMatches(challengeId);
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"<color=red>Error handling cancellation: {e.Message}</color>");
        }
    }
    
    private void HandleWorldAcceptEvent(EventData photonEvent)
    {
        try
        {
            var data = photonEvent.CustomData as Dictionary<object, object>;
            if (data == null)
            {
                Debug.LogWarning("<color=yellow>World accept event: unexpected payload type</color>");
                return;
            }
            
            string challengeJson = data.ContainsKey("challengeJson") ? data["challengeJson"].ToString() : null;
            string accepterUsername = data.ContainsKey("accepterUsername") ? data["accepterUsername"].ToString() : "Unknown";
            
            if (!string.IsNullOrEmpty(challengeJson))
            {
                WorldChallenge challenge = JsonUtility.FromJson<WorldChallenge>(challengeJson);
                
                Debug.Log($"<color=cyan>📨 CHALLENGER: Received accept notification!</color>");
                Debug.Log($"<color=magenta>🔑 MatchId from notification: {challenge.matchId}</color>");
                Debug.Log($"<color=magenta>🆔 Challenge ID: {challenge.challengeId}</color>");
                Debug.Log($"<color=magenta>👤 Accepted by: {accepterUsername}</color>");
                Debug.Log($"<color=yellow>My sent challenge ID: {(mySentChallenge != null ? mySentChallenge.challengeId : "NULL")}</color>");
                
                if (mySentChallenge != null && mySentChallenge.challengeId == challenge.challengeId)
                {
                    Debug.Log($"<color=lime>✓✓✓ {accepterUsername} accepted your challenge! NOW leaving GLOBAL_LOBBY to create match room...</color>");
                    Debug.Log($"<color=magenta>🔑 Will create room with MatchId: {mySentChallenge.matchId}</color>");
                    
                    WorldChallenge acceptedChallenge = mySentChallenge;
                    mySentChallenge = null;
                    
                    PlayerPrefs.SetString("OpponentId", challenge.acceptedBy);
                    PlayerPrefs.Save();
                    
                    OnChallengeAccepted?.Invoke(challenge);
                    
                    if (acceptedChallenge.playerCount == 2 && World2PlayerSenderWindow.Instance != null)
                    {
                        World2PlayerSenderWindow.Instance.OnAcceptorAccepted(acceptedChallenge);
                    }
                    
                    if (PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom.Name == GLOBAL_LOBBY_ROOM_NAME)
                    {
                        Debug.Log("<color=cyan>👑 CHALLENGER: Leaving GLOBAL_LOBBY to create match room...</color>");
                        
                        pendingRoomCreation = new WorldRoomCreationData
                        {
                            matchId = acceptedChallenge.matchId,
                            challenge = acceptedChallenge
                        };
                        
                        PhotonNetworkManager.Instance.OnRoomLeft += OnChallengerLeftRoom;
                        PhotonNetworkManager.Instance.LeaveRoomWithoutAutoJoin();
                    }
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"<color=red>Error handling accept event: {e.Message}</color>");
        }
    }
    
    private bool ShouldReceiveChallenge(WorldChallenge challenge)
    {
        if (PlayFabAuthManager.Instance == null)
            return false;
        
        if (challenge.challengerId == PlayFabAuthManager.Instance.PlayFabId)
            return false;
        
        if (PlayFabFriendsManager.Instance != null)
        {
            var friendsList = PlayFabFriendsManager.Instance.GetFriendsList();
            if (friendsList != null)
            {
                foreach (var friend in friendsList)
                {
                    if (friend.playFabId == challenge.challengerId)
                    {
                        Debug.Log($"<color=yellow>Filtered challenge from friend: {friend.username}</color>");
                        return false;
                    }
                }
            }
        }
        
        return true;
    }
    
    public void AcceptWorldChallenge(WorldChallenge challenge)
    {
        try
        {
            if (challenge == null)
            {
                Debug.LogError("<color=red>Cannot accept null challenge!</color>");
                return;
            }
            
            if (PlayFabAuthManager.Instance == null || !PlayFabAuthManager.Instance.IsAuthenticated)
            {
                Debug.LogError("<color=red>Not authenticated!</color>");
                return;
            }
            
            challenge.status = WorldChallengeStatus.Accepted;
            challenge.acceptedBy = PlayFabAuthManager.Instance.PlayFabId;
            
            Debug.Log($"<color=lime>✓ Accepting challenge from {challenge.challengerUsername}</color>");
            Debug.Log($"<color=magenta>🔑 MatchId to Join: {challenge.matchId}</color>");
            Debug.Log($"<color=magenta>🆔 Challenge ID: {challenge.challengeId}</color>");
            
            Debug.Log("<color=yellow>Step 1: Saving PlayerPrefs...</color>");
            PlayerPrefs.SetString("GameMode", "World");
            PlayerPrefs.SetString("Difficulty", challenge.difficulty);
            PlayerPrefs.SetInt("PlayerCount", challenge.playerCount);
            PlayerPrefs.SetString("OpponentId", challenge.challengerId);
            PlayerPrefs.SetString("MatchId", challenge.matchId);
            PlayerPrefs.Save();
            Debug.Log("<color=lime>✓ PlayerPrefs saved</color>");
            
            Debug.Log("<color=yellow>Step 2: Broadcasting cancellation to other players...</color>");
            try
            {
                BroadcastChallengeCancellation(challenge.challengeId);
                Debug.Log("<color=lime>✓ Cancellation broadcasted</color>");
            }
            catch (System.Exception broadcastEx)
            {
                Debug.LogWarning($"<color=yellow>⚠ Failed to broadcast cancellation: {broadcastEx.Message}</color>");
            }
            
            Debug.Log("<color=yellow>Step 3: Removing challenge from active list...</color>");
            if (activeChallenges.ContainsKey(challenge.challengeId))
            {
                activeChallenges.Remove(challenge.challengeId);
                Debug.Log($"<color=lime>✓ Removed challenge {challenge.challengeId} from active list</color>");
            }
            else
            {
                Debug.Log($"<color=yellow>⚠ Challenge {challenge.challengeId} not in active list</color>");
            }
            
            Debug.Log("<color=yellow>Step 4: Sending accept notification...</color>");
            SendAcceptNotificationToChallenger(challenge);
            Debug.Log("<color=lime>✓ Accept notification sent</color>");
            
            if (challenge.playerCount == 2 && World2PlayerReceiverWindow.Instance != null)
            {
                World2PlayerReceiverWindow.Instance.ShowMatchReady(challenge);
            }
            
            Debug.Log("<color=yellow>Step 5: Starting delayed accept flow...</color>");
            StartCoroutine(DelayedAcceptFlow(challenge));
            Debug.Log("<color=lime>✓ Coroutine started</color>");
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"<color=red>❌ Exception in AcceptWorldChallenge: {ex.Message}\n{ex.StackTrace}</color>");
        }
    }
    
    private IEnumerator DelayedAcceptFlow(WorldChallenge challenge)
    {
        Debug.Log($"<color=cyan>⏳ ACCEPTOR: Waiting 2s for challenger to create room...</color>");
        yield return new WaitForSeconds(2f);
        
        Debug.Log($"<color=cyan>🔄 ACCEPTOR: Leaving current room to join match room...</color>");
        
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
            Debug.LogError("<color=red>❌ ACCEPTOR: Failed to leave room!</color>");
            yield break;
        }
        
        Debug.Log("<color=cyan>✓ ACCEPTOR: Left room, now EXPLICITLY joining lobby...</color>");
        
        PhotonNetwork.JoinLobby();
        
        System.Action onJoinedLobby = null;
        onJoinedLobby = () =>
        {
            PhotonNetworkManager.Instance.OnLobbyJoined -= onJoinedLobby;
            
            Debug.Log($"<color=cyan>✓ ACCEPTOR: In lobby, now joining match room: {challenge.matchId}...</color>");
            
            if (PhotonMatchStateController.Instance != null)
            {
                Debug.Log($"<color=cyan>🌍 WORLD RECEIVER: Joining world challenge room...</color>");
                PhotonMatchStateController.Instance.ReceiverJoinMatchRoom(
                    challenge.matchId, 
                    challenge.challengerId, 
                    ParseDifficulty(challenge.difficulty), 
                    challenge.playerCount,
                    "World"
                );
            }
            else
            {
                Debug.LogError("<color=red>❌ PhotonMatchStateController.Instance is NULL!</color>");
            }
        };
        
        PhotonNetworkManager.Instance.OnLobbyJoined += onJoinedLobby;
    }
    
    private void SendAcceptNotificationToChallenger(WorldChallenge challenge)
    {
        Debug.Log($"<color=cyan>📤 ACCEPTOR: Sending accept notification to GLOBAL_LOBBY...</color>");
        Debug.Log($"<color=magenta>🔑 MatchId in notification: {challenge.matchId}</color>");
        Debug.Log($"<color=magenta>🆔 Challenge ID: {challenge.challengeId}</color>");
        Debug.Log($"<color=magenta>👤 Notifying: {challenge.challengerUsername}</color>");
        
        var eventData = new Dictionary<object, object>
        {
            { "challengeJson", JsonUtility.ToJson(challenge) },
            { "accepterId", PlayFabAuthManager.Instance.PlayFabId },
            { "accepterUsername", PlayFabAuthManager.Instance.Username }
        };
        
        RaiseEventOptions raiseEventOptions = new RaiseEventOptions
        {
            Receivers = ReceiverGroup.All,
            CachingOption = EventCaching.DoNotCache
        };
        
        SendOptions sendOptions = new SendOptions
        {
            Reliability = true
        };
        
        bool sent = PhotonNetwork.RaiseEvent(WORLD_ACCEPT_EVENT_CODE, eventData, raiseEventOptions, sendOptions);
        
        if (sent)
        {
            Debug.Log($"<color=lime>✓ Sent accept notification to {challenge.challengerUsername}</color>");
        }
        else
        {
            Debug.LogError($"<color=red>Failed to send accept notification!</color>");
        }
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
    
    private void BroadcastChallengeCancellation(string challengeId)
    {
        object[] content = new object[] { challengeId };
        
        RaiseEventOptions raiseEventOptions = new RaiseEventOptions
        {
            Receivers = ReceiverGroup.Others,
            CachingOption = EventCaching.DoNotCache
        };
        
        SendOptions sendOptions = new SendOptions
        {
            Reliability = true
        };
        
        PhotonNetwork.RaiseEvent(WORLD_CHALLENGE_CANCEL_EVENT_CODE, content, raiseEventOptions, sendOptions);
        Debug.Log($"<color=cyan>Broadcasted cancellation for challenge: {challengeId}</color>");
    }
    
    public void CancelChallenge(WorldChallenge challenge)
    {
        if (challenge == null)
        {
            Debug.LogWarning("Cannot cancel null challenge");
            return;
        }
        
        Debug.Log($"<color=yellow>🚫 CHALLENGER: Cancelling challenge {challenge.challengeId}</color>");
        
        if (mySentChallenge != null && mySentChallenge.challengeId == challenge.challengeId)
        {
            mySentChallenge = null;
        }
        
        BroadcastChallengeCancellation(challenge.challengeId);
        
        if (WorldChallengeBellIcon.Instance != null)
        {
            WorldChallengeBellIcon.Instance.RemoveChallenge(challenge.challengeId);
        }
        
        Debug.Log("<color=lime>✓ Challenge cancelled and notification sent</color>");
    }
    
    public void RejectChallenge(WorldChallenge challenge)
    {
        Debug.Log($"<color=yellow>Rejected challenge from {challenge.challengerUsername}</color>");
        
        if (activeChallenges.ContainsKey(challenge.challengeId))
        {
            activeChallenges.Remove(challenge.challengeId);
        }
    }
    
    private IEnumerator ExpireChallengeAfterDelay(string challengeId, float delay)
    {
        yield return new WaitForSeconds(delay);
        
        if (mySentChallenge != null && mySentChallenge.challengeId == challengeId)
        {
            mySentChallenge = null;
            Debug.Log($"<color=yellow>Challenge expired after {delay} seconds</color>");
            OnChallengeFailed?.Invoke("No one accepted the challenge");
        }
    }
    
    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
        
        if (PhotonNetwork.NetworkingClient != null)
        {
            PhotonNetwork.NetworkingClient.EventReceived -= OnPhotonEvent;
        }
        
        if (PhotonNetworkManager.Instance != null)
        {
            PhotonNetworkManager.Instance.OnRoomLeft -= OnChallengerLeftRoom;
        }
    }
}

public class WorldRoomCreationData
{
    public string matchId;
    public WorldChallenge challenge;
}
