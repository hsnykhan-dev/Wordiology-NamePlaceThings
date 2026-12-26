using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Photon.Pun;
using Photon.Realtime;
using Hashtable = ExitGames.Client.Photon.Hashtable;

public class PhotonMatchStateController : MonoBehaviourPunCallbacks
{
    public static PhotonMatchStateController Instance { get; private set; }
    
    public event Action<MatchState, MatchState> OnMatchStateChanged;
    public event Action OnGameDataReady;
    
    private MatchState currentState = MatchState.Idle;
    private string currentMatchId;
    private string currentDifficulty;
    private string opponentId;
    private bool isGeneratingGameData = false;
    private bool isReturningToMenu;
    
    private const string MATCH_STATE_KEY = "MatchState";
    private const string SENDER_ID_KEY = "SenderId";
    private const string DIFFICULTY_KEY = "Difficulty";
    private const string LETTER_KEY = "Letter";
    private const string CATEGORIES_KEY = "Categories";
    
    private void Awake()
    {
        Debug.Log($"<color=magenta>🚀 PhotonMatchStateController.Awake() - Instance={Instance}, this={this}</color>");
        
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning($"<color=yellow>⚠ Destroying duplicate PhotonMatchStateController</color>");
            Destroy(gameObject);
            return;
        }
        
        Instance = this;
        DontDestroyOnLoad(gameObject);
        
