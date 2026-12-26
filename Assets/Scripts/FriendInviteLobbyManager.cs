using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Linq;
using System.Collections;

public class FriendInviteLobbyManager : MonoBehaviour
{
    public static FriendInviteLobbyManager Instance { get; private set; }
    
    [Header("UI References")]
    [SerializeField] private GameObject lobbyPanel;
    [SerializeField] private TextMeshProUGUI lobbyTitleText;
    [SerializeField] private TextMeshProUGUI waitingStatusText;
    [SerializeField] private Transform playerSlotsContainer;
    [SerializeField] private GameObject playerSlotPrefab;
    [SerializeField] private Button startMatchButton;
    [SerializeField] private Button cancelButton;
    
    [Header("Friend List Section")]
    [SerializeField] private GameObject friendListSection;
    [SerializeField] private Transform friendListContent;
    [SerializeField] private GameObject friendInviteItemPrefab;
    
    private List<PlayerSlotUI> playerSlots = new List<PlayerSlotUI>();
    private MultiPlayerInvite currentInvite;
    private bool isSender = false;
    private int maxPlayers = 2;
    private List<string> invitedFriendIds = new List<string>();
    private Dictionary<string, GameObject> friendItems = new Dictionary<string, GameObject>();
    private Dictionary<string, Coroutine> inviteTimeouts = new Dictionary<string, Coroutine>();
    private Dictionary<string, string> playerIdToUsername = new Dictionary<string, string>();
    
    private void Awake()
{
    if (Instance != null && Instance != this)
    {
        Destroy(gameObject);
        return;
    }
    
    Instance = this;
    DontDestroyOnLoad(gameObject);
    
    cancelButton?.onClick.AddListener(OnCancelClicked);
    startMatchButton?.onClick.AddListener(OnStartMatchClicked);
    
    lobbyPanel?.SetActive(false);
    
    Debug.Log("<color=cyan>✓ FriendInviteLobbyManager Instance initialized</color>");
}

    
    public void ShowLobbyAsSender(GameDifficulty difficulty, int playerCount, bool bestOfThree = false)
    {
        maxPlayers = playerCount;
        isSender = true;
        invitedFriendIds.Clear();
        inviteTimeouts.Clear();
        playerIdToUsername.Clear();
        
        string avatarName = "DefaultAvatar";
        if (AvatarManager.Instance != null)
        {
            avatarName = AvatarManager.Instance.GetCurrentAvatarName();
        }
        
        currentInvite = new MultiPlayerInvite
        {
            hostId = PlayFabAuthManager.Instance.PlayFabId,
            hostUsername = PlayFabAuthManager.Instance.Username,
            hostDisplayId = PlayFabAuthManager.Instance.DisplayId,
            hostAvatarName = avatarName,
            difficulty = difficulty.ToString(),
            playerCount = playerCount
        };
        
        InitializePlayerSlots(playerCount);
        SetHostSlot();
        
        if (lobbyTitleText != null)
            lobbyTitleText.text = "INVITE FRIENDS";
        
        UpdateWaitingStatus();
        
        if (startMatchButton != null)
        {
            startMatchButton.gameObject.SetActive(true);
            startMatchButton.interactable = false;
        }
        
        if (cancelButton != null)
            cancelButton.gameObject.SetActive(true);
        
        if (friendListSection != null)
            friendListSection.SetActive(true);
        
        LoadFriendsList();
        
        lobbyPanel?.SetActive(true);
        WordiologyCanvas.Lift(lobbyPanel);
        
        Debug.Log($"<color=cyan>═══ Sender Lobby Opened ═══</color>");
        Debug.Log($"<color=yellow>• Player Count: {playerCount}</color>");
        Debug.Log($"<color=yellow>• Difficulty: {difficulty}</color>");
        
        CreatePhotonRoomForMatch(difficulty, playerCount, bestOfThree);
    }
    
