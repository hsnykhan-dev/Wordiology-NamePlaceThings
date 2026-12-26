using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public class PlayerSlotUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject emptySlotContainer;
    [SerializeField] private GameObject filledSlotContainer;
    [SerializeField] private Image profilePicture;
    [SerializeField] private AvatarDisplay avatarDisplay;
    [SerializeField] private TextMeshProUGUI usernameText;
    [SerializeField] private TextMeshProUGUI rankText;
    [SerializeField] private GameObject loadingIndicator;
    [SerializeField] private Button removeButton;
    [SerializeField] private Button leaveButton;
    
    private PlayerSlotInfo slotInfo;
    private Action<string> onRemovePlayerCallback;
    
    public void Initialize(int slotIndex)
    {
        slotInfo = new PlayerSlotInfo(slotIndex);
        ShowEmptySlot();
        
        if (removeButton != null)
        {
            removeButton.onClick.AddListener(OnRemoveButtonClicked);
            removeButton.gameObject.SetActive(false);
        }
    }
    
    public void ShowEmptySlot()
    {
        if (emptySlotContainer != null)
            emptySlotContainer.SetActive(true);
        
        if (filledSlotContainer != null)
            filledSlotContainer.SetActive(false);
        
        if (loadingIndicator != null)
            loadingIndicator.SetActive(false);
        
        if (removeButton != null)
            removeButton.gameObject.SetActive(false);
    }
    
    public void ShowWaitingState()
    {
        if (emptySlotContainer != null)
            emptySlotContainer.SetActive(true);
        
        if (filledSlotContainer != null)
            filledSlotContainer.SetActive(false);
        
        if (loadingIndicator != null)
            loadingIndicator.SetActive(false);
        
        if (removeButton != null)
            removeButton.gameObject.SetActive(false);
    }
    
    public void ShowFilledSlot(UserPublicProfile profile, bool showRemoveButton = false)
    {
        slotInfo.SetPlayer(profile);
        
        if (emptySlotContainer != null)
            emptySlotContainer.SetActive(false);
        
        if (filledSlotContainer != null)
            filledSlotContainer.SetActive(true);
        
        if (usernameText != null)
            usernameText.text = profile.username;
        
        if (rankText != null)
        {
            string rankDisplay = $"{profile.rank} {profile.rankTier}";
            rankText.text = rankDisplay;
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
        
        if (loadingIndicator != null)
            loadingIndicator.SetActive(false);
        
        if (removeButton != null)
            removeButton.gameObject.SetActive(showRemoveButton);
        
        if (leaveButton != null)
            leaveButton.gameObject.SetActive(false);
    }
    
    public void SetRemoveButtonCallback(Action<string> callback)
    {
        onRemovePlayerCallback = callback;
    }
    
    public void ShowLeaveButton(Action onLeaveCallback)
    {
        if (leaveButton != null)
        {
            leaveButton.gameObject.SetActive(true);
            leaveButton.onClick.RemoveAllListeners();
            leaveButton.onClick.AddListener(() => onLeaveCallback?.Invoke());
        }
    }
    
    public void HideLeaveButton()
    {
        if (leaveButton != null)
        {
            leaveButton.gameObject.SetActive(false);
        }
    }
    
    private void OnRemoveButtonClicked()
    {
        if (slotInfo != null && !string.IsNullOrEmpty(slotInfo.playerId))
        {
            onRemovePlayerCallback?.Invoke(slotInfo.playerId);
        }
    }
    
    public void ClearSlot()
    {
        slotInfo.Clear();
        ShowEmptySlot();
    }
    
    public PlayerSlotInfo GetSlotInfo()
    {
        return slotInfo;
    }
    
    public bool IsEmpty()
    {
        return slotInfo.status == PlayerSlotStatus.Empty;
    }
    
    public bool IsFilled()
    {
        return slotInfo.status == PlayerSlotStatus.Filled;
    }
}