        Debug.Log($"<color=lime>✓ PhotonMatchStateController singleton initialized and set to DontDestroyOnLoad</color>");
    }
    
    public MatchState GetCurrentState() => currentState;
    public string GetCurrentMatchId() => currentMatchId;
    public string GetCurrentDifficulty() => currentDifficulty;
    
    public void SenderCreateMatchRoom(string friendPlayFabId, GameDifficulty difficulty, int playerCount, string roomName,
        bool bestOfThree = false)
    {
        Debug.Log($"<color=cyan>═══ SENDER: Creating match room for {friendPlayFabId} ═══</color>");
        
        currentMatchId = roomName;
        currentDifficulty = difficulty.ToString();
        opponentId = friendPlayFabId;
        
        PlayerPrefs.SetString("OpponentId", friendPlayFabId);
        PlayerPrefs.SetString("MatchId", currentMatchId);
        PlayerPrefs.SetString("Difficulty", currentDifficulty);
        PlayerPrefs.SetString("GameMode", "Friend");
        PlayerPrefs.SetInt("PlayerCount", playerCount);
        PlayerPrefs.Save();
        
        RoomOptions roomOptions = new RoomOptions
        {
            MaxPlayers = (byte)playerCount,
            IsVisible = false,
            IsOpen = true,
            PlayerTtl = 30000,
            EmptyRoomTtl = 30000,
            CustomRoomProperties = new Hashtable
            {
                { MATCH_STATE_KEY, (int)MatchState.InviteSent },
                { SENDER_ID_KEY, PlayFabAuthManager.Instance.PlayFabId },
                { DIFFICULTY_KEY, currentDifficulty },
                { OnlineMatchSeries.FormatKey, playerCount == 2 && bestOfThree }
            },
            CustomRoomPropertiesForLobby = new string[] { MATCH_STATE_KEY, DIFFICULTY_KEY }
        };
        
        Debug.Log($"<color=yellow>🎯 Creating room with MaxPlayers={playerCount}</color>");
        PhotonNetworkManager.Instance.CreateRoom(currentMatchId, roomOptions);
        Debug.Log($"<color=lime>✓ SENDER: Creating room {currentMatchId} with MatchState=InviteSent</color>");
    }
    
    public void ReceiverJoinMatchRoom(string matchId, string senderPlayFabId, GameDifficulty difficulty, int playerCount, string gameMode)
    {
        Debug.Log($"<color=cyan>═══ RECEIVER: Joining match room {matchId} (GameMode: {gameMode}) ═══</color>");
        
        currentMatchId = matchId;
        currentDifficulty = difficulty.ToString();
        opponentId = senderPlayFabId;
        
        PlayerPrefs.SetString("OpponentId", senderPlayFabId);
        PlayerPrefs.SetString("MatchId", matchId);
        PlayerPrefs.SetString("Difficulty", currentDifficulty);
        PlayerPrefs.SetString("GameMode", gameMode);
        PlayerPrefs.SetInt("PlayerCount", playerCount);
        PlayerPrefs.Save();
        
        // Set custom properties so sender can identify us
        Hashtable playerProps = new Hashtable
        {
            { "PlayFabId", PlayFabAuthManager.Instance.PlayFabId },
            { "Username", PlayFabAuthManager.Instance.Username }
        };
        PhotonNetwork.LocalPlayer.SetCustomProperties(playerProps);
        Debug.Log($"<color=cyan>RECEIVER: Set custom properties PlayFabId={PlayFabAuthManager.Instance.PlayFabId}</color>");
        
        PhotonNetworkManager.Instance.JoinRoom(matchId);
    }
    
    public override void OnJoinedRoom()
    {
        Debug.Log($"<color=magenta>🔔 PhotonMatchStateController.OnJoinedRoom() CALLED! GameObject={gameObject.name}, enabled={enabled}, InRoom={PhotonNetwork.InRoom}</color>");
        
        base.OnJoinedRoom();
        
        if (!PhotonNetwork.InRoom)
        {
            Debug.LogError("<color=red>❌ Not in room despite OnJoinedRoom callback!</color>");
            return;
        }
        
        string roomName = PhotonNetwork.CurrentRoom.Name;
        Debug.Log($"<color=cyan>📍 Current room name: {roomName}</color>");
        
        if (roomName == "GLOBAL_LOBBY" || roomName == "GlobalLobby")
        {
            Debug.Log($"<color=yellow>⚠ Ignoring GLOBAL_LOBBY room - not a match room</color>");
            currentState = MatchState.Idle;
            return;
        }
        
        if (!roomName.StartsWith("Friend_") && !roomName.StartsWith("World_") && !roomName.StartsWith("WorldMatch_"))
        {
            Debug.LogWarning($"<color=yellow>⚠ Joined room '{roomName}' which is not a recognized match room. Ignoring.</color>");
            currentState = MatchState.Idle;
            return;
        }
        
        Debug.Log($"<color=lime>✓✓✓ MATCH ROOM JOINED: {roomName}, IsMasterClient={PhotonNetwork.IsMasterClient}, PlayerCount={PhotonNetwork.CurrentRoom.PlayerCount}/{PhotonNetwork.CurrentRoom.MaxPlayers}</color>");
        
        if (!PhotonNetwork.IsMasterClient)
        {
            // RECEIVER: Just show waiting UI, DO NOT call SetMatchState
            // because that would trigger the sender to auto-start!
            Debug.Log("<color=cyan>🎯 RECEIVER: Showing waiting screen...</color>");
            
            int playerCount = PlayerPrefs.GetInt("PlayerCount", 2);
            // Unified UI handling for N-player matches
            ShowMatchAcceptedScreen(playerCount);
        }
        else
        {
            Debug.Log($"<color=cyan>👑 SENDER (MasterClient): Waiting for receiver... Current PlayerCount={PhotonNetwork.CurrentRoom.PlayerCount}</color>");
            
            // For Friend matches, DO NOT auto-start - wait for host to press START button
            // For World matches, can auto-start when all players join
            bool isFriendMatch = roomName.StartsWith("Friend_");
            
            if (!isFriendMatch && PhotonNetwork.CurrentRoom.PlayerCount == PhotonNetwork.CurrentRoom.MaxPlayers)
            {
                Debug.Log("<color=lime>👥 World match: Receiver already in room! Setting state immediately...</color>");
                SetMatchState(MatchState.InviteAccepted);
            }
            else if (isFriendMatch)
            {
                Debug.Log("<color=yellow>⏸ Friend match: Waiting for host to press START button...</color>");
            }
        }
    }
    
    public override void OnPlayerEnteredRoom(Photon.Realtime.Player newPlayer)
{
    base.OnPlayerEnteredRoom(newPlayer);
    
    Debug.Log($"<color=magenta>═══ OnPlayerEnteredRoom ═══</color>");
    Debug.Log($"<color=lime>  Player: {newPlayer.NickName}</color>");
    Debug.Log($"<color=cyan>  IsMasterClient: {PhotonNetwork.IsMasterClient}</color>");
    Debug.Log($"<color=cyan>  CustomProperties: {(newPlayer.CustomProperties != null ? newPlayer.CustomProperties.Count : 0)}</color>");
    
    int playerCount = PlayerPrefs.GetInt("PlayerCount", 2);
    Debug.Log($"<color=cyan>  PlayerCount from PlayerPrefs: {playerCount}</color>");
    
    // Update waiting screen for receivers (route to appropriate UI based on player count)
    if (!PhotonNetwork.IsMasterClient)
    {
        Debug.Log($"<color=yellow>  RECEIVER: Handling player join...</color>");
        
        if (newPlayer.CustomProperties.ContainsKey("PlayFabId"))
        {
            string playerId = newPlayer.CustomProperties["PlayFabId"].ToString();
            Debug.Log($"<color=cyan>  PlayFabId: {playerId}</color>");
            
            if (playerCount > 2)
            {
                Debug.Log($"<color=cyan>  4-player match: Notifying Friend4PlayerWaitingUI...</color>");
                // Notify Friend4PlayerWaitingUI for 4-player friend matches
                if (Friend4PlayerWaitingUI.Instance != null)
                {
                    Friend4PlayerWaitingUI.Instance.OnPlayerJoined(playerId);
                }
                else
                {
                    Debug.LogError($"<color=red>  ❌ Friend4PlayerWaitingUI.Instance is NULL!</color>");
                }
            }
            else
            {
                Debug.Log($"<color=cyan>  2-player match: Notifying FriendReceiverWaitingUI...</color>");
                // Notify FriendReceiverWaitingUI for 2-player friend matches
                if (FriendReceiverWaitingUI.Instance != null)
                {
                    FriendReceiverWaitingUI.Instance.OnPlayerJoined(playerId);
                }
                else
                {
                    Debug.LogError($"<color=red>  ❌ FriendReceiverWaitingUI.Instance is NULL!</color>");
                }
            }
        }
        else
        {
            Debug.LogWarning($"<color=yellow>  ⚠ newPlayer.CustomProperties does not contain PlayFabId!</color>");
        }
    }
    
    // For sender/host, update appropriate UI based on player count
    if (PhotonNetwork.IsMasterClient)
    {
        Debug.Log($"<color=yellow>  HOST: Handling player join...</color>");
        
        // Check if this is a World match
        string roomName = PhotonNetwork.CurrentRoom.Name;
        bool isWorldMatch = roomName.StartsWith("World") || roomName.StartsWith("WorldMatch_");
        
        if (isWorldMatch && PhotonNetwork.CurrentRoom.PlayerCount == PhotonNetwork.CurrentRoom.MaxPlayers)
        {
            Debug.Log($"<color=lime>🌍 WORLD MATCH: Receiver joined! Generating game data...</color>");
            SetMatchState(MatchState.InviteAccepted);
        }
        
        if (newPlayer.CustomProperties.ContainsKey("PlayFabId"))
        {
            string playerId = newPlayer.CustomProperties["PlayFabId"].ToString();
            Debug.Log($"<color=cyan>  PlayFabId: {playerId}</color>");
            
            string avatarName = "DefaultAvatar";
            if (newPlayer.CustomProperties.ContainsKey("AvatarName"))
            {
                avatarName = newPlayer.CustomProperties["AvatarName"].ToString();
            }
            
            UserPublicProfile profile = new UserPublicProfile
            {
                userId = playerId,
                username = newPlayer.NickName,
                avatarName = avatarName
            };
            
            if (playerCount > 2)
            {
                Debug.Log($"<color=cyan>  4-player match: Notifying FriendInviteLobbyManager...</color>");
                if (FriendInviteLobbyManager.Instance != null)
                {
                    FriendInviteLobbyManager.Instance.OnPlayerJoined(playerId, profile);
                }
                else
                {
                    Debug.LogWarning($"<color=yellow>  ⚠ HOST but FriendInviteLobbyManager.Instance is NULL!</color>");
                }
            }
            else
            {
                Debug.Log($"<color=cyan>  2-player match: SenderWaitingWindow handles this via Event Code 2</color>");
            }
        }
        else
        {
            Debug.LogWarning($"<color=yellow>  ⚠ newPlayer.CustomProperties does not contain PlayFabId!</color>");
        }
    }
    
    Debug.Log($"<color=magenta>═══ OnPlayerEnteredRoom Complete ═══</color>");
}