    private void CreatePhotonRoomForMatch(GameDifficulty difficulty, int playerCount, bool bestOfThree)
    {
        if (currentInvite == null)
        {
            Debug.LogError("<color=red>Cannot create room: currentInvite is null!</color>");
            return;
        }
        
        if (PhotonMatchStateController.Instance == null)
        {
            Debug.LogError("<color=red>Cannot create room: PhotonMatchStateController.Instance is null!</color>");
            return;
        }
        
        string roomName = currentInvite.matchId;
        
        Debug.Log($"<color=lime>🏠 HOST: Creating Photon room '{roomName}' for {playerCount} players...</color>");
        
        PhotonMatchStateController.Instance.SenderCreateMatchRoom(
            PlayFabAuthManager.Instance.PlayFabId,
            difficulty,
            playerCount,
            roomName,
            bestOfThree
        );
        
        Debug.Log($"<color=cyan>✓ Room creation initiated. Friends can now join {roomName}</color>");
    }
    
    private void LoadFriendsList()
    {
        ClearFriendList();
        
        if (PlayFabFriendsManager.Instance == null)
        {
            Debug.LogError("PlayFabFriendsManager not available");
            return;
        }
        
        // Try to populate immediately from cached data while fresh fetch is in-flight.
        List<FriendData> cached = PlayFabFriendsManager.Instance.GetFriendsList();
        if (cached != null && cached.Count > 0)
        {
            foreach (var friend in cached)
                CreateFriendInviteItem(friend);
            
            Debug.Log($"<color=cyan>Displayed {cached.Count} friends from cache, refreshing in background...</color>");
        }
        
        // Subscribe once so the UI refreshes when fresh data arrives.
        PlayFabFriendsManager.Instance.OnFriendsListUpdated -= OnFriendsListRefreshed;
        PlayFabFriendsManager.Instance.OnFriendsListUpdated += OnFriendsListRefreshed;
        
        // Trigger a fresh fetch from PlayFab.
        PlayFabFriendsManager.Instance.LoadFriendsList();
    }
    
    private void OnFriendsListRefreshed(List<FriendData> friends)
    {
        // Unsubscribe immediately — we only want one refresh per lobby open.
        PlayFabFriendsManager.Instance.OnFriendsListUpdated -= OnFriendsListRefreshed;
        
        ClearFriendList();
        
        if (friends == null || friends.Count == 0)
        {
            Debug.Log("No friends to invite");
            return;
        }
        
        foreach (var friend in friends)
            CreateFriendInviteItem(friend);
        
        Debug.Log($"<color=cyan>Refreshed friend list: {friends.Count} friends</color>");
    }
    
    private void CreateFriendInviteItem(FriendData friend)
    {
        if (friendInviteItemPrefab == null || friendListContent == null)
        {
            Debug.LogError("Friend invite item prefab or content container not assigned!");
            return;
        }
        
        GameObject itemObj = Instantiate(friendInviteItemPrefab, friendListContent);
        FriendInviteItemUI itemUI = itemObj.GetComponent<FriendInviteItemUI>();
        
        if (itemUI != null)
        {
            UserPublicProfile profile = new UserPublicProfile
            {
                userId = friend.playFabId,
                username = friend.username,
                displayId = friend.displayId,
                avatarName = friend.avatarName,
                level = friend.level,
                isOnline = friend.isOnline
            };
            
            itemUI.Setup(profile, friend.isOnline, OnInviteFriendClicked);
            friendItems[friend.playFabId] = itemObj;
        }
    }
    
    private void OnInviteFriendClicked(UserPublicProfile friend)
    {
        if (currentInvite == null || !Photon.Pun.PhotonNetwork.InRoom ||
            Photon.Pun.PhotonNetwork.CurrentRoom.Name != currentInvite.matchId)
        {
            Debug.LogWarning("The Friend room is still opening. Try sending the invite again once it is ready.");
            return;
        }

        if (invitedFriendIds.Contains(friend.userId))
        {
            Debug.LogWarning($"{friend.username} already invited!");
            return;
        }
        
        int maxInvites = maxPlayers - 1;
        if (invitedFriendIds.Count >= maxInvites)
        {
            Debug.LogWarning($"Maximum {maxInvites} invites reached!");
            return;
        }
        
        if (PhotonFriendInviteManager.Instance == null)
        {
            Debug.LogError("PhotonFriendInviteManager not found!");
            return;
        }
        
        if (!PhotonFriendInviteManager.Instance.IsFriendOnline(friend.userId))
        {
            Debug.LogWarning($"{friend.username} is offline!");
            return;
        }
        
        if (PlayFabInviteManager.Instance != null)
        {
            GameDifficulty difficulty = System.Enum.Parse<GameDifficulty>(currentInvite.difficulty);
            string existingRoomName = currentInvite.matchId;
            PlayFabInviteManager.Instance.SendGameInvite(friend, difficulty, maxPlayers, existingRoomName);
            
            invitedFriendIds.Add(friend.userId);
            OnFriendInvited(friend);
            UpdateFriendItemButtonState(friend.userId);
            
            Debug.Log($"<color=lime>✓ Invited {friend.username} to room {existingRoomName} ({invitedFriendIds.Count}/{maxInvites})</color>");
        }
    }
    
