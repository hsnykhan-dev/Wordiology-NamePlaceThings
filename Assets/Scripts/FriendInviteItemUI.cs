using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public class FriendInviteItemUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Image avatarImage;
    [SerializeField] private AvatarDisplay avatarDisplay;
    [SerializeField] private TextMeshProUGUI usernameText;
    [SerializeField] private TextMeshProUGUI rankText;
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private Button sendInviteButton;
    [SerializeField] private TextMeshProUGUI buttonText;
    [SerializeField] private Image buttonBackground;

    [Header("Colors")]
    [SerializeField] private Color onlineColor = Color.green;
    [SerializeField] private Color offlineColor = Color.gray;
    [SerializeField] private Color activeButtonColor = new Color(0.2f, 0.6f, 1f);
    [SerializeField] private Color disabledButtonColor = new Color(0.5f, 0.5f, 0.5f);

    private UserPublicProfile friendProfile;
    private Action<UserPublicProfile> onSendInviteCallback;

    public void Setup(UserPublicProfile profile, bool isOnline, Action<UserPublicProfile> onSendInvite)
    {
        friendProfile = profile;
        onSendInviteCallback = onSendInvite;

        if (usernameText != null)
            usernameText.text = profile.username;

        if (rankText != null)
            rankText.text = $"{profile.rank} {profile.rankTier}";

        if (statusText != null)
        {
            statusText.text = isOnline ? "ONLINE" : "OFFLINE";
            statusText.color = isOnline ? onlineColor : offlineColor;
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

        if (sendInviteButton != null)
        {
            sendInviteButton.interactable = isOnline;
            sendInviteButton.onClick.RemoveAllListeners();
            sendInviteButton.onClick.AddListener(OnSendInviteClicked);
            sendInviteButton.gameObject.SetActive(isOnline);
        }

        if (buttonText != null)
        {
            buttonText.text = "SEND INVITE";
        }

        if (buttonBackground != null)
        {
            buttonBackground.color = isOnline ? activeButtonColor : disabledButtonColor;
        }
    }

    private void OnSendInviteClicked()
    {
        onSendInviteCallback?.Invoke(friendProfile);
    }

    public void SetInviteSent()
    {
        if (sendInviteButton != null)
        {
            sendInviteButton.interactable = false;
        }

        if (buttonText != null)
        {
            buttonText.text = "INVITATION SENT";
        }

        if (buttonBackground != null)
        {
            buttonBackground.color = disabledButtonColor;
        }
    }

    public void ResetButton(string newButtonText = "INVITE")
{
    if (sendInviteButton != null)
    {
        sendInviteButton.interactable = true;
    }

    if (buttonText != null)
    {
        buttonText.text = newButtonText;
    }

    if (buttonBackground != null)
    {
        buttonBackground.color = activeButtonColor;
    }
    
    Debug.Log($"<color=cyan>Button reset for {friendProfile?.username}</color>");
}

}
