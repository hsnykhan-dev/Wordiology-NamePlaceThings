using System;
using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using ExitGames.Client.Photon;

public class PhotonNetworkManager : MonoBehaviourPunCallbacks
{
    public static PhotonNetworkManager Instance { get; private set; }
    
    public bool IsConnected => PhotonNetwork.IsConnected;
    public bool IsInRoom => PhotonNetwork.InRoom;
    public bool IsMasterClient => PhotonNetwork.IsMasterClient;
    public string CurrentRoomName => PhotonNetwork.CurrentRoom?.Name ?? "";
    public int PlayerCount => PhotonNetwork.CurrentRoom?.PlayerCount ?? 0;
    
    public event Action OnMasterServerConnected;
    public event Action<string> OnConnectionFailed;
    public event Action OnRoomJoined;
    public event Action OnRoomLeft;
    public event Action OnLobbyJoined;
    public event Action<Player> OnPlayerJoinedRoom;
    public event Action<Player> OnPlayerLeft;
    public event Action<string> OnRoomJoinFailed;
    
    private const string GLOBAL_LOBBY = "GLOBAL_LOBBY";
    
    private Action pendingRoomAction;
    private bool shouldSkipAutoJoinGlobalLobby = false;
    
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        Instance = this;
        DontDestroyOnLoad(gameObject);
        