    private void UpdateFriendItemButtonState(string friendId)
    {
        if (friendItems.ContainsKey(friendId))
        {
            GameObject itemObj = friendItems[friendId];
            FriendInviteItemUI itemUI = itemObj.GetComponent<FriendInviteItemUI>();
            
            if (itemUI != null)
            {
                itemUI.SetInviteSent();
            }
        }
    }
    
    private void ClearFriendList()
    {
        if (friendListContent == null) return;
        
        foreach (Transform child in friendListContent)
        {
            Destroy(child.gameObject);
        }
        friendItems.Clear();
    }
    
    private void InitializePlayerSlots(int count)
    {
        foreach (var slot in playerSlots)
        {
            if (slot != null)
                Destroy(slot.gameObject);
        }
        playerSlots.Clear();
        
        if (playerSlotPrefab == null || playerSlotsContainer == null)
        {
            Debug.LogError("Player slot prefab or container not assigned!");
            return;
        }
        
        for (int i = 0; i < count; i++)
        {
            GameObject slotObj = Instantiate(playerSlotPrefab, playerSlotsContainer);
            PlayerSlotUI slotUI = slotObj.GetComponent<PlayerSlotUI>();
            
            if (slotUI != null)
            {
                slotUI.Initialize(i);
                slotUI.SetRemoveButtonCallback(OnRemovePlayerClicked);
                playerSlots.Add(slotUI);
            }
        }
    }
    
    private void SetHostSlot()
    {
        if (playerSlots.Count == 0 || currentInvite == null)
            return;
        
        UserPublicProfile hostProfile = new UserPublicProfile
        {
            userId = currentInvite.hostId,
            username = currentInvite.hostUsername,
            displayId = currentInvite.hostDisplayId,
            avatarName = currentInvite.hostAvatarName
        };
        
        playerSlots[0].ShowFilledSlot(hostProfile, false);
    }
    
    public void OnFriendInvited(UserPublicProfile friend)
    {
        if (!isSender || currentInvite == null)
            return;
        
        currentInvite.invitedPlayerIds.Add(friend.userId);
        
        int nextSlotIndex = currentInvite.invitedPlayerIds.Count;
        
        if (nextSlotIndex > 0 && nextSlotIndex < playerSlots.Count)
        {
            playerSlots[nextSlotIndex].ShowWaitingState();
            Debug.Log($"<color=cyan>Slot {nextSlotIndex} now showing 'WAITING...' for {friend.username}</color>");
        }
        
        UpdateWaitingStatus();
        
        Debug.Log($"<color=yellow>Invited {friend.username}, waiting for acceptance...</color>");
        
        Coroutine timeoutCoroutine = StartCoroutine(InviteTimeoutRoutine(friend.userId));
        inviteTimeouts[friend.userId] = timeoutCoroutine;
    }
    
    private IEnumerator InviteTimeoutRoutine(string friendId)
    {
        yield return new WaitForSeconds(10f);
        
        if (currentInvite != null && 
            currentInvite.invitedPlayerIds.Contains(friendId) && 
            !currentInvite.acceptedPlayerIds.Contains(friendId))
        {
            Debug.Log($"<color=yellow>⏰ Invite to {friendId} timed out after 10 seconds</color>");
            OnInviteTimedOut(friendId);
        }
        
        if (inviteTimeouts.ContainsKey(friendId))
        {
            inviteTimeouts.Remove(friendId);
        }
    }
    