public override void OnPlayerLeftRoom(Photon.Realtime.Player otherPlayer)
{
    base.OnPlayerLeftRoom(otherPlayer);

    if (OnlineMatchSeries.IsActive && PhotonNetwork.CurrentRoom.CustomProperties.ContainsKey(OnlineMatchSeries.RoundKey))
    {
        if (!OnlineMatchSeries.Scoreboard.IsFinal)
            StartCoroutine(LeaveRoomAndReturnToMenu());
        return;
    }

    if (PhotonNetwork.CurrentRoom == null ||
        !PhotonNetwork.CurrentRoom.Name.StartsWith("Friend_", StringComparison.Ordinal))
        return;
    
    Debug.Log($"<color=yellow>Player left room: {otherPlayer.NickName}</color>");
    
    int playerCount = PlayerPrefs.GetInt("PlayerCount", 2);
    
    // Update waiting screen for receivers (route to appropriate UI based on player count)
    if (!PhotonNetwork.IsMasterClient)
    {
        if (otherPlayer.CustomProperties.ContainsKey("PlayFabId"))
        {
            string playerId = otherPlayer.CustomProperties["PlayFabId"].ToString();
            
            if (playerCount > 2)
            {
                // Notify Friend4PlayerWaitingUI for 4-player friend matches
                if (Friend4PlayerWaitingUI.Instance != null)
                {
                    Friend4PlayerWaitingUI.Instance.OnPlayerLeft(playerId);
                }
            }
            else
            {
                // Notify FriendReceiverWaitingUI for 2-player friend matches
                if (FriendReceiverWaitingUI.Instance != null)
                {
                    FriendReceiverWaitingUI.Instance.OnPlayerLeft(playerId);
                }
            }
        }
    }
    
    // For sender, update lobby
    if (PhotonNetwork.IsMasterClient && FriendInviteLobbyManager.Instance != null)
    {
        if (otherPlayer.CustomProperties.ContainsKey("PlayFabId"))
        {
            string playerId = otherPlayer.CustomProperties["PlayFabId"].ToString();
            FriendInviteLobbyManager.Instance.OnPlayerLeft(playerId);
        }
    }
}

    public override void OnPlayerPropertiesUpdate(Player targetPlayer, Hashtable changedProps)
    {
        if (!changedProps.ContainsKey(OnlineMatchSeries.ReadyKey) || !OnlineMatchSeries.CanAdvance() ||
            !TryGetSyncedGameData(out _, out List<Category> categories)) return;

        int round = OnlineMatchSeries.RoundNumber;
        string letters = OnlineMatchSeries.Letters;
        char letter = AlphabetManager.SelectPlayableLetter(categories, letters);
        PhotonNetwork.CurrentRoom.SetCustomProperties(new Hashtable
        {
            { OnlineMatchSeries.RoundKey, round + 1 },
            { OnlineMatchSeries.LettersKey, letters + letter },
            { LETTER_KEY, letter.ToString() },
            { PhotonMatchManager.StopCallerKey, 0 },
            { MATCH_STATE_KEY, (int)MatchState.Loading }
        }, new Hashtable { { OnlineMatchSeries.RoundKey, round } });
    }

    
    public override void OnRoomPropertiesUpdate(Hashtable propertiesThatChanged)
    {
        Debug.Log($"<color=magenta>🔔 PhotonMatchStateController.OnRoomPropertiesUpdate() CALLED! Properties count: {propertiesThatChanged.Count}</color>");
        
        base.OnRoomPropertiesUpdate(propertiesThatChanged);
        
        foreach (var key in propertiesThatChanged.Keys)
        {
            Debug.Log($"<color=cyan>  📦 Property changed: {key} = {propertiesThatChanged[key]}</color>");
        }
        
        if (propertiesThatChanged.ContainsKey(MATCH_STATE_KEY))
        {
            int stateValue = (int)propertiesThatChanged[MATCH_STATE_KEY];
            MatchState newState = (MatchState)stateValue;
            MatchState previousState = currentState;
            currentState = newState;
            
            Debug.Log($"<color=yellow>🔄 MatchState changed: {previousState} → {newState} (IsMaster: {PhotonNetwork.IsMasterClient})</color>");
            
            OnMatchStateChanged?.Invoke(previousState, newState);
            
            HandleStateTransition(newState);
        }
        else
        {
            Debug.Log($"<color=yellow>⚠ OnRoomPropertiesUpdate but no MatchState change</color>");
        }
    }
    
    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        base.OnMasterClientSwitched(newMasterClient);
        
        Debug.Log($"<color=orange>👑 PhotonMatchStateController: Master switched to {newMasterClient.NickName}, Am I Master? {PhotonNetwork.IsMasterClient}</color>");
        
        if (PhotonNetwork.IsMasterClient && PhotonNetwork.CurrentRoom != null &&
            PhotonNetwork.CurrentRoom.Name.StartsWith("Friend_", StringComparison.Ordinal))
        {
            int playerCount = PhotonNetwork.CurrentRoom.PlayerCount;
            
            Debug.Log($"<color=yellow>🚨 I became master! PlayerCount: {playerCount}, CurrentState: {currentState}</color>");
            
            if (playerCount == 1 && (currentState == MatchState.Idle || currentState == MatchState.InviteSent))
            {
                Debug.Log("<color=yellow>🚨 RECEIVER: Host left during waiting phase! Match cancelled.</color>");
                
                if (FriendReceiverWaitingUI.Instance != null)
                {
                    FriendReceiverWaitingUI.Instance.OnHostCancelledMatch();
                }
                
                if (Friend4PlayerWaitingUI.Instance != null)
                {
                    Friend4PlayerWaitingUI.Instance.OnHostCancelledMatch();
                }
            }
        }
    }
    
    private void HandleStateTransition(MatchState newState)
    {
        switch (newState)
        {
            case MatchState.InviteSent:
                HandleInviteSent();
                break;
                
            case MatchState.InviteAccepted:
                HandleInviteAccepted();
                break;
                
            case MatchState.Preparing:
                HandlePreparing();
                break;
                
            case MatchState.Loading:
                HandleLoading();
                break;
                
            case MatchState.Playing:
                HandlePlaying();
                break;
                
            case MatchState.Results:
                HandleResults();
                break;
                
            case MatchState.Finished:
                HandleFinished();
                break;
        }
    }
    
    private void HandleInviteSent()
    {
        if (PhotonNetwork.IsMasterClient)
        {
            Debug.Log("<color=cyan>📤 SENDER: Invite sent, waiting for receiver...</color>");
        }
    }
    
    private void HandleInviteAccepted()
{
    Debug.Log($"<color=lime>✅✅✅ HandleInviteAccepted CALLED! IsMaster={PhotonNetwork.IsMasterClient}, isGeneratingGameData={isGeneratingGameData}</color>");
    
    int playerCount = PlayerPrefs.GetInt("PlayerCount", 2);
    
    // RECEIVER: Update waiting UI to show "Match is starting..."
    if (!PhotonNetwork.IsMasterClient)
    {
        Debug.Log("<color=cyan>🎯 RECEIVER: Host started match, updating waiting screen...</color>");
        
        if (FriendReceiverWaitingUI.Instance != null)
        {
            FriendReceiverWaitingUI.Instance.OnHostStartedMatch();
        }
        
        if (Friend4PlayerWaitingUI.Instance != null)
        {
            Friend4PlayerWaitingUI.Instance.OnHostStartedMatch();
        }
        
        // Don't show the match accepted screen again if already showing
        // The waiting screen will be closed when the scene loads
        return;
    }
    
    // SENDER: Generate game data
    if (PhotonNetwork.IsMasterClient)
    {
        if (isGeneratingGameData)
        {
            Debug.LogWarning("<color=yellow>⚠ MASTER: Already generating game data, skipping duplicate call</color>");
            return;
        }
        
        if (PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(DIFFICULTY_KEY, out object difficultyValue) &&
            difficultyValue is string roomDifficulty)
        {
            currentDifficulty = roomDifficulty;
        }
        
        isGeneratingGameData = true;
        
        GameDifficulty difficulty = ParseDifficulty(currentDifficulty);
        
        Debug.Log($"<color=cyan>👑 MASTER: Generating game data for {playerCount} players, Difficulty={difficulty}</color>");
        
        StartCoroutine(GenerateAndSyncGameData(difficulty));
    }
}

