using System;
using UnityEngine;
using UnityEngine.UI;

public enum AvatarSize
{
    Standard,
    ProfileButton,
    ProfileLarge
}

[RequireComponent(typeof(RectTransform))]
public class AvatarDisplay : MonoBehaviour
{
    [Header("Size Configuration")]
    [SerializeField] private AvatarSize sizePreset = AvatarSize.Standard;
    [SerializeField] private bool useCustomSize = false;
    [SerializeField] private Vector2 customSize = new Vector2(115, 117);
    
    [Header("Background")]
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Color backgroundColor = Color.white;
    
    [Header("Avatar")]
    [SerializeField] private Image avatarImage;
    [SerializeField] private Mask avatarMask;
    
    [Header("Display Mode")]
    [SerializeField] private bool autoLoadPlayerAvatar = true;
    [SerializeField] private string specificAvatarName;
    
    private RectTransform rectTransform;
    private bool isInitialized = false;
    private bool isLoadingFromPlayFabId = false;
    
    private static readonly Vector2 SIZE_STANDARD = new Vector2(115, 117);
    private static readonly Vector2 SIZE_PROFILE_BUTTON = new Vector2(319, 319);
    private static readonly Vector2 SIZE_PROFILE_LARGE = new Vector2(272, 272);
    
    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        if (!isInitialized)
        {
            InitializeComponents();
        }
        ApplySize();
    }
    
    private void Start()
    {
        if (autoLoadPlayerAvatar && !isLoadingFromPlayFabId)
        {
            LoadPlayerAvatar();
            SubscribeToAvatarChanges();
        }
        else if (!string.IsNullOrEmpty(specificAvatarName))
        {
            SetAvatar(specificAvatarName);
        }
    }
    
    private void OnDestroy()
    {
        UnsubscribeFromAvatarChanges();
    }
    
    private void InitializeComponents()
    {
        // Check if there's an existing Image component
        Image existingImage = GetComponent<Image>();
        
        if (existingImage != null)
        {
            // Use the existing setup - this GameObject has an Image
            // We'll use it as the mask background
            backgroundImage = existingImage;
            
            // Set the circular mask sprite
            backgroundImage.sprite = CreateCircleSprite();
            backgroundImage.color = backgroundColor;
            
            // Add Mask component
            if (avatarMask == null)
            {
                avatarMask = GetComponent<Mask>();
                if (avatarMask == null)
                {
                    avatarMask = gameObject.AddComponent<Mask>();
                }
                avatarMask.showMaskGraphic = false; // Hide the white circle, show only masked content
            }
            
            // Create child for avatar image
            Transform avatarChild = transform.Find("AvatarSprite");
            if (avatarChild == null)
            {
                GameObject avatarObj = new GameObject("AvatarSprite");
                avatarObj.transform.SetParent(transform, false);
                avatarImage = avatarObj.AddComponent<Image>();
                
                RectTransform avatarRect = avatarObj.GetComponent<RectTransform>();
                avatarRect.anchorMin = Vector2.zero;
                avatarRect.anchorMax = Vector2.one;
                avatarRect.sizeDelta = Vector2.zero;
                avatarRect.anchoredPosition = Vector2.zero;
                avatarRect.localScale = Vector3.one;
            }
            else
            {
                avatarImage = avatarChild.GetComponent<Image>();
            }
            
            avatarImage.preserveAspect = true;
        }
        else
        {
            // No existing Image - create full structure
            if (backgroundImage == null)
            {
                GameObject bgObj = new GameObject("Background");
                bgObj.transform.SetParent(transform, false);
                backgroundImage = bgObj.AddComponent<Image>();
                
                RectTransform bgRect = bgObj.GetComponent<RectTransform>();
                bgRect.anchorMin = Vector2.zero;
                bgRect.anchorMax = Vector2.one;
                bgRect.sizeDelta = Vector2.zero;
                bgRect.anchoredPosition = Vector2.zero;
                
                backgroundImage.sprite = CreateCircleSprite();
                backgroundImage.color = backgroundColor;
            }
            
            if (avatarImage == null)
            {
                GameObject avatarObj = new GameObject("Avatar");
                avatarObj.transform.SetParent(backgroundImage.transform, false);
                avatarImage = avatarObj.AddComponent<Image>();
                
                RectTransform avatarRect = avatarObj.GetComponent<RectTransform>();
                avatarRect.anchorMin = Vector2.zero;
                avatarRect.anchorMax = Vector2.one;
                avatarRect.sizeDelta = Vector2.zero;
                avatarRect.anchoredPosition = Vector2.zero;
                
                avatarImage.preserveAspect = true;
            }
            
            if (avatarMask == null && backgroundImage != null)
            {
                avatarMask = backgroundImage.gameObject.GetComponent<Mask>();
                if (avatarMask == null)
                {
                    avatarMask = backgroundImage.gameObject.AddComponent<Mask>();
                }
                avatarMask.showMaskGraphic = true;
            }
        }
        
        isInitialized = true;
    }
    
    private void ApplySize()
    {
        Vector2 targetSize = useCustomSize ? customSize : GetPresetSize();
        rectTransform.sizeDelta = targetSize;
    }
    
    private Vector2 GetPresetSize()
    {
        return sizePreset switch
        {
            AvatarSize.Standard => SIZE_STANDARD,
            AvatarSize.ProfileButton => SIZE_PROFILE_BUTTON,
            AvatarSize.ProfileLarge => SIZE_PROFILE_LARGE,
            _ => SIZE_STANDARD
        };
    }
    
    public void SetSizePreset(AvatarSize preset)
    {
        sizePreset = preset;
        useCustomSize = false;
        ApplySize();
    }
    
    public void SetCustomSize(Vector2 size)
    {
        customSize = size;
        useCustomSize = true;
        ApplySize();
    }
    
    public void SetBackgroundColor(Color color)
    {
        backgroundColor = color;
        if (backgroundImage != null)
        {
            backgroundImage.color = color;
        }
    }
    
    public void LoadPlayerAvatar()
    {
        AvatarManager manager = AvatarManager.EnsureInstance();
        if (manager != null)
        {
            SetAvatar(manager.GetCurrentAvatarName());
        }
    }
    
    public void SetAvatar(string avatarName)
    {
        if (!isInitialized)
        {
            InitializeComponents();
        }
        
        AvatarManager manager = AvatarManager.EnsureInstance();
        if (manager != null)
        {
            Sprite avatarSprite = manager.LoadAvatarSprite(avatarName);
            if (avatarSprite != null && avatarImage != null)
            {
                avatarImage.sprite = avatarSprite;
                avatarImage.preserveAspect = true;
                avatarImage.color = Color.white;
            }
            else if (avatarSprite == null)
            {
                Debug.LogWarning($"<color=yellow>⚠️ Failed to load avatar: {avatarName}</color>");
            }
        }
        else
        {
            Debug.LogWarning("<color=yellow>⚠️ AvatarManager not available</color>");
        }
    }
    
    public void LoadAvatarFromPlayFabId(string playFabId)
    {
        isLoadingFromPlayFabId = true;
        
        AvatarManager manager = AvatarManager.EnsureInstance();
        if (manager != null)
        {
            manager.FetchPlayerAvatar(
                playFabId,
                avatarName => SetAvatar(avatarName),
                () => SetAvatar("DefaultAvatar")
            );
        }
    }
    
    private void SubscribeToAvatarChanges()
    {
        if (AvatarManager.Instance != null && autoLoadPlayerAvatar)
        {
            AvatarManager.Instance.OnAvatarChanged += OnAvatarChanged;
        }
    }
    
    private void UnsubscribeFromAvatarChanges()
    {
        if (AvatarManager.Instance != null)
        {
            AvatarManager.Instance.OnAvatarChanged -= OnAvatarChanged;
        }
    }
    
    private void OnAvatarChanged(string newAvatarName)
    {
        if (autoLoadPlayerAvatar)
        {
            SetAvatar(newAvatarName);
        }
    }
    
    private Sprite CreateCircleSprite()
    {
        int resolution = 256;
        Texture2D texture = new Texture2D(resolution, resolution);
        Color[] pixels = new Color[resolution * resolution];
        
        Vector2 center = new Vector2(resolution / 2f, resolution / 2f);
        float radius = resolution / 2f;
        
        for (int y = 0; y < resolution; y++)
        {
            for (int x = 0; x < resolution; x++)
            {
                Vector2 pos = new Vector2(x, y);
                float distance = Vector2.Distance(pos, center);
                
                if (distance <= radius)
                {
                    pixels[y * resolution + x] = Color.white;
                }
                else
                {
                    pixels[y * resolution + x] = Color.clear;
                }
            }
        }
        
        texture.SetPixels(pixels);
        texture.Apply();
        
        return Sprite.Create(texture, new Rect(0, 0, resolution, resolution), new Vector2(0.5f, 0.5f));
    }
    
    private void OnValidate()
    {
        if (Application.isPlaying && isInitialized)
        {
            ApplySize();
            
            if (backgroundImage != null)
            {
                backgroundImage.color = backgroundColor;
            }
        }
    }
}