    public void OnInviteTimedOut(string friendId)
    {
        if (currentInvite == null)
            return;
        
        currentInvite.invitedPlayerIds.Remove(friendId);
        
        ResetFriendItemButton(friendId, "INVITE");
        
        UpdateWaitingStatus();
        
        Debug.Log($"<color=yellow>Invite button re-enabled for {friendId}</color>");
    }
    
    public void OnInviteRejected(string friendId, string friendUsername)
    {
        if (currentInvite == null)
            return;
        
        if (inviteTimeouts.ContainsKey(friendId))
        {
            StopCoroutine(inviteTimeouts[friendId]);
            inviteTimeouts.Remove(friendId);
        }
        
        currentInvite.invitedPlayerIds.Remove(friendId);
        
        ResetFriendItemButton(friendId, "INVITE");
        
        UpdateWaitingStatus();
        
        Debug.Log($"<color=red>✗ {friendUsername} rejected the invite</color>");
    }
    
    private void ResetFriendItemButton(string friendId, string buttonText)
    {
        if (friendItems.ContainsKey(friendId))
        {
            GameObject itemObj = friendItems[friendId];
            FriendInviteItemUI itemUI = itemObj.GetComponent<FriendInviteItemUI>();
            
            if (itemUI != null)
            {
                itemUI.ResetButton(buttonText);
            }
        }
    }
    
    public void OnPlayerJoined(string playerId, UserPublicProfile profile)
    {
        Debug.Log($"<color=magenta>═══ OnPlayerJoined Called ═══</color>");
        Debug.Log($"<color=cyan>  PlayerId: {playerId}</color>");
        Debug.Log($"<color=cyan>  Username: {profile?.username}</color>");
        Debug.Log($"<color=cyan>  currentInvite null: {currentInvite == null}</color>");
        
        if (currentInvite == null)
        {
            Debug.LogError("<color=red>❌ currentInvite is NULL! Cannot add player.</color>");
            return;
        }
        
        if (inviteTimeouts.ContainsKey(playerId))
        {
            StopCoroutine(inviteTimeouts[playerId]);
            inviteTimeouts.Remove(playerId);
        }
        
        bool wasAlreadyInList = currentInvite.acceptedPlayerIds.Contains(playerId);
        
        if (!wasAlreadyInList)
        {
            currentInvite.acceptedPlayerIds.Add(playerId);
            Debug.Log($"<color=lime>✓ Added {playerId} to acceptedPlayerIds</color>");
        }
        else
        {
            Debug.Log($"<color=yellow>⚠ Player {playerId} was already in acceptedPlayerIds</color>");
        }
        
        // Store username for display
        if (!playerIdToUsername.ContainsKey(playerId))
        {
            playerIdToUsername[playerId] = profile.username;
        }
        
        Debug.Log($"<color=cyan>  Total acceptedPlayerIds: {currentInvite.acceptedPlayerIds.Count}</color>");
        Debug.Log($"<color=cyan>  acceptedPlayerIds: {string.Join(", ", currentInvite.acceptedPlayerIds)}</color>");
        
        // Refresh all slots to show all accepted players
        Debug.Log($"<color=yellow>  Calling RefreshPlayerSlots()...</color>");
        RefreshPlayerSlots();
        
        UpdateWaitingStatus();
        UpdateStartButtonState();
        
        Debug.Log($"<color=lime>✓ {profile.username} joined! ({currentInvite.acceptedPlayerIds.Count}/{maxPlayers - 1})</color>");
    }
    
    public void OnPlayerLeft(string playerId)
    {
        if (currentInvite == null)
            return;
        
        currentInvite.acceptedPlayerIds.Remove(playerId);
        
        RefreshPlayerSlots();
        UpdateWaitingStatus();
        UpdateStartButtonState();
        
        Debug.Log($"<color=yellow>Player left. Remaining: {currentInvite.acceptedPlayerIds.Count}</color>");
    }
    
    private void OnRemovePlayerClicked(string playerId)
    {
        if (!isSender)
            return;
        
        Debug.Log($"<color=yellow>Host removing player: {playerId}</color>");
        
        if (PhotonFriendInviteManager.Instance != null)
        {
            PhotonFriendInviteManager.Instance.RemovePlayerFromLobby(playerId);
        }
        
        OnPlayerLeft(playerId);
    }
    