private void ShowMatchAcceptedScreen(int playerCount)
{
    string hostId = PlayerPrefs.GetString("OpponentId", "");
    string difficulty = PlayerPrefs.GetString("Difficulty", "Easy");
    string gameMode = PlayerPrefs.GetString("GameMode", "Friend");
    
    Debug.Log($"<color=magenta>🎯 ShowMatchAcceptedScreen - PlayerCount: {playerCount}, GameMode: {gameMode}</color>");
    
    // Get host info from Photon room
    string hostUsername = "Host";
    string hostRank = "Unranked";
    int hostRankTier = 0;
    string hostDisplayId = "";
    
    foreach (var player in PhotonNetwork.PlayerList)
    {
        if (player.IsMasterClient)
        {
            if (player.CustomProperties.ContainsKey("Username"))
            {
                hostUsername = player.CustomProperties["Username"].ToString();
            }
            if (player.CustomProperties.ContainsKey("Rank"))
            {
                hostRank = player.CustomProperties["Rank"].ToString();
            }
            if (player.CustomProperties.ContainsKey("RankTier"))
            {
                hostRankTier = (int)player.CustomProperties["RankTier"];
            }
            if (player.CustomProperties.ContainsKey("DisplayId"))
            {
                hostDisplayId = player.CustomProperties["DisplayId"].ToString();
            }
            break;
        }
    }
    
    // ROUTE BASED ON GAME MODE AND PLAYER COUNT
    if (gameMode == "World")
    {
        // WORLD SYSTEM - 2-player only for now
        if (playerCount == 2)
        {
            Debug.Log("<color=cyan>🌍 WORLD RECEIVER: Match already handled by World2PlayerReceiverWindow, skipping...</color>");
            // World 2-player receiver window is already shown by PhotonWorldChallengeManager
            // Do nothing here to avoid duplicate UI
        }
        else
        {
            Debug.LogWarning($"<color=yellow>⚠ World {playerCount}-player not yet implemented!</color>");
        }
    }
    else // Friend system
    {
        if (playerCount > 2)
        {
            // Use Friend4PlayerWaitingUI for 4-player friend matches
            if (Friend4PlayerWaitingUI.Instance != null)
            {
                MultiPlayerInvite multiInvite = new MultiPlayerInvite
                {
                    hostId = hostId,
                    hostUsername = hostUsername,
                    hostDisplayId = hostDisplayId,
                    playerCount = playerCount,
                    acceptedPlayerIds = new System.Collections.Generic.List<string>()
                };
                
                Friend4PlayerWaitingUI.Instance.ShowWaitingScreen(multiInvite);
                Debug.Log($"<color=lime>✓ FRIEND SYSTEM: Showing 4-player waiting screen</color>");
            }
            else
            {
                Debug.LogError("<color=red>❌ Friend4PlayerWaitingUI.Instance is NULL!</color>");
            }
        }
        else
        {
            // Use FriendReceiverWaitingUI for 2-player FRIEND matches
            GameInvite invite = new GameInvite
            {
                senderId = hostId,
                senderUsername = hostUsername,
                senderRank = hostRank,
                senderRankTier = hostRankTier,
                difficulty = difficulty,
                playerCount = playerCount
            };
            
            if (FriendReceiverWaitingUI.Instance != null)
            {
                FriendReceiverWaitingUI.Instance.ShowWaitingScreen(invite);
                Debug.Log($"<color=lime>✓ FRIEND SYSTEM: Showing 2-player receiver waiting screen</color>");
            }
            else
            {
                Debug.LogError("<color=red>❌ FriendReceiverWaitingUI.Instance is NULL!</color>");
            }
        }
    }
}

