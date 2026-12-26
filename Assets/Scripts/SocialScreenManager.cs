using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Threading.Tasks;

public class SocialScreenManager : MonoBehaviour
{
    public static SocialScreenManager Instance { get; private set; }
    
    [Header("Tab Buttons")]
    [SerializeField] private Button listTabButton;
    [SerializeField] private Button historyTabButton;
    
    [Header("Content")]
    [SerializeField] private GameObject listContent;
    [SerializeField] private GameObject historyContent;
    [SerializeField] private Transform friendListContainer;
    [SerializeField] private GameObject friendItemPrefab;
    
    [Header("History Tab")]
    [SerializeField] private Transform matchHistoryContainer;
    [SerializeField] private GameObject matchHistoryCardPrefab;
    [SerializeField] private GameObject matchHistoryCard4PPrefab;
    
    [Header("Add Friend")]
    [SerializeField] private Button addFriendButton;
    [SerializeField] private GameObject addFriendPopup;
    
    [Header("Bottom Navigation")]
    [SerializeField] private Button leaderboardButton;
    [SerializeField] private Button homeButton;
    [SerializeField] private Button inventoryButton;
    
    [Header("Loading")]
    [SerializeField] private GameObject loadingIndicator;
    [SerializeField] private TextMeshProUGUI statusText;
    
    private List<FriendData> friendsList = new List<FriendData>();
    private List<FriendRequest> friendRequests = new List<FriendRequest>();
    private List<GameObject> spawnedFriendItems = new List<GameObject>();
    private List<GameObject> spawnedHistoryCards = new List<GameObject>();
    
    private void Awake()
    {
        Instance = this;
    }
    
    private void Start()
{
    Debug.Log("<color=red>███ SOCIAL SCREEN MANAGER START() CALLED ███</color>");
    Debug.Log($"Instance set: {Instance != null}");
    Debug.Log($"PlayFabFriendsManager exists: {PlayFabFriendsManager.Instance != null}");
    
    SetupButtons();
    ShowListTab();
    LoadFriendsData();
}

    private void OnEnable()
{
    if (PlayFabAuthManager.Instance != null && PlayFabAuthManager.Instance.IsAuthenticated)
    {
        RefreshFriendsOnlineStatus();
    }
}

private async void RefreshFriendsOnlineStatus()
{
    if (PlayFabFriendsManager.Instance == null) return;
    
    friendsList = PlayFabFriendsManager.Instance.GetFriendsList();
    
    if (friendsList.Count > 0)
    {
        await PlayFabFriendsManager.Instance.FetchFriendsOnlineStatus();
        RefreshFriendListUI();
    }
}

    private void SetupButtons()
    {
        listTabButton?.onClick.AddListener(ShowListTab);
        historyTabButton?.onClick.AddListener(ShowHistoryTab);
        addFriendButton?.onClick.AddListener(OpenAddFriendPopup);
        
        homeButton?.onClick.AddListener(() => LoadScene("Main Menu"));
        leaderboardButton?.onClick.AddListener(() => Debug.Log("Leaderboard - Not implemented"));
        inventoryButton?.onClick.AddListener(() => Debug.Log("Inventory - Not implemented"));
    }
    
    private void ShowListTab()
    {
        if (listContent != null) listContent.SetActive(true);
        if (historyContent != null) historyContent.SetActive(false);
        
        if (addFriendButton != null) addFriendButton.gameObject.SetActive(true);
        
        SetTabButtonState(listTabButton, true);
        SetTabButtonState(historyTabButton, false);
    }
    
    private void ShowHistoryTab()
    {
        if (listContent != null) listContent.SetActive(false);
        if (historyContent != null) historyContent.SetActive(true);
        
        if (addFriendButton != null) addFriendButton.gameObject.SetActive(false);
        
        SetTabButtonState(listTabButton, false);
        SetTabButtonState(historyTabButton, true);
        
        LoadMatchHistory();
    }
    
    private void SetTabButtonState(Button button, bool isActive)
    {
        if (button == null) return;
        
        ColorBlock colors = button.colors;
        colors.normalColor = isActive ? new Color(0.3f, 0.6f, 1f) : new Color(0.5f, 0.5f, 0.5f);
        button.colors = colors;
    }
    
