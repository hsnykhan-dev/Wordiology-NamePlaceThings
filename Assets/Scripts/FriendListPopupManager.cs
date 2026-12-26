using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;


public class FriendListPopupManager : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject popupPanel;
    [SerializeField] private Button closeButton;
    [SerializeField] private Transform friendListContent;
    [SerializeField] private GameObject friendInviteItemPrefab;
    [SerializeField] private TextMeshProUGUI noFriendsText;

    [Header("4-Player Support")]
    [SerializeField] private FriendInviteLobbyManager lobbyManager;

    private List<string> invitedFriendIds = new List<string>();
    private int maxInvitesAllowed = 1;


    private GameDifficulty currentDifficulty;
    private int currentPlayerCount;
    private Dictionary<string, GameObject> friendItems = new Dictionary<string, GameObject>();

    private void Awake()
    {
        closeButton?.onClick.AddListener(ClosePopup);
    }

   public void LoadFriendsList(GameDifficulty difficulty, int playerCount)
{
    currentDifficulty = difficulty;
    currentPlayerCount = playerCount;
    
    maxInvitesAllowed = playerCount - 1;
    invitedFriendIds.Clear();

    ClearFriendList();

    if (PlayFabFriendsManager.Instance == null)
    {
        ShowNoFriendsMessage("Friend system not available");
        return;
    }

    // Show cached friends immediately while fresh data loads.
    List<FriendData> cached = PlayFabFriendsManager.Instance.GetFriendsList();
    if (cached != null && cached.Count > 0)
    {
        foreach (var friend in cached)
            CreateFriendInviteItem(friend);
        
        bool anyOnline = cached.Exists(f => f.isOnline);
        if (anyOnline) HideNoFriendsMessage(); else ShowNoFriendsMessage("No online friends");
    }

    // Subscribe once for the fresh-fetch callback.
    PlayFabFriendsManager.Instance.OnFriendsListUpdated -= OnFriendsListRefreshed;
    PlayFabFriendsManager.Instance.OnFriendsListUpdated += OnFriendsListRefreshed;

    PlayFabFriendsManager.Instance.LoadFriendsList();
}

private void OnFriendsListRefreshed(List<FriendData> friends)
{
    PlayFabFriendsManager.Instance.OnFriendsListUpdated -= OnFriendsListRefreshed;

    ClearFriendList();

    if (friends == null || friends.Count == 0)
    {
        ShowNoFriendsMessage("No friends added yet");
        return;
    }

    bool anyOnline = friends.Exists(f => f.isOnline);
    if (anyOnline) HideNoFriendsMessage(); else ShowNoFriendsMessage("No online friends");

    foreach (var friend in friends)
        CreateFriendInviteItem(friend);
}




    private void CreateFriendInviteItem(FriendData friend)
    {
        if (friendInviteItemPrefab == null || friendListContent == null)
        {
            Debug.LogError("Friend invite item prefab or content container is not assigned!");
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
                rank = friend.rank,
                rankTier = friend.rankTier,
                isOnline = friend.isOnline
            };
            
            itemUI.Setup(profile, friend.isOnline, OnSendInviteClicked);
            friendItems[friend.playFabId] = itemObj;
        }
    }

  private void OnSendInviteClicked(UserPublicProfile friend)
{
    // NEW: Check if already invited
    if (invitedFriendIds.Contains(friend.userId))
    {
        Debug.LogWarning($"{friend.username} already invited!");
        return;
    }
    
    // NEW: Check if max invites reached
    if (invitedFriendIds.Count >= maxInvitesAllowed)
    {
        Debug.LogWarning($"Maximum {maxInvitesAllowed} invites reached!");
        return;
    }
    
    if (PhotonFriendInviteManager.Instance == null)
    {
        Debug.LogError("PhotonFriendInviteManager not found!");
        return;
    }
    
    if (PhotonFriendInviteManager.Instance.IsFriendOnline(friend.userId))
    {
        if (PlayFabInviteManager.Instance != null)
        {
            PlayFabInviteManager.Instance.SendGameInvite(friend, currentDifficulty, currentPlayerCount);
            
            // NEW: Track invited friend
            invitedFriendIds.Add(friend.userId);
            
            // NEW: Update lobby UI for 4-player
            if (currentPlayerCount == 4 && lobbyManager != null)
            {
                lobbyManager.OnFriendInvited(friend);
            }
            
            // NEW: Update button state in friend list
            UpdateFriendItemButtonState(friend.userId, true);
            
            Debug.Log($"<color=lime>Sent invite to {friend.username} ({invitedFriendIds.Count}/{maxInvitesAllowed})</color>");
        }
        else
        {
            Debug.LogError("PlayFabInviteManager not found!");
        }
    }
    else
    {
        Debug.LogWarning($"{friend.username} is offline! Cannot send invite.");
    }
}

private void UpdateFriendItemButtonState(string friendId, bool invited)
{
    if (friendItems.ContainsKey(friendId))
    {
        GameObject itemObj = friendItems[friendId];
        FriendInviteItemUI itemUI = itemObj.GetComponent<FriendInviteItemUI>();
        
        if (itemUI != null)
        {
            // This will be handled in FriendInviteItemUI - showing "INVITATION SENT"
            itemUI.SetInviteSent();

        }
    }
}






    private void ClearFriendList()
    {
        foreach (Transform child in friendListContent)
        {
            Destroy(child.gameObject);
        }
        friendItems.Clear();
    }

    private void ShowNoFriendsMessage(string message)
    {
        if (noFriendsText != null)
        {
            noFriendsText.text = message;
            noFriendsText.gameObject.SetActive(true);
        }
    }

    private void HideNoFriendsMessage()
    {
        if (noFriendsText != null)
        {
            noFriendsText.gameObject.SetActive(false);
        }
    }

    public void ClosePopup()
    {
        gameObject.SetActive(false);
    }
}