[System.Obsolete("Use ShowMatchAcceptedScreen instead")]
private void Show2PlayerMatchAcceptedScreen()
{
    string opponentId = PlayerPrefs.GetString("OpponentId", "");
    string difficulty = PlayerPrefs.GetString("Difficulty", "Easy");
    
    // Get opponent info from Photon room
    string opponentUsername = "Opponent";
    string opponentRank = "Unranked";
    int opponentRankTier = 0;
    
    foreach (var player in PhotonNetwork.PlayerList)
    {
        if (player.IsMasterClient)
        {
            if (player.CustomProperties.ContainsKey("Username"))
            {
                opponentUsername = player.CustomProperties["Username"].ToString();
            }
            if (player.CustomProperties.ContainsKey("Rank"))
            {
                opponentRank = player.CustomProperties["Rank"].ToString();
            }
            if (player.CustomProperties.ContainsKey("RankTier"))
            {
                opponentRankTier = (int)player.CustomProperties["RankTier"];
            }
            break;
        }
    }
    
    GameInvite invite = new GameInvite
    {
        senderId = opponentId,
        senderUsername = opponentUsername,
        senderRank = opponentRank,
        senderRankTier = opponentRankTier,
        difficulty = difficulty
    };
    
    if (FriendReceiverWaitingUI.Instance != null)
    {
        FriendReceiverWaitingUI.Instance.ShowWaitingScreen(invite);
        Debug.Log("<color=lime>✓ FRIEND SYSTEM 2-Player: Showing Receiver Waiting screen</color>");
    }
        else
    {
        Debug.LogError("<color=red>❌ FriendReceiverWaitingUI.Instance is NULL!</color>");
    }

    }