    private async void LoadFriendsData()
{
    Debug.Log($"<color=cyan>████████████ LOAD FRIENDS DATA STARTED ████████████</color>");
    
    if (PlayFabAuthManager.Instance == null || !PlayFabAuthManager.Instance.IsAuthenticated)
    {
        Debug.LogWarning("Not authenticated!");
        ShowStatus("Please sign in to view friends");
        return;
    }
    
    Debug.Log($"Authenticated as: {PlayFabAuthManager.Instance.Username}");
    
    ShowLoading(true, "Loading friends...");
    
    try
    {
        Debug.Log("Step 1: Loading friends list...");
        await LoadFriendsList();
        
        Debug.Log("Step 2: Loading friend requests...");
        await LoadFriendRequests();
        
        Debug.Log("Step 3: Refreshing UI...");
        RefreshFriendListUI();
        
        ShowLoading(false);
        Debug.Log($"<color=lime>✓ All data loaded successfully</color>");
    }
    catch (Exception e)
    {
        Debug.LogError($"Error loading friends data: {e.Message}");
        Debug.LogError($"Stack trace: {e.StackTrace}");
        ShowLoading(false, "Failed to load friends");
    }
    
    Debug.Log($"<color=cyan>████████████ LOAD FRIENDS DATA ENDED ████████████</color>");
}

    
    private async Task LoadFriendsList()
    {
        if (PlayFabFriendsManager.Instance == null)
        {
            Debug.LogWarning("PlayFabFriendsManager not initialized");
            return;
        }
        
        var tcs = new TaskCompletionSource<bool>();
        
        void OnFriendsUpdated(List<FriendData> friends)
        {
            friendsList = friends;
            PlayFabFriendsManager.Instance.OnFriendsListUpdated -= OnFriendsUpdated;
            tcs.SetResult(true);
        }
        
        PlayFabFriendsManager.Instance.OnFriendsListUpdated += OnFriendsUpdated;
        PlayFabFriendsManager.Instance.LoadFriendsList();
        
        await tcs.Task;
        
        Debug.Log($"<color=cyan>Loaded {friendsList.Count} friends</color>");
    }
    
    private async Task LoadFriendRequests()
{
    Debug.Log($"<color=magenta>██████ SocialScreenManager.LoadFriendRequests() CALLED ██████</color>");
    
    if (PlayFabFriendsManager.Instance == null)
    {
        Debug.LogError("PlayFabFriendsManager.Instance is NULL!");
        return;
    }
    
    Debug.Log($"PlayFabFriendsManager.Instance found: {PlayFabFriendsManager.Instance != null}");
    
    var tcs = new TaskCompletionSource<bool>();
    
    void OnRequestsUpdated(List<FriendRequest> requests)
    {
        Debug.Log($"<color=magenta>████ OnRequestsUpdated CALLBACK FIRED with {requests.Count} requests ████</color>");
        friendRequests = requests;
        
        foreach (var req in requests)
        {
            Debug.Log($"  Request from: {req.senderUsername}");
        }
        
        PlayFabFriendsManager.Instance.OnFriendRequestsUpdated -= OnRequestsUpdated;
        tcs.SetResult(true);
        Debug.Log($"<color=magenta>████ Task completion set ████</color>");
    }
    
    Debug.Log($"<color=magenta>Subscribing to OnFriendRequestsUpdated event...</color>");
    PlayFabFriendsManager.Instance.OnFriendRequestsUpdated += OnRequestsUpdated;
    
    Debug.Log($"<color=magenta>Calling PlayFabFriendsManager.Instance.LoadFriendRequests()...</color>");
    PlayFabFriendsManager.Instance.LoadFriendRequests();
    
    Debug.Log($"<color=magenta>Awaiting task completion...</color>");
    await tcs.Task;
    
    Debug.Log($"<color=magenta>✓ LoadFriendRequests completed. friendRequests.Count = {friendRequests.Count}</color>");
    Debug.Log($"<color=magenta>██████ END SocialScreenManager.LoadFriendRequests() ██████</color>");
}

    
    private void RefreshFriendListUI()
{
    Debug.Log($"<color=cyan>═══ REFRESHING FRIEND LIST UI ═══</color>");
    Debug.Log($"Friend Requests: {friendRequests.Count}");
    Debug.Log($"Friends: {friendsList.Count}");
    
    ClearFriendList();
    
    // Show friend requests first
    foreach (var request in friendRequests)
    {
        Debug.Log($"<color=yellow>Creating UI for request from: {request.senderUsername}</color>");
        SpawnFriendRequestItem(request);
    }
    
    // Then show friends
    foreach (var friend in friendsList)
    {
        Debug.Log($"<color=yellow>Creating UI for friend: {friend.username}</color>");
        SpawnFriendItem(friend);
    }
    
    Debug.Log($"<color=lime>✓ Total UI items spawned: {spawnedFriendItems.Count}</color>");
    
    if (friendsList.Count == 0 && friendRequests.Count == 0)
    {
        ShowStatus("No friends yet. Add some friends!");
    }
    else
    {
        ShowStatus("");
    }
    
    Debug.Log($"<color=cyan>═══ END REFRESH ═══</color>");
}

    
    private void ClearFriendList()
    {
        foreach (var item in spawnedFriendItems)
        {
            Destroy(item);
        }
        spawnedFriendItems.Clear();
    }
    
