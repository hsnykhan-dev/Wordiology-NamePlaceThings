using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class FriendItemUI : MonoBehaviour
{
    [Header("UI Elements")]
    [SerializeField] private Image avatarImage;
    [SerializeField] private AvatarDisplay avatarDisplay;
    [SerializeField] private TextMeshProUGUI usernameText;
    [SerializeField] private TextMeshProUGUI rankText;
    [SerializeField] private TextMeshProUGUI onlineStatusText;
    
    [Header("Friend Actions")]
    [SerializeField] private Button removeFriendButton;
    [SerializeField] private GameObject friendActionsSection;
    
    [Header("Request Actions")]
    [SerializeField] private Button acceptButton;
    [SerializeField] private Button rejectButton;
    [SerializeField] private TextMeshProUGUI requestStatusText;
    [SerializeField] private GameObject requestActionsSection;
    
    private UserPublicProfile friendProfile;
    private FriendRequest friendRequest;
    private FriendData friendData;
    private PublicPlayerProfile publicProfile;
    
    public void SetupAsFriend(FriendData friend)
    {
        friendData = friend;
        
        if (usernameText != null)
            usernameText.text = friend.username ?? "Player";
        
        if (rankText != null)
            rankText.text = $"Level {friend.level} • {friend.rank}";
        
        if (onlineStatusText != null)
        {
            onlineStatusText.text = friend.isOnline ? "Online" : "Offline";
            onlineStatusText.color = friend.isOnline ? Color.green : Color.gray;
        }
        
        if (avatarDisplay != null)
        {
            if (!string.IsNullOrEmpty(friend.avatarName))
            {
                avatarDisplay.SetAvatar(friend.avatarName);
            }
            else if (!string.IsNullOrEmpty(friend.playFabId))
            {
                avatarDisplay.LoadAvatarFromPlayFabId(friend.playFabId);
            }
        }
        
        if (friendActionsSection != null)
            friendActionsSection.SetActive(true);
        
        if (requestActionsSection != null)
            requestActionsSection.SetActive(false);
        
        if (removeFriendButton != null)
        {
            removeFriendButton.onClick.RemoveAllListeners();
            removeFriendButton.onClick.AddListener(() => OnRemoveFriend());
        }
    }
    
    public void SetupAsFriend(UserPublicProfile profile, FriendRequest request = null, FriendRequest outgoingRequest = null)
    {
        friendProfile = profile;
        friendRequest = request;
        
        if (usernameText != null)
            usernameText.text = profile.username ?? "Player";
        
        if (rankText != null)
            rankText.text = $"Level {profile.level} • {profile.rank}";
        
        if (onlineStatusText != null)
        {
            onlineStatusText.text = profile.isOnline ? "Online" : "Offline";
            onlineStatusText.color = profile.isOnline ? Color.green : Color.gray;
        }
        
        if (avatarDisplay != null)
        {
            if (!string.IsNullOrEmpty(profile.avatarName))
            {
                avatarDisplay.SetAvatar(profile.avatarName);
            }
            else if (!string.IsNullOrEmpty(profile.userId))
            {
                avatarDisplay.LoadAvatarFromPlayFabId(profile.userId);
            }
            else
            {
                avatarDisplay.SetAvatar("DefaultAvatar");
            }
        }
        
        bool hasRequest = request != null || outgoingRequest != null;
        
        if (friendActionsSection != null)
            friendActionsSection.SetActive(!hasRequest);
        
        if (requestActionsSection != null)
            requestActionsSection.SetActive(hasRequest);
        
        if (hasRequest && requestStatusText != null)
        {
            if (request != null)
            {
                requestStatusText.text = "Incoming Request";
                if (acceptButton != null)
                {
                    acceptButton.gameObject.SetActive(true);
                    acceptButton.onClick.RemoveAllListeners();
                    acceptButton.onClick.AddListener(() => OnAcceptRequest());
                }
                if (rejectButton != null)
                {
                    rejectButton.gameObject.SetActive(true);
                    rejectButton.onClick.RemoveAllListeners();
                    rejectButton.onClick.AddListener(() => OnRejectRequest());
                }
            }
            else if (outgoingRequest != null)
            {
                requestStatusText.text = "Request Sent";
                if (acceptButton != null) acceptButton.gameObject.SetActive(false);
                if (rejectButton != null)
                {
                    rejectButton.gameObject.SetActive(true);
                    rejectButton.onClick.RemoveAllListeners();
                    rejectButton.onClick.AddListener(() => OnCancelRequest());
                }
            }
        }
    }
    
    public void SetupAsFriend(PublicPlayerProfile profile)
    {
        publicProfile = profile;
        
        if (usernameText != null)
            usernameText.text = profile.username ?? "Player";
        
        if (rankText != null)
            rankText.text = $"Level {profile.level} • {profile.rank}";
        
        if (onlineStatusText != null)
        {
            onlineStatusText.text = profile.isOnline ? "Online" : "Offline";
            onlineStatusText.color = profile.isOnline ? Color.green : Color.gray;
        }
        
        if (avatarDisplay != null && !string.IsNullOrEmpty(profile.playFabId))
        {
            avatarDisplay.LoadAvatarFromPlayFabId(profile.playFabId);
        }
        
        if (friendActionsSection != null)
            friendActionsSection.SetActive(true);
        
        if (requestActionsSection != null)
            requestActionsSection.SetActive(false);
        
        if (removeFriendButton != null)
        {
            removeFriendButton.onClick.RemoveAllListeners();
            removeFriendButton.onClick.AddListener(() => OnRemoveFriend());
        }
    }
    
    private async void OnAcceptRequest()
    {
        if (friendRequest == null || PlayFabFriendsManager.Instance == null) return;
        
        Debug.Log($"<color=cyan>Accepting friend request from {friendRequest.senderUsername}...</color>");
        
        bool success = await PlayFabFriendsManager.Instance.AcceptFriendRequest(friendRequest);
        
        if (success)
        {
            Debug.Log($"<color=lime>✓ Friend request accepted!</color>");
            
            if (SocialScreenManager.Instance != null)
            {
                SocialScreenManager.Instance.RefreshFriends();
            }
        }
    }
    
    private async void OnRejectRequest()
    {
        if (friendRequest == null || PlayFabFriendsManager.Instance == null) return;
        
        Debug.Log($"<color=yellow>Rejecting friend request from {friendRequest.senderUsername}...</color>");
        
        bool success = await PlayFabFriendsManager.Instance.RejectFriendRequest(friendRequest);
        
        if (success)
        {
            Debug.Log($"<color=yellow>Friend request rejected</color>");
            
            if (SocialScreenManager.Instance != null)
            {
                SocialScreenManager.Instance.RefreshFriends();
            }
        }
    }
    
    private void OnCancelRequest()
    {
        Debug.Log("Cancel outgoing request - Not implemented");
    }
    
    private async void OnRemoveFriend()
    {
        if (friendData == null || PlayFabFriendsManager.Instance == null) return;
        
        Debug.Log($"<color=yellow>Removing friend {friendData.username}...</color>");
        
        bool success = await PlayFabFriendsManager.Instance.RemoveFriend(friendData.playFabId);
        
        if (success)
        {
            Debug.Log($"<color=lime>✓ Friend removed successfully</color>");
            
            if (SocialScreenManager.Instance != null)
            {
                SocialScreenManager.Instance.RefreshFriends();
            }
        }
    }
}