[System.Obsolete("Use ShowMatchAcceptedScreen instead")]
private void Show4PlayerWaitingScreen()
{
    string hostId = PlayerPrefs.GetString("OpponentId", "");
    string difficulty = PlayerPrefs.GetString("Difficulty", "Easy");
    
    // Get host info
    string hostUsername = "Host";
    string hostDisplayId = hostId.Length > 8 ? hostId.Substring(0, 8) : hostId;
    
    foreach (var player in PhotonNetwork.PlayerList)
    {
        if (player.IsMasterClient)
        {
            if (player.CustomProperties.ContainsKey("Username"))
            {
                hostUsername = player.CustomProperties["Username"].ToString();
            }
            if (player.CustomProperties.ContainsKey("DisplayId"))
            {
                hostDisplayId = player.CustomProperties["DisplayId"].ToString();
            }
            break;
        }
    }
    
    // Create invite object
    MultiPlayerInvite invite = new MultiPlayerInvite
    {
        hostId = hostId,
        hostUsername = hostUsername,
        hostDisplayId = hostDisplayId,
        difficulty = difficulty,
        playerCount = 4
    };
    
    // Add current players (excluding host and self)
    string localPlayerId = PlayFabAuthManager.Instance.PlayFabId;
    foreach (var player in PhotonNetwork.PlayerList)
    {
        if (!player.IsMasterClient && player.CustomProperties.ContainsKey("PlayFabId"))
        {
            string playerId = player.CustomProperties["PlayFabId"].ToString();
            if (playerId != localPlayerId)
            {
                invite.acceptedPlayerIds.Add(playerId);
            }
        }
    }
    
    if (Friend4PlayerWaitingUI.Instance != null)
    {
        Friend4PlayerWaitingUI.Instance.ShowWaitingScreen(invite);
        Debug.Log("<color=lime>✓ FRIEND SYSTEM 4-Player: Showing Waiting for Players screen</color>");
    }
    else
    {
        Debug.LogError("WaitingForPlayersUI.Instance is NULL!");
    }
}

    
    private IEnumerator GenerateGameDataAndLoad()
    {
        Debug.Log($"<color=cyan>🎮 MASTER: GenerateGameDataAndLoad coroutine started. Difficulty={currentDifficulty}</color>");
        yield return new WaitForSeconds(3f);
        
        Debug.Log("<color=cyan>🎲 MASTER: Selecting alphabet and categories...</color>");
        
        var selectedCategories = GenerateCategories(currentDifficulty);
        char selectedLetter = AlphabetManager.SelectPlayableLetter(selectedCategories);
        Debug.Log($"<color=cyan>  Selected Letter: {selectedLetter}</color>");
        
        Debug.Log($"<color=cyan>  Generated {selectedCategories.Count} categories: {string.Join(", ", selectedCategories)}</color>");
        
        string categoriesStr = string.Join(",", selectedCategories.Select(c => c.ToString()));
        Debug.Log($"<color=cyan>  Categories string: '{categoriesStr}' (length={categoriesStr.Length})</color>");
        
        Hashtable gameData = new Hashtable
        {
            { PhotonMatchManager.StopCallerKey, 0 },
            { LETTER_KEY, selectedLetter.ToString() },
            { CATEGORIES_KEY, categoriesStr }
        };
        
        Debug.Log($"<color=cyan>  Setting room properties: Letter={gameData[LETTER_KEY]}, Categories={gameData[CATEGORIES_KEY]}</color>");
        PhotonNetwork.CurrentRoom.SetCustomProperties(gameData);
        
        Debug.Log($"<color=lime>✓ MASTER: Game data set: Letter={selectedLetter}, Categories={selectedCategories.Count}</color>");
        Debug.Log($"<color=cyan>🕐 MASTER: Waiting 2 seconds for Photon to sync properties to all clients...</color>");
        
        yield return new WaitForSeconds(2f);
        
        Debug.Log($"<color=lime>✓ MASTER: Property sync wait complete, now loading screen...</color>");
        SetMatchState(MatchState.Loading);
    }
    
    private GameDifficulty ParseDifficulty(string difficultyStr)
{
    if (string.IsNullOrEmpty(difficultyStr))
    {
        Debug.LogWarning("<color=yellow>Difficulty string is null or empty, defaulting to Easy</color>");
        return GameDifficulty.Easy;
    }
    
    if (System.Enum.TryParse<GameDifficulty>(difficultyStr, true, out GameDifficulty result))
    {
        return result;
    }
    
    Debug.LogWarning($"<color=yellow>Could not parse difficulty '{difficultyStr}', defaulting to Easy</color>");
    return GameDifficulty.Easy;
}

