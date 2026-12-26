using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using Hashtable = ExitGames.Client.Photon.Hashtable;

public class PhotonMatchManager : MonoBehaviourPunCallbacks
{
    public const string StopCallerKey = "StopCaller";
    private const string StopDeadlineKey = "StopDeadline";
    private const string FinishedMatchKey = "FinishedMatch";
    public const float StopGraceSeconds = 5f;

    public static PhotonMatchManager Instance { get; private set; }
    
    public event Action<PhotonMatchData> OnMatchStarted;
    public event Action OnMatchEnded;
    public event Action OnGameDataReady;
    public event Action<string, string> OnOpponentAnswerUpdated;
    public event Action OnOpponentFinished;
    
    private PhotonMatchData currentMatch;
    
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
        if (PhotonNetworkManager.Instance != null)
        {
            PhotonNetworkManager.Instance.OnRoomJoined += HandleRoomJoined;
            PhotonNetworkManager.Instance.OnPlayerJoinedRoom += HandlePlayerJoined;
            PhotonNetworkManager.Instance.OnPlayerLeft += HandlePlayerLeft;
        }
    }
    
    public PhotonMatchData GetCurrentMatch() => currentMatch;
    
    public void CreateAIMatch(GameDifficulty difficulty, int playerCount)
    {
        Debug.Log($"<color=cyan>Creating AI match: {difficulty}, {playerCount} players</color>");
        
        currentMatch = new PhotonMatchData
        {
            matchId = Guid.NewGuid().ToString(),
            mode = "AI",
            difficulty = difficulty.ToString(),
            status = MatchStatus.InProgress
        };
        
        OnMatchStarted?.Invoke(currentMatch);
        Debug.Log($"<color=lime>✓ AI Match created</color>");
    }
    
    public void CreateWorldMatch(GameDifficulty difficulty, int playerCount, string matchId)
{
    Debug.Log($"<color=cyan>Creating private world match room: {matchId}</color>");
    
    currentMatch = new PhotonMatchData
    {
        matchId = matchId,
        mode = "World",
        difficulty = difficulty.ToString(),
        status = MatchStatus.Waiting
    };
    
    RoomOptions roomOptions = new RoomOptions
    {
        MaxPlayers = (byte)playerCount,
        IsVisible = false,
        IsOpen = false,
        PlayerTtl = 30000,
        EmptyRoomTtl = 30000,
        CustomRoomProperties = new ExitGames.Client.Photon.Hashtable
        {
            { "Difficulty", difficulty.ToString() },
            { "Mode", "World" },
            { "MatchId", matchId }
        }
    };
    
    PhotonNetworkManager.Instance.CreateRoom(matchId, roomOptions);
    Debug.Log($"<color=lime>✓ Private world match room created</color>");
}

    
    public void CreateFriendMatch(string friendPlayFabId, GameDifficulty difficulty, int playerCount)
{
    Debug.Log($"<color=cyan>Creating friend match room for opponent: {friendPlayFabId}</color>");
    
    string roomName = "Match_" + Guid.NewGuid().ToString();
    
    currentMatch = new PhotonMatchData
    {
        matchId = roomName,
        mode = "Friend",
        difficulty = difficulty.ToString(),
        status = MatchStatus.Waiting
    };
    
    PlayerPrefs.SetString("OpponentId", friendPlayFabId);
    PlayerPrefs.SetString("MatchId", roomName);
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
            { "Difficulty", difficulty.ToString() },
            { "Mode", "Friend" },
            { "MatchId", roomName }
        }
    };
    
    PhotonNetworkManager.Instance.CreateRoom(roomName, roomOptions);
    Debug.Log($"<color=lime>✓ Friend match room created: {roomName}</color>");
}

public void JoinFriendMatch(string matchId, string opponentId, GameDifficulty difficulty, int playerCount)
{
    Debug.Log($"<color=cyan>Joining friend match room: {matchId}</color>");
    
    currentMatch = new PhotonMatchData
    {
        matchId = matchId,
        mode = "Friend",
        difficulty = difficulty.ToString(),
        status = MatchStatus.Waiting
    };
    
    PlayerPrefs.SetString("OpponentId", opponentId);
    PlayerPrefs.SetString("MatchId", matchId);
    PlayerPrefs.Save();
    
    PhotonNetworkManager.Instance.JoinRoom(matchId);
    Debug.Log($"<color=lime>✓ Attempting to join match: {matchId}</color>");
}

