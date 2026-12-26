using UnityEngine;
using UnityEngine.UI;

public class SimpleAvatarLoader : MonoBehaviour
{
    [SerializeField] private Image targetImage;
    [SerializeField] private bool loadOnStart = true;
    
    private void Start()
    {
        if (loadOnStart)
        {
            LoadAvatar();
        }
    }
    
    public void LoadAvatar()
    {
        if (targetImage == null)
        {
            Debug.LogWarning("<color=yellow>⚠️ SimpleAvatarLoader: targetImage is not assigned</color>");
            return;
        }
        
        string avatarName = PlayerPrefs.GetString("SelectedAvatar", "DefaultAvatar");
        Sprite avatarSprite = Resources.Load<Sprite>($"Avatar/{avatarName}");
        
        if (avatarSprite != null)
        {
            targetImage.sprite = avatarSprite;
            targetImage.preserveAspect = true;
            Debug.Log($"<color=lime>✓ Loaded avatar: {avatarName}</color>");
        }
        else
        {
            Debug.LogWarning($"<color=yellow>⚠️ Failed to load avatar: {avatarName}, trying default</color>");
            avatarSprite = Resources.Load<Sprite>("Avatar/DefaultAvatar");
            if (avatarSprite != null)
            {
                targetImage.sprite = avatarSprite;
                targetImage.preserveAspect = true;
            }
        }
    }
    
    private void OnEnable()
    {
        if (AvatarManager.Instance != null)
        {
            AvatarManager.Instance.OnAvatarChanged += OnAvatarChanged;
        }
    }
    
    private void OnDisable()
    {
        if (AvatarManager.Instance != null)
        {
            AvatarManager.Instance.OnAvatarChanged -= OnAvatarChanged;
        }
    }
    
    private void OnAvatarChanged(string newAvatarName)
    {
        LoadAvatar();
    }
}