    private void RefreshPlayerSlots()
    {
        Debug.Log($"<color=magenta>═══ RefreshPlayerSlots Called ═══</color>");
        Debug.Log($"<color=cyan>  Total playerSlots: {playerSlots.Count}</color>");
        Debug.Log($"<color=cyan>  currentInvite null: {currentInvite == null}</color>");
        
        if (currentInvite != null)
        {
            Debug.Log($"<color=cyan>  acceptedPlayerIds count: {currentInvite.acceptedPlayerIds?.Count ?? 0}</color>");
            Debug.Log($"<color=cyan>  acceptedPlayerIds: {(currentInvite.acceptedPlayerIds != null ? string.Join(", ", currentInvite.acceptedPlayerIds) : "NULL")}</color>");
        }
        
        // Clear all slots except host (slot 0)
        Debug.Log($"<color=yellow>  Clearing slots 1-{playerSlots.Count - 1}...</color>");
        for (int i = 1; i < playerSlots.Count; i++)
        {
            playerSlots[i].ClearSlot();
        }
        
        // Refill with accepted players
        if (currentInvite != null && currentInvite.acceptedPlayerIds != null)
        {
            int slotIndex = 1;
            Debug.Log($"<color=yellow>  Filling slots with {currentInvite.acceptedPlayerIds.Count} accepted players...</color>");
            
            foreach (string playerId in currentInvite.acceptedPlayerIds)
            {
                Debug.Log($"<color=cyan>    Processing playerId: {playerId}, slotIndex: {slotIndex}</color>");
                
                if (slotIndex < playerSlots.Count)
                {
                    UserPublicProfile profile = GetPlayerProfile(playerId);
                    if (profile != null)
                    {
                        Debug.Log($"<color=lime>      Filling slot {slotIndex} with {profile.username}</color>");
                        playerSlots[slotIndex].ShowFilledSlot(profile, isSender);
                    }
                    else
                    {
                        Debug.LogWarning($"<color=yellow>      GetPlayerProfile returned NULL for {playerId}</color>");
                    }
                    slotIndex++;
                }
                else
                {
                    Debug.LogWarning($"<color=yellow>      slotIndex {slotIndex} >= playerSlots.Count {playerSlots.Count}, skipping</color>");
                }
            }
            
            Debug.Log($"<color=lime>  ✓ RefreshPlayerSlots complete. Filled {slotIndex - 1} slots.</color>");
        }
        else
        {
            Debug.LogWarning($"<color=yellow>  currentInvite or acceptedPlayerIds is null, no slots filled.</color>");
        }
    }
    
    private void UpdateStartButtonState()
    {
        if (startMatchButton == null || !isSender)
            return;
        
        bool canStart = currentInvite != null && currentInvite.acceptedPlayerIds.Count >= (maxPlayers - 1);
        
        startMatchButton.interactable = canStart;
        
        Debug.Log($"<color=cyan>START MATCH button: {(canStart ? "ENABLED" : "DISABLED")}</color>");
    }
    
    private void UpdateWaitingStatus()
    {
        if (waitingStatusText == null || currentInvite == null)
            return;
        
        int acceptedCount = currentInvite.acceptedPlayerIds.Count;
        int totalNeeded = maxPlayers - 1;
        
        if (acceptedCount >= totalNeeded)
        {
            // Get username instead of playerId
            string playerId = currentInvite.acceptedPlayerIds[0];
            string username = playerIdToUsername.ContainsKey(playerId) ? playerIdToUsername[playerId] : "Player";
            waitingStatusText.text = $"{username.ToUpper()} JOINED THE MATCH";
        }
        else if (acceptedCount > 0)
        {
            waitingStatusText.text = "WAITING FOR PLAYERS TO JOIN";
        }
        else
        {
            waitingStatusText.text = "SEND INVITE TO FRIEND";
        }
    }
    
