using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class Friend4PlayerWaitingUI : MonoBehaviour
{
    public static Friend4PlayerWaitingUI Instance { get; private set; }
    
    [Header("UI References")]
    [SerializeField] private GameObject waitingPanel;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private Transform playerSlotsContainer;
    [SerializeField] private GameObject playerSlotPrefab;
    [SerializeField] private Button leaveButton;
    
    private List<PlayerSlotUI> playerSlots = new List<PlayerSlotUI>();
    private MultiPlayerInvite currentInvite;
    private string localPlayerId;
    
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        Instance = this;
        DontDestroyOnLoad(gameObject);
        
        leaveButton?.onClick.AddListener(OnLeaveButtonClicked);
        waitingPanel?.SetActive(false);
        
        Debug.Log("<color=cyan>✓ Friend4PlayerWaitingUI Instance initialized (FRIEND SYSTEM 4-PLAYER ONLY)</color>");
    }
    
    public void ShowWaitingScreen(MultiPlayerInvite invite)
    {
        currentInvite = invite;
        localPlayerId = PlayFabAuthManager.Instance.PlayFabId;
        
        if (titleText != null)
            titleText.text = "Waiting for Players...";
        
        InitializePlayerSlots(invite.playerCount);
        UpdatePlayerSlots();
        UpdateStatusText();
        
        if (leaveButton != null)
            leaveButton.gameObject.SetActive(true);
        
        waitingPanel?.SetActive(true);
        
        Debug.Log($"<color=lime>═══ FRIEND 4-PLAYER: Waiting Screen Shown ═══</color>");
        Debug.Log($"<color=yellow>• Players: {invite.acceptedPlayerIds.Count + 1}/{invite.playerCount}</color>");
    }
    
    private void InitializePlayerSlots(int count)
    {
        ClearPlayerSlots();
        
        if (playerSlotPrefab == null || playerSlotsContainer == null)
        {
            Debug.LogError("PlayerSlot prefab or container not assigned!");
            return;
        }
        
        for (int i = 0; i < count; i++)
        {
            GameObject slotObj = Instantiate(playerSlotPrefab, playerSlotsContainer);
            PlayerSlotUI slotUI = slotObj.GetComponent<PlayerSlotUI>();
            
            if (slotUI != null)
            {
                slotUI.Initialize(i);
                playerSlots.Add(slotUI);
            }
        }
    }
    
    private void UpdatePlayerSlots()
    {
        if (currentInvite == null || playerSlots.Count == 0)
            return;
        
        // Slot 0: Host (always first)
        UserPublicProfile hostProfile = GetPlayerProfile(currentInvite.hostId);
        if (hostProfile != null)
        {
            playerSlots[0].ShowFilledSlot(hostProfile);
        }
        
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
                    if (playerId == currentInvite.hostId)
                        continue;
                    
                    if (slotIndex < playerSlots.Count)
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
                        
                        playerSlots[slotIndex].ShowFilledSlot(profile);
                        Debug.Log($"<color=cyan>  Slot {slotIndex}: {profile.username} ({profile.rank} {profile.rankTier})</color>");
                        slotIndex++;
                    }
                }
            }
        }
        
        // Show empty slots for remaining positions
        for (int i = slotIndex; i < playerSlots.Count; i++)
        {
            playerSlots[i].ShowEmptySlot();
        }
    }
    
    public void OnPlayerJoined(string playerId)
    {
        if (currentInvite == null)
            return;
        
        if (!currentInvite.acceptedPlayerIds.Contains(playerId))
        {
            currentInvite.acceptedPlayerIds.Add(playerId);
        }
        
        UpdatePlayerSlots();
        UpdateStatusText();
        
        UserPublicProfile profile = GetPlayerProfile(playerId);
        string username = profile != null ? profile.username : "Player";
        Debug.Log($"<color=lime>✓ FRIEND 4-PLAYER: {username} joined the match!</color>");
        
        // Check if all players have joined
        if (currentInvite.IsComplete())
        {
            OnAllPlayersJoined();
        }
    }
    
    public void OnPlayerLeft(string playerId)
    {
        if (currentInvite == null)
            return;
        
        currentInvite.acceptedPlayerIds.Remove(playerId);
        
        UpdatePlayerSlots();
        UpdateStatusText();
        
        Debug.Log($"<color=yellow>FRIEND 4-PLAYER: Player left the match</color>");
    }
    
    public void OnHostStartedMatch()
    {
        if (statusText != null)
            statusText.text = "Match is starting...";
        
        if (leaveButton != null)
            leaveButton.gameObject.SetActive(false);
        
        Debug.Log("<color=lime>✓ FRIEND 4-PLAYER: Host started match, updating UI...</color>");
    }
    
    public void OnHostCancelledMatch()
    {
        Debug.LogWarning("<color=yellow>⚠ FRIEND 4-PLAYER: Host cancelled match!</color>");
        
        if (statusText != null)
            statusText.text = "Host cancelled the match";
        
        if (leaveButton != null)
            leaveButton.gameObject.SetActive(false);
        
        // Leave the Photon room
        if (Photon.Pun.PhotonNetwork.InRoom)
        {
            Debug.Log("<color=cyan>FRIEND 4-PLAYER: Leaving room due to host cancellation...</color>");
            Photon.Pun.PhotonNetwork.LeaveRoom();
        }
        
        StartCoroutine(CloseAfterDelay(2f));
    }
    
    private System.Collections.IEnumerator CloseAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        HideWaitingScreen();
    }
    
    private void OnAllPlayersJoined()
    {
        if (statusText != null)
            statusText.text = "Match is about to begin...";
        
        if (leaveButton != null)
            leaveButton.interactable = false;
        
        Debug.Log("<color=lime>✓✓✓ FRIEND 4-PLAYER: All players joined! Match starting...</color>");
    }
    
    private void UpdateStatusText()
    {
        if (statusText == null || currentInvite == null)
            return;
        
        int remainingSlots = currentInvite.GetRemainingSlots();
        
        if (remainingSlots == 0)
        {
            statusText.text = "Match is about to begin...";
        }
        else
        {
            statusText.text = $"Waiting for {remainingSlots} more player{(remainingSlots > 1 ? "s" : "")}...";
        }
    }
    
    private UserPublicProfile GetPlayerProfile(string playerId)
    {
        // Check if it's the host
        if (playerId == currentInvite.hostId)
        {
            return new UserPublicProfile
            {
                userId = currentInvite.hostId,
                username = currentInvite.hostUsername,
                displayId = currentInvite.hostDisplayId
            };
        }
        
        // Check if it's the local player
        if (playerId == PlayFabAuthManager.Instance.PlayFabId)
        {
            return new UserPublicProfile
            {
                userId = PlayFabAuthManager.Instance.PlayFabId,
                username = PlayFabAuthManager.Instance.Username,
                displayId = PlayFabAuthManager.Instance.DisplayId
            };
        }
        
        // Check friends list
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
        
        // Fallback
        return new UserPublicProfile
        {
            userId = playerId,
            username = "Player",
            displayId = playerId.Length > 8 ? playerId.Substring(0, 8) : playerId
        };
    }
    
    private void OnLeaveButtonClicked()
    {
        Debug.Log("<color=yellow>FRIEND 4-PLAYER: Player clicked Leave button</color>");
        
        // Leave Photon room
        if (Photon.Pun.PhotonNetwork.InRoom)
        {
            Photon.Pun.PhotonNetwork.LeaveRoom();
        }
        
        HideWaitingScreen();
        
        // Return to main menu or previous screen
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Play Screen")
        {
            // Stay on Play Screen
            Debug.Log("Returned to Play Screen");
        }
    }
    
    public void HideWaitingScreen()
    {
        waitingPanel?.SetActive(false);
        ClearPlayerSlots();
        currentInvite = null;
    }
    
    private void ClearPlayerSlots()
    {
        foreach (var slot in playerSlots)
        {
            if (slot != null)
                Destroy(slot.gameObject);
        }
        playerSlots.Clear();
    }
}