    private void SpawnFriendItem(FriendData friend)
    {
        if (friendItemPrefab == null || friendListContainer == null) return;
        
        GameObject item = Instantiate(friendItemPrefab, friendListContainer);
        FriendItemUI itemUI = item.GetComponent<FriendItemUI>();
        
        if (itemUI != null)
        {
            itemUI.SetupAsFriend(friend);
        }
        
        spawnedFriendItems.Add(item);
    }
    
    private void SpawnFriendRequestItem(FriendRequest request)
{
    if (friendItemPrefab == null || friendListContainer == null)
    {
        Debug.LogError("friendItemPrefab or friendListContainer is null!");
        return;
    }
    
    Debug.Log($"<color=yellow>Spawning friend request item for {request.senderUsername}</color>");
    
    GameObject item = Instantiate(friendItemPrefab, friendListContainer);
    FriendItemUI itemUI = item.GetComponent<FriendItemUI>();
    
    if (itemUI != null)
    {
        UserPublicProfile profile = new UserPublicProfile
        {
            userId = request.senderId,
            username = request.senderUsername,
            displayId = request.senderDisplayId ?? "N/A",
            rank = request.senderRank ?? "Unranked",
            rankTier = request.senderRankTier,
            level = 0,
            isOnline = false
        };
        
        itemUI.SetupAsFriend(profile, request, null);
        Debug.Log($"<color=lime>✓ Friend request item spawned for {request.senderUsername}</color>");
    }
    else
    {
        Debug.LogError($"FriendItemUI component not found on prefab!");
    }
    
    spawnedFriendItems.Add(item);
}

    
    private void OpenAddFriendPopup()
    {
        if (addFriendPopup != null)
        {
            addFriendPopup.SetActive(true);
        }
    }
    
    private void ShowLoading(bool show, string message = "")
    {
        if (loadingIndicator != null)
            loadingIndicator.SetActive(show);
        
        if (statusText != null)
            statusText.text = message;
    }
    
    private void ShowStatus(string message)
    {
        if (statusText != null)
            statusText.text = message;
    }
    
    private void LoadScene(string sceneName)
    {
        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.LoadScene(sceneName);
        }
        else
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
        }
    }
    
    public void RefreshFriends()
    {
        LoadFriendsData();
    }
    
    private async void LoadMatchHistory()
    {
        if (MatchHistoryManager.Instance == null)
        {
            Debug.LogWarning("MatchHistoryManager not found!");
            return;
        }
        
        ShowLoading(true, "Loading match history...");
        
        await MatchHistoryManager.Instance.LoadMatchHistory();
        
        var history = MatchHistoryManager.Instance.GetMatchHistory();
        RefreshMatchHistoryUI(history);
        
        ShowLoading(false);
    }
    
    private void RefreshMatchHistoryUI(List<MatchHistoryEntry> history)
    {
        ClearMatchHistory();
        
        if (matchHistoryContainer == null || matchHistoryCardPrefab == null)
        {
            Debug.LogWarning("Match history UI components not assigned!");
            return;
        }
        
        if (history == null || history.Count == 0)
        {
            ShowStatus("No match history yet. Play some games!");
            return;
        }
        
        ShowStatus("");
        
        foreach (var entry in history)
        {
            bool is4Player = entry.playerCount >= 4;
            GameObject prefabToUse = (is4Player && matchHistoryCard4PPrefab != null) ? matchHistoryCard4PPrefab : matchHistoryCardPrefab;
            GameObject card = Instantiate(prefabToUse, matchHistoryContainer);
            MatchHistoryCardUI cardUI = card.GetComponent<MatchHistoryCardUI>();
            
            if (cardUI != null)
            {
                cardUI.Setup(entry);
            }
            
            spawnedHistoryCards.Add(card);
        }
        
        Debug.Log($"<color=lime>Displayed {history.Count} match history entries</color>");
    }
    
    private void ClearMatchHistory()
    {
        foreach (var card in spawnedHistoryCards)
        {
            if (card != null)
            {
                Destroy(card);
            }
        }
        spawnedHistoryCards.Clear();
    }
    
    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