public void JoinMatchByRoomName(string roomName)
{
    Debug.Log($"<color=cyan>Joining match by room name: {roomName}</color>");
    
    if (currentMatch == null)
    {
        currentMatch = new PhotonMatchData
        {
            matchId = roomName,
            mode = "Friend",
            status = MatchStatus.Waiting
        };
    }
    
    PlayerPrefs.SetString("MatchId", roomName);
    PlayerPrefs.Save();
    
    PhotonNetworkManager.Instance.JoinRoom(roomName);
}

    private void HandleRoomJoined()
    {
        string roomName = PhotonNetwork.CurrentRoom.Name;
    
        if (roomName == "GLOBAL_LOBBY" || roomName == "GlobalLobby")
        {
            Debug.Log("<color=cyan>In lobby - waiting for match...</color>");
            currentMatch = null;
            return;
        }
    
        Debug.Log($"<color=lime>Joined match room: {roomName}</color>");
    
        // Clear any old answer properties from previous matches
        ClearPlayerAnswers();
    
        if (currentMatch == null)
        {
            currentMatch = new PhotonMatchData
            {
                matchId = roomName,
                mode = "Friend",
                status = MatchStatus.Waiting
            };
        }
    
        currentMatch.status = MatchStatus.Waiting;
    
        PlayerPrefs.SetString("MatchId", roomName);
        PlayerPrefs.Save();
        Debug.Log($"<color=lime>✓ MatchId saved: {roomName}</color>");
    }

    
    private void HandlePlayerJoined(Player newPlayer)
    {
        if (currentMatch == null) return;
        
        int playerCount = PhotonNetwork.CurrentRoom.PlayerCount;
        int maxPlayers = PhotonNetwork.CurrentRoom.MaxPlayers;
        
        Debug.Log($"<color=cyan>Players in room: {playerCount}/{maxPlayers}</color>");
        
        // Game data generation moved to Match Preparing scene
    }
    
    public override void OnPlayerPropertiesUpdate(Player targetPlayer, Hashtable changedProps)
    {
        if (targetPlayer.IsLocal)
        {
            return;
        }
        
        foreach (var key in changedProps.Keys)
        {
            string keyStr = key.ToString();
            
            if (keyStr.StartsWith("answer_") && changedProps[key] is string answer)
            {
                string category = keyStr.Replace("answer_", "");
                
                Debug.Log($"<color=cyan>🔄 Opponent updated {category}: '{answer}'</color>");
                OnOpponentAnswerUpdated?.Invoke(category, answer);
            }
        }
        
        if (changedProps.ContainsKey(FinishedMatchKey) && HaveOpponentsFinished())
        {
            Debug.Log("<color=yellow>⚡ Opponent finished the round!</color>");
            OnOpponentFinished?.Invoke();
        }
    }
    
    public bool TryGetSyncedGameData(out char letter, out List<Category> categories)
    {
        letter = '\0';
        categories = new List<Category>();
        
        if (!PhotonNetwork.InRoom || PhotonNetwork.CurrentRoom.CustomProperties == null)
        {
            Debug.LogWarning("<color=yellow>Not in Photon room or no custom properties</color>");
            return false;
        }
        
        var props = PhotonNetwork.CurrentRoom.CustomProperties;
        
        if (props.ContainsKey("Letter") && props["Letter"] is string letterStr && !string.IsNullOrEmpty(letterStr))
        {
            letter = letterStr[0];
        }
        else
        {
            Debug.LogWarning("<color=yellow>Letter not found in room properties</color>");
            return false;
        }
        
        if (props.ContainsKey("Categories") && props["Categories"] is string categoriesStr && !string.IsNullOrEmpty(categoriesStr))
        {
            string[] catNames = categoriesStr.Split(',');
            foreach (string catName in catNames)
            {
                if (System.Enum.TryParse<Category>(catName.Trim(), out Category cat))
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
        
        Debug.Log($"<color=lime>✓ Successfully read synced data: Letter={letter}, Categories={categories.Count}</color>");
        return true;
    }
    
    public void SyncPlayerAnswer(string category, string answer)
    {
        if (!PhotonNetwork.InRoom) return;
        
        Hashtable props = new Hashtable();
        props[$"answer_{category}"] = answer;
        PhotonNetwork.LocalPlayer.SetCustomProperties(props);
        
        Debug.Log($"<color=lime>✓ Synced answer: {category} = '{answer}'</color>");
    }
    
    public void SyncDoubleScoreActivation(bool isActive)
    {
        if (!PhotonNetwork.InRoom) return;
        
        Hashtable props = new Hashtable();
        props["doubleScore"] = isActive;
        PhotonNetwork.LocalPlayer.SetCustomProperties(props);
        
        Debug.Log($"<color=lime>✓ Synced Double Score status: {isActive}</color>");
    }
    
    public static bool HaveOpponentsFinished()
    {
        if (!PhotonNetwork.InRoom || PhotonNetwork.CurrentRoom.PlayerCount < 2) return false;

        string round = GetFinishToken();
        foreach (Player player in PhotonNetwork.PlayerListOthers)
        {
            if (!player.CustomProperties.TryGetValue(FinishedMatchKey, out object value) ||
                !(value is string finishedRound) || finishedRound != round) return false;
        }
        return true;
    }

    public static bool RequestStop(float secondsLeft)
    {
        if (!PhotonNetwork.InRoom || secondsLeft <= 0f) return false;

        int milliseconds = Mathf.CeilToInt(Mathf.Min(secondsLeft, StopGraceSeconds) * 1000f);
        var expected = new Hashtable { { StopCallerKey, 0 } };
        if (OnlineMatchSeries.IsActive) expected[OnlineMatchSeries.RoundKey] = OnlineMatchSeries.RoundNumber;
        return PhotonNetwork.CurrentRoom.SetCustomProperties(new Hashtable
        {
            { StopCallerKey, PhotonNetwork.LocalPlayer.ActorNumber },
            { StopDeadlineKey, unchecked(PhotonNetwork.ServerTimestamp + milliseconds) }
        }, expected);
    }

    public static bool TryGetStopTime(out float seconds)
    {
        seconds = 0f;
        if (!PhotonNetwork.InRoom ||
            !PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(StopCallerKey, out object caller) ||
            !(caller is int actorNumber) || actorNumber == 0 ||
            !PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(StopDeadlineKey, out object value) ||
            !(value is int deadline)) return false;

        seconds = Mathf.Max(0f, unchecked(deadline - PhotonNetwork.ServerTimestamp) / 1000f);
        return true;
    }

    public void PlayerFinishedRound(IReadOnlyDictionary<Category, string> answers)
    {
        if (!PhotonNetwork.InRoom) return;
        
        Hashtable props = new Hashtable();
        props["finished"] = true;
        props[FinishedMatchKey] = GetFinishToken();
        props["doubleScore"] = PowerUpManager.Instance != null && PowerUpManager.Instance.isDoubleScoreActive;
        foreach (Category category in DifficultySettings.GetCurrentCategories())
        {
            props[$"answer_{category}"] = answers.TryGetValue(category, out string answer) ? answer : string.Empty;
        }
        PhotonNetwork.LocalPlayer.SetCustomProperties(props);
        
        Debug.Log("<color=lime>✓ Marked as finished in Photon</color>");
    }

    private static string GetFinishToken()
    {
        string room = PhotonNetwork.CurrentRoom.Name;
        return OnlineMatchSeries.IsActive ? room + ":" + OnlineMatchSeries.RoundNumber : room;
    }
    
    public Dictionary<string, string> GetOpponentAnswers()
    {
        var answers = new Dictionary<string, string>();
        
        if (!PhotonNetwork.InRoom || PhotonNetwork.PlayerList.Length < 2)
        {
            Debug.LogWarning("<color=yellow>Not enough players in room</color>");
            return answers;
        }
        
        Player opponent = null;
        
        foreach (var player in PhotonNetwork.PlayerList)
        {
            if (!player.IsLocal)
            {
                opponent = player;
                break;
            }
        }
        
        if (opponent == null)
        {
            Debug.LogWarning("<color=yellow>Opponent not found</color>");
            return answers;
        }
        
        foreach (var kvp in opponent.CustomProperties)
        {
            string key = kvp.Key.ToString();
            if (key.StartsWith("answer_") && kvp.Value is string answer)
            {
                string category = key.Replace("answer_", "");
                answers[category] = answer;
            }
        }
        
        Debug.Log($"<color=lime>✓ Retrieved {answers.Count} opponent answers from Photon</color>");
        return answers;
    }
    
    public Player GetOpponentPlayer()
    {
        if (!PhotonNetwork.InRoom || PhotonNetwork.PlayerList.Length < 2)
        {
            return null;
        }
        
        string myId = PhotonNetwork.LocalPlayer.UserId;
        
        foreach (var player in PhotonNetwork.PlayerList)
        {
            if (player.UserId != myId)
            {
                return player;
            }
        }
        
        return null;
    }
    
    private void HandlePlayerLeft(Player player)
    {
        // Don't trigger if we already ended the match (intentional leave)
        if (currentMatch == null || currentMatch.status != MatchStatus.InProgress)
        {
            Debug.Log("<color=cyan>Player left after match ended - ignoring</color>");
            return;
        }
    
        Debug.LogWarning("<color=red>Opponent left during match!</color>");
    
        OnMatchEnded?.Invoke();
    
        StartCoroutine(ReturnToLobbyAfterDelay());
    }

    
    private IEnumerator ReturnToLobbyAfterDelay()
    {
        yield return new WaitForSeconds(2f);
        
        if (PhotonNetwork.InRoom)
        {
            PhotonNetwork.LeaveRoom();
        }
        
        CleanupMatch();
        
        UnityEngine.SceneManagement.SceneManager.LoadScene("Main Menu");
    }
    
    public void EndMatch()
    {
        if (currentMatch == null) return;
        
        currentMatch.status = MatchStatus.Completed;
        OnMatchEnded?.Invoke();
        
        Debug.Log("<color=yellow>Match ended - returning to lobby</color>");
        
        StartCoroutine(LeaveRoomAndReturnToLobby());
    }
    
    public void CloseMatch()
    {
        Debug.Log("<color=cyan>Closing match and leaving room...</color>");
    
        // Mark that we're intentionally leaving (not a rage-quit)
        currentMatch = null;
    
        // Clear player properties before leaving
        ClearPlayerAnswers();
    
        if (PhotonNetwork.InRoom)
        {
            PhotonNetwork.LeaveRoom();
        }
    }

    
    private IEnumerator LeaveRoomAndReturnToLobby()
    {
        yield return new WaitForSeconds(2f);
        
        if (PhotonNetwork.InRoom)
        {
            PhotonNetwork.LeaveRoom();
        }
        
        CleanupMatch();
    }
    
    private void CleanupMatch()
    {
        currentMatch = null;
        
        Debug.Log("<color=lime>✓ Match data cleaned up</color>");
    }
    
    private Difficulty ParseDifficulty(string difficultyStr)
    {
        switch (difficultyStr.ToLower())
        {
            case "easy": return Difficulty.Easy;
            case "medium": return Difficulty.Medium;
            case "hard": return Difficulty.Hard;
            default: return Difficulty.Easy;
        }
    }
    
    public List<Player> GetAllOpponentPlayers()
{
    List<Player> opponents = new List<Player>();
    
    if (!PhotonNetwork.InRoom || PhotonNetwork.PlayerList.Length < 2)
    {
        return opponents;
    }
    
    string myId = PhotonNetwork.LocalPlayer.UserId;
    
    foreach (var player in PhotonNetwork.PlayerList)
    {
        if (player.UserId != myId)
        {
            opponents.Add(player);
        }
    }
    
    Debug.Log($"<color=cyan>Found {opponents.Count} opponent players</color>");
    return opponents;
}

public Dictionary<string, Dictionary<string, string>> GetAllPlayersAnswers(IReadOnlyDictionary<Category, string> localAnswers)
{
    var allAnswers = new Dictionary<string, Dictionary<string, string>>();
    
    if (!PhotonNetwork.InRoom)
    {
        Debug.LogWarning("<color=yellow>Not in room - cannot get player answers</color>");
        return allAnswers;
    }
    
    foreach (var player in PhotonNetwork.PlayerList)
    {
        string playerId = player.CustomProperties.ContainsKey("PlayFabId") 
            ? player.CustomProperties["PlayFabId"].ToString() 
            : player.UserId;
        
        if (string.IsNullOrEmpty(playerId))
        {
            Debug.LogWarning($"<color=yellow>Player {player.NickName} has no PlayFabId or UserId, skipping...</color>");
            continue;
        }
        
        var playerAnswers = new Dictionary<string, string>();

        if (player.IsLocal)
        {
            foreach (var answer in localAnswers) playerAnswers[answer.Key.ToString()] = answer.Value;
            allAnswers[playerId] = playerAnswers;
            continue;
        }
        
        foreach (var kvp in player.CustomProperties)
        {
            string key = kvp.Key.ToString();
            if (key.StartsWith("answer_") && kvp.Value is string answer)
            {
                string category = key.Replace("answer_", "");
                playerAnswers[category] = answer;
            }
        }
        
        allAnswers[playerId] = playerAnswers;
    }
    
    Debug.Log($"<color=lime>✓ Retrieved answers from {allAnswers.Count} players</color>");
    return allAnswers;
}

public void AssignPlayerSlots()
{
    if (!PhotonNetwork.InRoom || FourPlayerStatusUI.Instance == null)
        return;
    
    int playerCount = PhotonNetwork.CurrentRoom.PlayerCount;
    FourPlayerStatusUI.Instance.SetupForPlayerCount(playerCount);
    
    // Get sorted player list (host first, then by join order)
    var sortedPlayers = PhotonNetwork.PlayerList.OrderBy(p => p.ActorNumber).ToList();
    
    string localPlayerId = PlayFabAuthManager.Instance.PlayFabId;
    
    for (int i = 0; i < sortedPlayers.Count && i < 4; i++)
    {
        Player player = sortedPlayers[i];
        
        // Get PlayFabId from custom properties
        string playerId = player.CustomProperties.ContainsKey("PlayFabId") 
            ? player.CustomProperties["PlayFabId"].ToString() 
            : player.UserId;
        
        string username = player.NickName;
        bool isLocal = playerId == localPlayerId;
        
        FourPlayerStatusUI.Instance.AssignPlayer(playerId, username, i, isLocal);
        
        Debug.Log($"<color=lime>Assigned player slot {i}: {username} (PlayFabId: {playerId}, Local: {isLocal})</color>");
    }
}


    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
        
        if (PhotonNetworkManager.Instance != null)
        {
            PhotonNetworkManager.Instance.OnRoomJoined -= HandleRoomJoined;
            PhotonNetworkManager.Instance.OnPlayerJoinedRoom -= HandlePlayerJoined;
            PhotonNetworkManager.Instance.OnPlayerLeft -= HandlePlayerLeft;
        }
    }

    public void ClearPlayerAnswers()
    {
        if (!PhotonNetwork.InRoom) return;
    
        Hashtable props = new Hashtable();
    
        // Clear all answer properties
        if (PhotonNetwork.LocalPlayer.CustomProperties != null)
        {
            foreach (var kvp in PhotonNetwork.LocalPlayer.CustomProperties)
            {
                string key = kvp.Key.ToString();
                if (key.StartsWith("answer_") || key == "finished" || key == FinishedMatchKey || key == "doubleScore")
                {
                    props[key] = null;
                }
            }
        }
    
        if (props.Count > 0)
        {
            PhotonNetwork.LocalPlayer.SetCustomProperties(props);
            Debug.Log($"<color=lime>✓ Cleared {props.Count} player answer properties</color>");
        }
    }

}

[Serializable]
public class PhotonMatchData
{
    public string matchId;
    public string mode;
    public string difficulty;
    public MatchStatus status;
    
    public PhotonMatchData()
    {
        status = MatchStatus.Waiting;
    }
}