    private async void OnStartMatchClicked()
    {
        if (!isSender || currentInvite == null)
            return;
        
        Debug.Log("<color=lime>✓ HOST: START MATCH pressed!</color>");
        
        if (startMatchButton != null)
            startMatchButton.interactable = false;
        
        // Deduct energy from the host NOW (when match actually starts)
        if (PlayFabAuthManager.Instance != null && PlayFabAuthManager.Instance.IsAuthenticated)
        {
            int energyCost = 1; // Standard energy cost per game
            bool success = await PlayFabDataManager.Instance.DeductEnergy(energyCost);
            
            if (success)
            {
                Debug.Log($"<color=yellow>⚡ HOST: {energyCost} energy deducted for starting match</color>");
            }
            else
            {
                Debug.LogError("<color=red>Failed to deduct energy! Cannot start match.</color>");
                if (startMatchButton != null)
                    startMatchButton.interactable = true;
                return;
            }
        }
        
        if (PhotonFriendInviteManager.Instance != null)
        {
            PhotonFriendInviteManager.Instance.HostStartMatch(currentInvite);
        }
    }
    
    private void OnCancelClicked()
    {
        Debug.Log("<color=yellow>Sender cancelled the match</color>");
        
        // Notify all receivers that host cancelled
        if (PhotonFriendInviteManager.Instance != null && Photon.Pun.PhotonNetwork.InRoom)
        {
            PhotonFriendInviteManager.Instance.HostCancelledMatch();
        }
        
        foreach (var timeout in inviteTimeouts.Values)
        {
            if (timeout != null)
                StopCoroutine(timeout);
        }
        inviteTimeouts.Clear();
        
        if (Photon.Pun.PhotonNetwork.InRoom)
        {
            Photon.Pun.PhotonNetwork.LeaveRoom();
            Debug.Log("<color=cyan>Left Photon room</color>");
        }
        
        CloseLobby();
    }
    
    public void CloseLobby()
    {
        foreach (var timeout in inviteTimeouts.Values)
        {
            if (timeout != null)
                StopCoroutine(timeout);
        }
        inviteTimeouts.Clear();
        
        lobbyPanel?.SetActive(false);
        
        currentInvite = null;
        invitedFriendIds.Clear();
        
        foreach (var slot in playerSlots)
        {
            if (slot != null)
                Destroy(slot.gameObject);
        }
        playerSlots.Clear();
        
        ClearFriendList();
        
        Debug.Log("<color=cyan>✓ Lobby closed completely</color>");
    }
    
    private UserPublicProfile GetPlayerProfile(string playerId)
    {
        if (PlayFabFriendsManager.Instance != null)
        {
            List<FriendData> friends = PlayFabFriendsManager.Instance.GetFriendsList();
            FriendData friend = friends?.Find(f => f.playFabId == playerId);
            
            if (friend != null)
            {
                return new UserPublicProfile
                {
                    userId = friend.playFabId,
                    username = friend.username,
                    displayId = friend.displayId,
                    avatarName = friend.avatarName,
                    rank = friend.rank,
                    rankTier = friend.rankTier,
                    level = friend.level,
                    isOnline = friend.isOnline
                };
            }
        }
        
        if (playerId == PlayFabAuthManager.Instance.PlayFabId)
        {
            return new UserPublicProfile
            {
                userId = PlayFabAuthManager.Instance.PlayFabId,
                username = PlayFabAuthManager.Instance.Username,
                displayId = PlayFabAuthManager.Instance.DisplayId,
                avatarName = AvatarManager.Instance != null
                    ? AvatarManager.Instance.GetCurrentAvatarName()
                    : PlayerPrefs.GetString("SelectedAvatar", string.Empty)
            };
        }
        
        // Last resort — build from the AvatarManager cache if the player isn't in the friends list
        string cachedAvatar = AvatarManager.Instance != null
            ? AvatarManager.Instance.GetCachedPlayerAvatar(playerId) ?? string.Empty
            : string.Empty;
        
        return new UserPublicProfile
        {
            userId = playerId,
            username = "Player",
            displayId = playerId.Length > 8 ? playerId.Substring(0, 8) : playerId,
            avatarName = cachedAvatar
        };
    }
    
    public MultiPlayerInvite GetCurrentInvite()
    {
        return currentInvite;
    }
}