private IEnumerator GenerateAndSyncGameData(GameDifficulty difficulty)
{
    Debug.Log($"<color=cyan>🎮 MASTER: GenerateAndSyncGameData coroutine started. Difficulty={difficulty}</color>");
    yield return new WaitForSeconds(3f);

    if (!PhotonNetwork.InRoom || !PhotonNetwork.IsMasterClient ||
        (OnlineMatchSeries.IsActive &&
            (PhotonNetwork.CurrentRoom.PlayerCount != 2 || PhotonNetwork.PlayerList.Any(player => player.IsInactive))))
    {
        isGeneratingGameData = false;
        yield break;
    }
    
    Debug.Log("<color=cyan>🎲 MASTER: Selecting alphabet and categories...</color>");
    
    var selectedCategories = GenerateCategories(difficulty.ToString());
    char selectedLetter = AlphabetManager.SelectPlayableLetter(selectedCategories);
    Debug.Log($"<color=cyan>  Selected Letter: {selectedLetter}</color>");
    
    Debug.Log($"<color=cyan>  Generated {selectedCategories.Count} categories: {string.Join(", ", selectedCategories)}</color>");
    
    string categoriesStr = string.Join(",", selectedCategories.Select(c => c.ToString()));
    Debug.Log($"<color=cyan>  Categories string: '{categoriesStr}' (length={categoriesStr.Length})</color>");
    
    Hashtable gameData = new Hashtable
    {
        { PhotonMatchManager.StopCallerKey, 0 },
        { LETTER_KEY, selectedLetter.ToString() },
        { CATEGORIES_KEY, categoriesStr }
    };

    if (OnlineMatchSeries.IsActive)
    {
        PhotonNetwork.CurrentRoom.IsOpen = false;
        gameData[OnlineMatchSeries.RoundKey] = 1;
        gameData[OnlineMatchSeries.LettersKey] = selectedLetter.ToString();
        gameData[OnlineMatchSeries.FirstActorKey] = PhotonNetwork.PlayerList.Min(player => player.ActorNumber);
    }
    
    Debug.Log($"<color=cyan>  Setting room properties: Letter={gameData[LETTER_KEY]}, Categories={gameData[CATEGORIES_KEY]}</color>");
    PhotonNetwork.CurrentRoom.SetCustomProperties(gameData);
    
    Debug.Log($"<color=lime>✓ MASTER: Game data set: Letter={selectedLetter}, Categories={selectedCategories.Count}</color>");
    Debug.Log($"<color=cyan>🕐 MASTER: Waiting 2 seconds for Photon to sync properties to all clients...</color>");
    
    yield return new WaitForSeconds(2f);
    
    Debug.Log($"<color=lime>✓ MASTER: Property sync wait complete, now loading screen...</color>");
    SetMatchState(MatchState.Loading);
    
    isGeneratingGameData = false;
}

    private void HandlePreparing()
    {
        Debug.Log($"<color=yellow>⚠ Preparing state reached (should be skipped in friend matches)</color>");
    }
    
    private void HandleLoading()
    {
        Debug.Log($"<color=lime>🎬 BOTH: Loading screen starting... IsMaster={PhotonNetwork.IsMasterClient}</color>");

        World2PlayerSenderWindow.Instance?.HideWindow();
        World2PlayerReceiverWindow.Instance?.HideWindow();
        
        // Close receiver waiting UI if it's open
        if (FriendReceiverWaitingUI.Instance != null)
        {
            FriendReceiverWaitingUI.Instance.HideWaitingScreen();
        }
        
        if (Friend4PlayerWaitingUI.Instance != null)
        {
            Friend4PlayerWaitingUI.Instance.HideWaitingScreen();
        }
        
        // Close friend invite lobby if it's open
        if (FriendInviteLobbyManager.Instance != null)
        {
            FriendInviteLobbyManager.Instance.CloseLobby();
        }
        
        SceneManager.LoadScene("Loading Screen");
    }

    public void ReturnToMenu()
    {
        StartCoroutine(LeaveRoomAndReturnToMenu());
    }
    
    private void HandlePlaying()
    {
        Debug.Log($"<color=lime>✓ BOTH: Match started! IsMaster={PhotonNetwork.IsMasterClient}</color>");
        
        OnGameDataReady?.Invoke();
    }
    
    private void HandleResults()
    {
        Debug.Log($"<color=yellow>📊 BOTH: Showing results... IsMaster={PhotonNetwork.IsMasterClient}</color>");
    }
    
    private void HandleFinished()
    {
        Debug.Log($"<color=cyan>🏁 BOTH: HandleFinished() called! IsMaster={PhotonNetwork.IsMasterClient}</color>");
        
        StartCoroutine(LeaveRoomAndReturnToMenu());
    }
    
    private IEnumerator LeaveRoomAndReturnToMenu()
    {
        if (isReturningToMenu) yield break;
        isReturningToMenu = true;
        Debug.Log("<color=cyan>🏁 LeaveRoomAndReturnToMenu coroutine started</color>");
        yield return new WaitForSeconds(2f);
        
        bool leftRoomSuccessfully = false;
        bool joinedGlobalLobby = false;
        
        if (PhotonNetwork.InRoom)
        {
            string currentRoomName = PhotonNetwork.CurrentRoom.Name;
            Debug.Log($"<color=yellow>🚪 Leaving match room '{currentRoomName}' to return to menu...</color>");
            
            System.Action onLeftRoom = null;
            onLeftRoom = () =>
            {
                PhotonNetworkManager.Instance.OnRoomLeft -= onLeftRoom;
                Debug.Log("<color=lime>✓ Left match room successfully</color>");
                leftRoomSuccessfully = true;
            };
            
            PhotonNetworkManager.Instance.OnRoomLeft += onLeftRoom;
            PhotonNetwork.LeaveRoom();
            
            float timeout = 0f;
            while (!leftRoomSuccessfully && timeout < 5f)
            {
                timeout += Time.deltaTime;
                yield return null;
            }
            
            if (!leftRoomSuccessfully)
            {
                Debug.LogWarning("<color=yellow>⚠ Timeout waiting for OnLeftRoom, proceeding anyway...</color>");
            }
        }
        else
        {
            Debug.LogWarning("<color=yellow>⚠ Already left room</color>");
        }
        
        Debug.Log("<color=cyan>Waiting for OnJoinedLobby before joining GLOBAL_LOBBY...</color>");
        
        System.Action onJoinedLobby = null;
        onJoinedLobby = () =>
        {
            PhotonNetworkManager.Instance.OnLobbyJoined -= onJoinedLobby;
            Debug.Log("<color=lime>✓ Rejoined Photon lobby, now joining GLOBAL_LOBBY...</color>");
            PhotonNetworkManager.Instance.JoinGlobalLobby();
            joinedGlobalLobby = true;
        };
        
        if (PhotonNetwork.InLobby)
        {
            Debug.Log("<color=lime>✓ Already in Photon lobby, joining GLOBAL_LOBBY...</color>");
            PhotonNetworkManager.Instance.JoinGlobalLobby();
            joinedGlobalLobby = true;
        }
        else
        {
            PhotonNetworkManager.Instance.OnLobbyJoined += onJoinedLobby;
            
            float lobbyTimeout = 0f;
            while (!joinedGlobalLobby && lobbyTimeout < 5f)
            {
                lobbyTimeout += Time.deltaTime;
                yield return null;
            }
            
            if (!joinedGlobalLobby)
            {
                Debug.LogWarning("<color=yellow>⚠ Timeout waiting for OnJoinedLobby, trying to join GLOBAL_LOBBY anyway...</color>");
                PhotonNetworkManager.Instance.OnLobbyJoined -= onJoinedLobby;
                if (PhotonNetwork.InLobby)
                {
                    PhotonNetworkManager.Instance.JoinGlobalLobby();
                }
            }
        }
        
        yield return new WaitForSeconds(0.5f);
        
        currentState = MatchState.Idle;
        currentMatchId = null;
        currentDifficulty = null;
        opponentId = null;
        isGeneratingGameData = false;
        isReturningToMenu = false;
        
        Debug.Log("<color=lime>✓ Match state reset, loading Main Menu...</color>");
        SceneManager.LoadScene("Main Menu");
    }
    
    public void SetMatchState(MatchState newState)
    {
        if (!PhotonNetwork.InRoom)
        {
            Debug.LogError("<color=red>Cannot set MatchState - not in room!</color>");
            return;
        }
        
        if (!PhotonNetwork.IsMasterClient)
        {
            if (newState != MatchState.InviteAccepted)
            {
                Debug.LogWarning($"<color=yellow>Only MasterClient can set MatchState to {newState}</color>");
                return;
            }
        }
        
        Hashtable props = new Hashtable
        {
            { MATCH_STATE_KEY, (int)newState }
        };
        
        PhotonNetwork.CurrentRoom.SetCustomProperties(props);
        
        Debug.Log($"<color=lime>✓ Set MatchState = {newState}</color>");
    }
    
    public void StartMatch()
    {
        if (PhotonNetwork.IsMasterClient)
        {
            SetMatchState(MatchState.Playing);
        }
    }
    
    public void EndMatch()
    {
        if (PhotonNetwork.IsMasterClient)
        {
            SetMatchState(MatchState.Results);
        }
    }
    
    public void FinishMatch()
    {
        Debug.Log($"<color=cyan>🏁 FinishMatch() called! IsMaster={PhotonNetwork.IsMasterClient}</color>");
        
        if (PhotonNetwork.IsMasterClient)
        {
            Debug.Log("<color=lime>✓ Master setting state to Finished...</color>");
            SetMatchState(MatchState.Finished);
        }
        else
        {
            Debug.Log("<color=yellow>⚠ Non-master client, leaving directly...</color>");
            StartCoroutine(LeaveRoomAndReturnToMenu());
        }
    }
    
    public bool TryGetSyncedGameData(out char letter, out List<Category> categories)
    {
        letter = '\0';
        categories = new List<Category>();
        
        if (!PhotonNetwork.InRoom || PhotonNetwork.CurrentRoom.CustomProperties == null)
        {
            Debug.LogWarning("<color=yellow>Not in room or no custom properties</color>");
            return false;
        }
        
        var props = PhotonNetwork.CurrentRoom.CustomProperties;
        
        if (props.ContainsKey(LETTER_KEY) && props[LETTER_KEY] is string letterStr && !string.IsNullOrEmpty(letterStr))
        {
            letter = letterStr[0];
        }
        else
        {
            Debug.LogWarning("<color=yellow>Letter not found in room properties</color>");
            return false;
        }
        
        if (props.ContainsKey(CATEGORIES_KEY) && props[CATEGORIES_KEY] is string categoriesStr && !string.IsNullOrEmpty(categoriesStr))
        {
            string[] catNames = categoriesStr.Split(',');
            foreach (string catName in catNames)
            {
                if (Enum.TryParse<Category>(catName.Trim(), out Category cat))
                {
                    categories.Add(cat);
                }
            }
        }
        else
        {
            Debug.LogWarning("<color=yellow>Categories not found in room properties</color>");
            return false;
        }
        
        Debug.Log($"<color=lime>✓ Read game data: Letter={letter}, Categories={categories.Count}</color>");
        return true;
    }
    
    private List<Category> GenerateCategories(string difficulty)
    {
        System.Enum.TryParse(difficulty, true, out Difficulty selected);
        return DifficultySettings.GetRoundCategories(selected);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