        PhotonNetwork.AddCallbackTarget(this);
    }
    
    private void OnEnable()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
    }
    
    private void OnDestroy()
    {
        PhotonNetwork.RemoveCallbackTarget(this);
    }

    private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        string sceneName = scene.name;
        
        if (sceneName == "Play Screen" || sceneName == "Main Menu")
        {
            if (PhotonNetwork.IsConnectedAndReady && PhotonNetwork.InLobby && !PhotonNetwork.InRoom)
            {
                JoinGlobalLobby();
            }
            else if (PhotonNetwork.IsConnected && !PhotonNetwork.InLobby)
            {
                Debug.Log("<color=yellow>Scene loaded but not in Photon lobby yet. Will join GLOBAL_LOBBY after OnJoinedLobby.</color>");
            }
        }
    }
    
    private void Start()
    {
        ConfigurePhoton();
        
        if (PlayFabAuthManager.Instance != null)
        {
            PlayFabAuthManager.Instance.OnLoginSuccess += OnPlayFabLoginSuccess;
            
            if (PlayFabAuthManager.Instance.IsAuthenticated)
            {
                Debug.Log("<color=cyan>PlayFab authenticated, connecting to Photon...</color>");
                ConnectToPhoton();
            }
            else
            {
                Debug.Log("<color=yellow>Waiting for PlayFab authentication...</color>");
            }
        }
        else
        {
            Debug.LogError("<color=red>PlayFabAuthManager not found!</color>");
            ConnectToPhoton();
        }
        
        InvokeRepeating(nameof(CheckPhotonState), 1f, 1f);
    }
    
    private void CheckPhotonState()
    {
        if (PhotonNetwork.NetworkClientState == ClientState.ConnectedToMasterServer)
        {
            Debug.Log("<color=yellow>⚠ Photon connected but not in lobby. Manually joining lobby...</color>");
            PhotonNetwork.JoinLobby();
        }
    }

    private void OnPlayFabLoginSuccess()
    {
        Debug.Log("<color=lime>PlayFab login success! Connecting to Photon...</color>");
        ConnectToPhoton();
    }
    
    private void ConfigurePhoton()
    {
        PhotonNetwork.AutomaticallySyncScene = false;
        PhotonNetwork.SendRate = 30;
        PhotonNetwork.SerializationRate = 15;
        
        Debug.Log("<color=cyan>Photon configured</color>");
    }
    
    public void ConnectToPhoton()
    {
        if (PhotonNetwork.IsConnected)
        {
            Debug.Log("<color=lime>Already connected to Photon</color>");
            OnMasterServerConnected?.Invoke();
            return;
        }
        
        Debug.Log($"<color=yellow>Connecting to Photon... [NetworkClientState: {PhotonNetwork.NetworkClientState}]</color>");
        
        if (PlayFabAuthManager.Instance != null && PlayFabAuthManager.Instance.IsAuthenticated)
        {
            string playfabId = "PF_" + PlayFabAuthManager.Instance.PlayFabId;
            PhotonNetwork.AuthValues = new AuthenticationValues(playfabId);
            PhotonNetwork.NickName = PlayFabAuthManager.Instance.Username ?? "Player";
            
            Debug.Log($"<color=cyan>Connecting as: {PhotonNetwork.NickName}</color>");
        }
        
        var server = PhotonNetwork.PhotonServerSettings;
        bool connectResult;
        if (server == null)
        {
            connectResult = PhotonNetwork.ConnectUsingSettings();
        }
        else
        {
            var settings = server.AppSettings.CopyTo(new AppSettings());
            settings.AppVersion += "-answers-" + WordDatabase.Instance.CatalogVersion;
            connectResult = PhotonNetwork.ConnectUsingSettings(settings, server.StartInOfflineMode);
        }
        Debug.Log($"<color=cyan>PhotonNetwork.ConnectUsingSettings() returned: {connectResult}</color>");
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        Debug.LogError($"<color=red>❌ Disconnected from Photon! Cause: {cause}</color>");
        OnConnectionFailed?.Invoke(cause.ToString());
    }
    
    public override void OnConnectedToMaster()
    {
        Debug.Log($"<color=lime>✓ Connected to Photon Master [State: {PhotonNetwork.NetworkClientState}]</color>");
        
        if (!PhotonNetwork.InLobby)
        {
            Debug.Log("<color=cyan>Joining Photon lobby...</color>");
            PhotonNetwork.JoinLobby();
        }
        
        OnMasterServerConnected?.Invoke();
    }

    public override void OnJoinedLobby()
    {
        Debug.Log("<color=lime>✓ Joined Photon lobby</color>");
        
        OnLobbyJoined?.Invoke();
        
        // Execute any pending room action first (e.g., receiver joining sender's room)
        // This must happen BEFORE auto-joining GLOBAL_LOBBY
        if (pendingRoomAction != null)
        {
            Debug.Log("<color=cyan>Executing pending room action...</color>");
            Action action = pendingRoomAction;
            pendingRoomAction = null;
            shouldSkipAutoJoinGlobalLobby = false;
            action.Invoke();
            return; // Don't auto-join GLOBAL_LOBBY
        }
        
        if (shouldSkipAutoJoinGlobalLobby)
        {
            Debug.Log("<color=yellow>Skipping auto-join GLOBAL_LOBBY</color>");
            shouldSkipAutoJoinGlobalLobby = false;
            return;
        }
        
        string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (currentScene == "Play Screen" || currentScene == "Main Menu")
        {
            JoinGlobalLobby();
        }
    }

    public void JoinGlobalLobby()
    {
        if (!PhotonNetwork.IsConnectedAndReady)
        {
            Debug.LogWarning("<color=yellow>Cannot join GLOBAL_LOBBY: Not connected to Photon yet</color>");
            return;
        }
        
        if (!PhotonNetwork.InLobby)
        {
            Debug.LogWarning("<color=yellow>Cannot join GLOBAL_LOBBY: Not in Photon lobby yet</color>");
            return;
        }
        
        if (PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom.Name == GLOBAL_LOBBY)
        {
            Debug.Log("<color=lime>Already in GLOBAL_LOBBY</color>");
            return;
        }
        
        RoomOptions roomOptions = new RoomOptions
        {
            MaxPlayers = 0,
            IsVisible = false,
            IsOpen = true,
            CleanupCacheOnLeave = false,
            PlayerTtl = 0
        };
        
        PhotonNetwork.JoinOrCreateRoom(GLOBAL_LOBBY, roomOptions, TypedLobby.Default);
        Debug.Log("<color=cyan>Joining GLOBAL_LOBBY...</color>");
    }


    public override void OnJoinedRoom()
    {
        base.OnJoinedRoom();
        
        string roomName = PhotonNetwork.CurrentRoom.Name;
        Debug.Log($"<color=lime>✓ Joined room: {roomName}</color>");
        
        SetPlayerProperties();
        
        if (roomName == GLOBAL_LOBBY)
        {
            Debug.Log($"<color=lime>✓ GLOBAL_LOBBY ({PhotonNetwork.CurrentRoom.PlayerCount} players online)</color>");
        }
        else if (roomName.StartsWith("Friend_"))
        {
            Debug.Log($"<color=lime>✓✓✓ FRIEND MATCH ROOM JOINED! Players: {PhotonNetwork.CurrentRoom.PlayerCount}/{PhotonNetwork.CurrentRoom.MaxPlayers}</color>");
        }
        
        OnRoomJoined?.Invoke();
    }
    
    private void SetPlayerProperties()
    {
        if (!PhotonNetwork.InRoom)
        {
            Debug.LogWarning("<color=yellow>⚠ Not in room, can't set custom properties</color>");
            return;
        }
        
        if (PlayFabAuthManager.Instance == null || !PlayFabAuthManager.Instance.IsAuthenticated)
        {
            Debug.LogWarning("<color=yellow>⚠ PlayFab not authenticated, can't set full player properties</color>");
            return;
        }
        
        string avatarName = "DefaultAvatar";
        if (AvatarManager.Instance != null)
        {
            avatarName = AvatarManager.Instance.GetCurrentAvatarName();
        }
        
        Hashtable playerProps = new Hashtable
        {
            { "PlayFabId", PlayFabAuthManager.Instance.PlayFabId },
            { "Username", PlayFabAuthManager.Instance.Username ?? "Player" },
            { "AvatarName", avatarName }
        };
        
        PhotonNetwork.LocalPlayer.SetCustomProperties(playerProps);
        Debug.Log($"<color=cyan>✓ Set player custom properties: PlayFabId={PlayFabAuthManager.Instance.PlayFabId}, Username={PlayFabAuthManager.Instance.Username}, AvatarName={avatarName}</color>");
    }

    public override void OnJoinRoomFailed(short returnCode, string message)
    {
        Debug.LogError($"<color=red>Failed to join room: {message}</color>");
        OnRoomJoinFailed?.Invoke(message);
    }

    public override void OnLeftRoom()
    {
        Debug.Log("<color=yellow>✓ Left room</color>");
        
        // Don't execute pendingRoomAction here - we need to wait until we're
        // back on the Master Server (OnJoinedLobby or OnConnectedToMaster)
        // Otherwise Photon will be in DisconnectingFromGameServer state
        
        OnRoomLeft?.Invoke();
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        Debug.Log($"<color=lime>Player joined: {newPlayer.NickName}</color>");
        OnPlayerJoinedRoom?.Invoke(newPlayer);
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        Debug.Log($"<color=yellow>Player left: {otherPlayer.NickName}</color>");
        OnPlayerLeft?.Invoke(otherPlayer);
    }
    
    public void CreateRoom(string roomName, RoomOptions roomOptions)
    {
        Debug.Log($"<color=magenta>CreateRoom called: roomName={roomName}, InRoom={PhotonNetwork.InRoom}, InLobby={PhotonNetwork.InLobby}, State={PhotonNetwork.NetworkClientState}</color>");
        
        if (PhotonNetwork.InRoom)
        {
            Debug.Log($"<color=yellow>Leaving current room to create: {roomName}</color>");
            pendingRoomAction = () => PhotonNetwork.CreateRoom(roomName, roomOptions);
            PhotonNetwork.LeaveRoom(false);
        }
        else if (PhotonNetwork.InLobby)
        {
            bool result = PhotonNetwork.CreateRoom(roomName, roomOptions);
            Debug.Log($"<color=cyan>PhotonNetwork.CreateRoom() called: {roomName}, returned: {result}</color>");
        }
        else
        {
            Debug.LogError($"<color=red>Cannot create room! Not in lobby. State={PhotonNetwork.NetworkClientState}</color>");
        }
    }
    
    public void JoinRoom(string roomName)
    {
        if (PhotonNetwork.InRoom)
        {
            Debug.Log($"<color=yellow>Leaving current room to join: {roomName}</color>");
            pendingRoomAction = () => PhotonNetwork.JoinRoom(roomName);
            PhotonNetwork.LeaveRoom(false);
        }
        else if (PhotonNetwork.InLobby)
        {
            PhotonNetwork.JoinRoom(roomName);
            Debug.Log($"<color=cyan>Joining room: {roomName}</color>");
        }
    }
    
    public void LeaveRoomAndReturnToGlobalLobby()
    {
        if (PhotonNetwork.InRoom)
        {
            pendingRoomAction = () => JoinGlobalLobby();
            PhotonNetwork.LeaveRoom();
            Debug.Log("<color=yellow>Leaving room, will rejoin GLOBAL_LOBBY...</color>");
        }
    }
    
    public void LeaveRoom()
    {
        if (PhotonNetwork.InRoom)
        {
            PhotonNetwork.LeaveRoom();
        }
    }
    
    public void LeaveRoomWithoutAutoJoin()
    {
        if (PhotonNetwork.InRoom)
        {
            shouldSkipAutoJoinGlobalLobby = true;
            PhotonNetwork.LeaveRoom();
            Debug.Log("<color=yellow>Leaving room, will NOT auto-join GLOBAL_LOBBY</color>");
        }
    }
    
    public void DisconnectAndCleanup()
    {
        if (PhotonNetwork.IsConnected)
        {
            Debug.Log("<color=yellow>Disconnecting from Photon and clearing session...</color>");
            
            pendingRoomAction = null;
            shouldSkipAutoJoinGlobalLobby = false;
            
            PhotonNetwork.Disconnect();
            
            Debug.Log("<color=lime>✓ Photon disconnected</color>");
        }
    }

    public override void OnCreateRoomFailed(short returnCode, string message)
{
    Debug.LogError($"<color=red>Failed to create room: {message} (Code: {returnCode})</color>");
    pendingRoomAction = null;
}

}
