using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerProfileDisplay : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Image profileImage;
    [SerializeField] private AvatarDisplay avatarDisplay;
    [SerializeField] private Image glowImage;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI statusText;
    
    [Header("Glow Settings")]
    [SerializeField] private bool isPlayer = true;
    [SerializeField] private Color playerGlowColor = new Color(0.3f, 0.7f, 1f);
    [SerializeField] private Color opponentGlowColor = new Color(1f, 0.6f, 0.2f);
    [SerializeField] private float glowPulseSpeed = 1.5f;
    [SerializeField] private float glowIntensity = 0.2f;
    
    private float baseAlpha = 0.7f;
    
    private void Start()
    {
        SetupGlow();
        
        if (statusText != null && isPlayer)
        {
            statusText.gameObject.SetActive(false);
        }
    }
    
    private void SetupGlow()
    {
        if (glowImage == null) return;
        
        Color glowColor = isPlayer ? playerGlowColor : opponentGlowColor;
        glowColor.a = baseAlpha;
        glowImage.color = glowColor;
    }
    
    private void Update()
    {
        if (glowImage != null)
        {
            float pulse = Mathf.PingPong(Time.time * glowPulseSpeed, 1f);
            float alpha = baseAlpha + (pulse * glowIntensity);
            
            Color glowColor = isPlayer ? playerGlowColor : opponentGlowColor;
            glowColor.a = alpha;
            glowImage.color = glowColor;
        }
    }
    
    public void SetPlayerInfo(string playerName, Sprite profileSprite = null)
    {
        if (nameText != null)
        {
            nameText.text = playerName;
        }
        
        if (profileImage != null && profileSprite != null)
        {
            profileImage.sprite = profileSprite;
        }
    }
    
    public void SetPlayerInfo(string playerName, string avatarName)
    {
        if (nameText != null)
        {
            nameText.text = playerName;
        }
        
        if (avatarDisplay != null && !string.IsNullOrEmpty(avatarName))
        {
            Debug.Log($"<color=cyan>PlayerProfileDisplay: Setting avatar '{avatarName}' for {playerName}</color>");
            avatarDisplay.SetAvatar(avatarName);
        }
        else if (avatarDisplay == null)
        {
            Debug.LogWarning($"<color=yellow>PlayerProfileDisplay: AvatarDisplay is null for {playerName}</color>");
        }
    }
    
    public void LoadPlayerAvatar()
    {
        if (avatarDisplay != null)
        {
            Debug.Log("<color=cyan>PlayerProfileDisplay: Loading player avatar</color>");
            avatarDisplay.LoadPlayerAvatar();
        }
        else
        {
            Debug.LogWarning("<color=yellow>PlayerProfileDisplay: AvatarDisplay is null, cannot load player avatar</color>");
        }
    }
    
    public void LoadAvatarFromPlayFabId(string playFabId)
    {
        if (avatarDisplay != null && !string.IsNullOrEmpty(playFabId))
        {
            Debug.Log($"<color=cyan>PlayerProfileDisplay: Loading avatar from PlayFabId: {playFabId}</color>");
            avatarDisplay.LoadAvatarFromPlayFabId(playFabId);
        }
        else if (avatarDisplay == null)
        {
            Debug.LogWarning("<color=yellow>PlayerProfileDisplay: AvatarDisplay is null, cannot load from PlayFabId</color>");
        }
    }
    
    public void SetStatus(string status)
    {
        if (statusText != null && !isPlayer)
        {
            statusText.text = status;
            statusText.gameObject.SetActive(true);
        }
    }
    
    public void HideStatus()
    {
        if (statusText != null)
        {
            statusText.gameObject.SetActive(false);
        }
    }
}
