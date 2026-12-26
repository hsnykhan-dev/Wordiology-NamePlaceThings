using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class FriendReceiverWaitingUI : MonoBehaviour
{
    public static FriendReceiverWaitingUI Instance { get; private set; }
    
    [Header("UI References")]
    [SerializeField] private GameObject waitingPanel;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private Button leaveButton;
    
    [Header("Dynamic Player Slots (for 2-4 players)")]
    [SerializeField] private Transform playerSlotsContainer;
    [SerializeField] private GameObject playerSlotPrefab;
    
    [Header("Legacy 2-Player UI (Optional - kept for backward compatibility)")]
    [SerializeField] private Image player1ProfilePicture;
    [SerializeField] private TextMeshProUGUI player1NameText;
    [SerializeField] private TextMeshProUGUI player1RankText;
    [SerializeField] private Image player2ProfilePicture;
    [SerializeField] private TextMeshProUGUI player2NameText;
    [SerializeField] private TextMeshProUGUI player2RankText;
    
    private GameInvite currentInvite;
    private List<PlayerSlotUI> dynamicPlayerSlots = new List<PlayerSlotUI>();
    private bool useDynamicSlots = false;
    
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
    
        Instance = this;
        DontDestroyOnLoad(gameObject);
    
        if (waitingPanel != null)
        {
            waitingPanel.SetActive(false);
        }
        
        if (leaveButton != null)
        {
            leaveButton.onClick.AddListener(OnLeaveButtonClicked);
        }
    
        Debug.Log("<color=cyan>✓ FriendReceiverWaitingUI Instance initialized (FRIEND SYSTEM ONLY)</color>");
    }
    
    public void ShowWaitingScreen(GameInvite invite)
    {
        currentInvite = invite;
        
        if (titleText != null)
            titleText.text = "MATCH ACCEPTED";
        
        if (statusText != null)
            statusText.text = "Waiting for host to start...";
        
        // Determine if we should use dynamic slots (4 players) or legacy slots (2 players)
        useDynamicSlots = (invite.playerCount > 2 && playerSlotsContainer != null && playerSlotPrefab != null);
        
        if (useDynamicSlots)
        {
            ShowDynamicPlayerSlots(invite);
        }
        else
        {
            ShowLegacyTwoPlayerSlots(invite);
        }
        
        if (leaveButton != null)
            leaveButton.gameObject.SetActive(true);
        
        waitingPanel?.SetActive(true);
        
        Debug.Log($"<color=lime>✓ FRIEND RECEIVER: Waiting screen shown ({invite.playerCount} players, Dynamic={useDynamicSlots})</color>");
    }
    
    private void ShowLegacyTwoPlayerSlots(GameInvite invite)
    {
        if (player1NameText != null)
            player1NameText.text = invite.senderUsername;
        
        if (player1RankText != null)
            player1RankText.text = $"{invite.senderRank} {invite.senderRankTier}";
        
        if (player2NameText != null)
            player2NameText.text = PlayFabAuthManager.Instance.Username;
        
        var myStats = PlayFabDataManager.Instance.GetCurrentStats();
        if (player2RankText != null && myStats != null)
            player2RankText.text = $"{myStats.rank} {myStats.rankTier}";
        
        Debug.Log("<color=cyan>  Using legacy 2-player UI</color>");
    }
    
    private void ShowDynamicPlayerSlots(GameInvite invite)
    {
        ClearDynamicSlots();
        
        int totalSlots = invite.playerCount;
        
        for (int i = 0; i < totalSlots; i++)
        {
            GameObject slotObj = Instantiate(playerSlotPrefab, playerSlotsContainer);
            PlayerSlotUI slotUI = slotObj.GetComponent<PlayerSlotUI>();
            
            if (slotUI != null)
            {
                slotUI.Initialize(i);
                dynamicPlayerSlots.Add(slotUI);
            }
        }
        
        UpdateDynamicPlayerSlots();
        
        Debug.Log($"<color=cyan>  Created {totalSlots} dynamic player slots</color>");
    }
    
    private void UpdateDynamicPlayerSlots()
    {
        if (!useDynamicSlots || currentInvite == null || dynamicPlayerSlots.Count == 0)
            return;
        
        string localPlayerId = PlayFabAuthManager.Instance.PlayFabId;
        
        // Slot 0: Host (always first)
        UserPublicProfile hostProfile = new UserPublicProfile
        {
            userId = currentInvite.senderId,
            username = currentInvite.senderUsername,
            displayId = currentInvite.senderDisplayId,
            rank = currentInvite.senderRank,
            rankTier = currentInvite.senderRankTier
        };
        dynamicPlayerSlots[0].ShowFilledSlot(hostProfile);
        
        int slotIndex = 1;
        
        // Get all players from Photon room (if in room)
        if (Photon.Pun.PhotonNetwork.InRoom)
        {
            foreach (var player in Photon.Pun.PhotonNetwork.PlayerList)
            {
                if (player.CustomProperties.ContainsKey("PlayFabId"))
                {
                    string playerId = player.CustomProperties["PlayFabId"].ToString();
                    
                    // Skip host (already in slot 0)
                    if (playerId == currentInvite.senderId)
                        continue;
                    
                    if (slotIndex < dynamicPlayerSlots.Count)
                    {
                        UserPublicProfile profile = new UserPublicProfile
                        {
                            userId = playerId,
                            username = player.NickName,
                            displayId = player.CustomProperties.ContainsKey("DisplayId") ? 
                                player.CustomProperties["DisplayId"].ToString() : playerId.Substring(0, 8),
                            rank = player.CustomProperties.ContainsKey("Rank") ? 
                                player.CustomProperties["Rank"].ToString() : "Unranked",
                            rankTier = player.CustomProperties.ContainsKey("RankTier") ? 
                                (int)player.CustomProperties["RankTier"] : 0
                        };
                        
                        dynamicPlayerSlots[slotIndex].ShowFilledSlot(profile);
                        Debug.Log($"<color=cyan>  Slot {slotIndex}: {profile.username}</color>");
                        slotIndex++;
                    }
                }
            }
        }
        
        // Fill remaining slots as empty
        for (int i = slotIndex; i < dynamicPlayerSlots.Count; i++)
        {
            dynamicPlayerSlots[i].ShowEmptySlot();
        }
    }
    
    private UserPublicProfile GetPlayerProfile(string playerId)
    {
        if (string.IsNullOrEmpty(playerId))
            return null;
        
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
                    displayId = friend.displayId
                };
            }
        }
        
        return new UserPublicProfile
        {
            userId = playerId,
            username = "Player",
            displayId = playerId.Length > 8 ? playerId.Substring(0, 8) : playerId
        };
    }
    
    public void OnPlayerJoined(string playerId)
    {
        if (currentInvite == null)
            return;
        
        if (currentInvite.acceptedPlayerIds == null)
            currentInvite.acceptedPlayerIds = new List<string>();
        
        if (!currentInvite.acceptedPlayerIds.Contains(playerId))
        {
            currentInvite.acceptedPlayerIds.Add(playerId);
        }
        
        if (useDynamicSlots)
        {
            UpdateDynamicPlayerSlots();
        }
        
        UpdateStatusText();
        
        UserPublicProfile profile = GetPlayerProfile(playerId);
        string username = profile != null ? profile.username : "Player";
        Debug.Log($"<color=lime>✓ {username} joined the match!</color>");
        
        // Check if all players joined
        if (IsMatchComplete())
        {
            OnAllPlayersJoined();
        }
    }
    
    public void OnPlayerLeft(string playerId)
    {
        if (currentInvite == null)
            return;
        
        if (currentInvite.acceptedPlayerIds != null)
        {
            currentInvite.acceptedPlayerIds.Remove(playerId);
        }
        
        if (useDynamicSlots)
        {
            UpdateDynamicPlayerSlots();
        }
        
        UpdateStatusText();
        
        Debug.Log($"<color=yellow>Player left the match</color>");
    }
    
    private bool IsMatchComplete()
    {
        if (currentInvite == null)
            return false;
        
        int acceptedCount = currentInvite.acceptedPlayerIds != null ? currentInvite.acceptedPlayerIds.Count : 0;
        return acceptedCount >= (currentInvite.playerCount - 1);
    }
    
    private void OnAllPlayersJoined()
    {
        if (statusText != null)
            statusText.text = "Match is about to begin...";
        
        if (leaveButton != null)
            leaveButton.interactable = false;
        
        Debug.Log("<color=lime>✓✓✓ All players joined! Match starting...</color>");
    }
    
    private void UpdateStatusText()
    {
        if (statusText == null || currentInvite == null)
            return;
        
        if (IsMatchComplete())
        {
            statusText.text = "Match is about to begin...";
        }
        else
        {
            int acceptedCount = currentInvite.acceptedPlayerIds != null ? currentInvite.acceptedPlayerIds.Count : 0;
            int remainingSlots = (currentInvite.playerCount - 1) - acceptedCount;
            statusText.text = $"Waiting for {remainingSlots} more player{(remainingSlots > 1 ? "s" : "")}...";
        }
    }
    
    public void OnHostStartedMatch()
    {
        if (statusText != null)
            statusText.text = "Match is starting...";
        
        if (leaveButton != null)
            leaveButton.gameObject.SetActive(false);
        
        Debug.Log("<color=lime>✓ FRIEND RECEIVER: Host started match, updating UI...</color>");
    }
    
    public void OnHostCancelledMatch()
    {
        Debug.LogWarning("<color=yellow>⚠ FRIEND RECEIVER: Host cancelled match!</color>");
        
        if (statusText != null)
            statusText.text = "Host cancelled the match";
        
        if (leaveButton != null)
            leaveButton.gameObject.SetActive(false);
        
        // Leave the Photon room
        if (Photon.Pun.PhotonNetwork.InRoom)
        {
            Debug.Log("<color=cyan>FRIEND RECEIVER: Leaving room due to host cancellation...</color>");
            Photon.Pun.PhotonNetwork.LeaveRoom();
        }
        
        StartCoroutine(CloseAfterDelay(2f));
    }
    
    private System.Collections.IEnumerator CloseAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        HideWaitingScreen();
    }
    
    public void HideWaitingScreen()
    {
        waitingPanel?.SetActive(false);
        ClearDynamicSlots();
        currentInvite = null;
        useDynamicSlots = false;
        
        Debug.Log("<color=cyan>✓ FRIEND RECEIVER: Waiting screen hidden</color>");
    }
    
    private void ClearDynamicSlots()
    {
        foreach (var slot in dynamicPlayerSlots)
        {
            if (slot != null)
                Destroy(slot.gameObject);
        }
        dynamicPlayerSlots.Clear();
    }
    
    private void OnLeaveButtonClicked()
    {
        Debug.Log("<color=yellow>FRIEND RECEIVER: Leave button pressed</color>");
        
        if (currentInvite != null && PhotonFriendInviteManager.Instance != null)
        {
            PhotonFriendInviteManager.Instance.ReceiverLeaveLobby(currentInvite);
        }
        
        HideWaitingScreen();
    }
}
