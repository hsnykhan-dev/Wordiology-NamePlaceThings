using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;

public class AvatarManager : MonoBehaviour
{
    public static AvatarManager Instance { get; private set; }

    public static AvatarManager EnsureInstance()
    {
        if (Instance == null && Application.isPlaying)
        {
            new GameObject("AvatarManager").AddComponent<AvatarManager>();
        }

        return Instance;
    }
    
    public event Action<string> OnAvatarChanged;
    
    private const string LOCAL_AVATAR_KEY = "SelectedAvatar";
    private const string PLAYFAB_AVATAR_KEY = "SelectedAvatar";
    private const string DEFAULT_AVATAR_NAME = "DefaultAvatar";
    private const string AVATAR_RESOURCE_PATH = "Avatar/";
    
    private string currentAvatarName;
    private Dictionary<string, Sprite> avatarCache = new Dictionary<string, Sprite>();
    private Dictionary<string, string> playerAvatarCache = new Dictionary<string, string>();
    
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        Instance = this;
        DontDestroyOnLoad(gameObject);
        
        LoadLocalAvatar();
        Debug.Log("<color=cyan>✓ AvatarManager initialized</color>");
    }
    
    private void Start()
    {
        if (PlayFabAuthManager.Instance != null)
        {
            PlayFabAuthManager.Instance.OnLoginSuccess += OnPlayFabLoginSuccess;
        }
        
        StartCoroutine(TrySyncOnStart());
    }
    
    private void OnDestroy()
    {
        if (PlayFabAuthManager.Instance != null)
        {
            PlayFabAuthManager.Instance.OnLoginSuccess -= OnPlayFabLoginSuccess;
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }
    
    private void LoadLocalAvatar()
    {
        currentAvatarName = PlayerPrefs.GetString(LOCAL_AVATAR_KEY, DEFAULT_AVATAR_NAME);
        Debug.Log($"<color=yellow>📂 Loaded local avatar: {currentAvatarName}</color>");
    }
    
    private void SaveLocalAvatar()
    {
        PlayerPrefs.SetString(LOCAL_AVATAR_KEY, currentAvatarName);
        PlayerPrefs.Save();
    }
    
    private IEnumerator TrySyncOnStart()
    {
        yield return new WaitForSeconds(2f);
        
        if (IsOnline())
        {
            yield return StartCoroutine(LoadAvatarFromPlayFab());
        }
    }
    
    private void OnPlayFabLoginSuccess()
    {
        StartCoroutine(LoadAvatarFromPlayFab());
    }
    
    public string GetCurrentAvatarName()
    {
        return currentAvatarName;
    }
    
    public Sprite GetCurrentAvatarSprite()
    {
        return LoadAvatarSprite(currentAvatarName);
    }
    
    public void SetAvatar(string avatarName)
    {
        if (string.IsNullOrEmpty(avatarName))
        {
            avatarName = DEFAULT_AVATAR_NAME;
        }
        
        currentAvatarName = avatarName;
        SaveLocalAvatar();
        
        OnAvatarChanged?.Invoke(currentAvatarName);
        Debug.Log($"<color=lime>✓ Avatar set to: {currentAvatarName}</color>");
        
        if (IsOnline())
        {
            StartCoroutine(SaveAvatarToPlayFab());
        }
    }
    
    public Sprite LoadAvatarSprite(string avatarName)
    {
        if (string.IsNullOrEmpty(avatarName))
        {
            avatarName = DEFAULT_AVATAR_NAME;
        }
        
        if (avatarCache.ContainsKey(avatarName))
        {
            return avatarCache[avatarName];
        }
        
        string path = AVATAR_RESOURCE_PATH + avatarName;
        Sprite sprite = Resources.Load<Sprite>(path);
        
        if (sprite == null)
        {
            Debug.LogWarning($"<color=yellow>⚠️ Avatar '{avatarName}' not found, loading default</color>");
            path = AVATAR_RESOURCE_PATH + DEFAULT_AVATAR_NAME;
            sprite = Resources.Load<Sprite>(path);
        }
        
        if (sprite != null)
        {
            avatarCache[avatarName] = sprite;
        }
        
        return sprite;
    }
    
    public List<string> GetAllAvatarNames()
    {
        List<string> avatarNames = new List<string>();
        
        // Try loading as Sprites first
        Sprite[] avatarSprites = Resources.LoadAll<Sprite>(AVATAR_RESOURCE_PATH);
        Debug.Log($"<color=cyan>AvatarManager: Found {avatarSprites.Length} Sprite assets in '{AVATAR_RESOURCE_PATH}'</color>");
        
        foreach (Sprite avatar in avatarSprites)
        {
            avatarNames.Add(avatar.name);
            Debug.Log($"<color=cyan>  - Sprite: {avatar.name}</color>");
        }
        
        // Also try loading as Texture2D (in case textures are not configured as Sprites)
        Texture2D[] avatarTextures = Resources.LoadAll<Texture2D>(AVATAR_RESOURCE_PATH);
        Debug.Log($"<color=cyan>AvatarManager: Found {avatarTextures.Length} Texture2D assets in '{AVATAR_RESOURCE_PATH}'</color>");
        
        foreach (Texture2D texture in avatarTextures)
        {
            // Only add if not already in list
            if (!avatarNames.Contains(texture.name))
            {
                avatarNames.Add(texture.name);
                Debug.Log($"<color=cyan>  - Texture2D: {texture.name}</color>");
            }
        }
        
        if (avatarNames.Count == 0)
        {
            Debug.LogError($"<color=red>✗ No avatars found in Resources/{AVATAR_RESOURCE_PATH}!</color>");
            Debug.LogError($"<color=red>  Make sure images are in: Assets/Resources/Avatar/</color>");
            Debug.LogError($"<color=red>  And textures are set to Texture Type: Sprite (2D and UI)</color>");
        }
        
        return avatarNames;
    }
    
    public void CachePlayerAvatar(string playFabId, string avatarName)
    {
        playerAvatarCache[playFabId] = avatarName;
    }
    
    public string GetCachedPlayerAvatar(string playFabId)
    {
        if (playerAvatarCache.ContainsKey(playFabId))
        {
            return playerAvatarCache[playFabId];
        }
        return DEFAULT_AVATAR_NAME;
    }
    
    public void FetchPlayerAvatar(string playFabId, Action<string> onSuccess, Action onFailure = null)
    {
        if (playerAvatarCache.ContainsKey(playFabId))
        {
            onSuccess?.Invoke(playerAvatarCache[playFabId]);
            return;
        }
        
        StartCoroutine(FetchPlayerAvatarFromPlayFab(playFabId, onSuccess, onFailure));
    }
    
    private IEnumerator LoadAvatarFromPlayFab()
    {
        if (!IsOnline())
        {
            Debug.Log("<color=yellow>⚠️ Not authenticated, using local avatar</color>");
            yield break;
        }
        
        bool completed = false;
        bool success = false;
        string loadedAvatar = DEFAULT_AVATAR_NAME;
        
        var request = new GetUserDataRequest
        {
            Keys = new List<string> { PLAYFAB_AVATAR_KEY }
        };
        
        PlayFabClientAPI.GetUserData(request,
            result =>
            {
                if (result.Data != null && result.Data.ContainsKey(PLAYFAB_AVATAR_KEY))
                {
                    loadedAvatar = result.Data[PLAYFAB_AVATAR_KEY].Value;
                    success = true;
                    Debug.Log($"<color=lime>✓ Avatar loaded from PlayFab: {loadedAvatar}</color>");
                }
                else
                {
                    Debug.Log("<color=yellow>⚠️ No avatar found in PlayFab, using local</color>");
                }
                completed = true;
            },
            error =>
            {
                Debug.LogError($"<color=red>❌ Failed to load avatar from PlayFab: {error.ErrorMessage}</color>");
                completed = true;
            });
        
        yield return new WaitUntil(() => completed);
        
        if (success && loadedAvatar != currentAvatarName)
        {
            currentAvatarName = loadedAvatar;
            SaveLocalAvatar();
            OnAvatarChanged?.Invoke(currentAvatarName);
        }
    }
    
    private IEnumerator SaveAvatarToPlayFab()
    {
        if (!IsOnline())
        {
            Debug.Log("<color=yellow>⚠️ Offline: Avatar will sync when online</color>");
            yield break;
        }
        
        bool completed = false;
        
        var data = new Dictionary<string, string>
        {
            { PLAYFAB_AVATAR_KEY, currentAvatarName }
        };
        
        var request = new UpdateUserDataRequest
        {
            Data = data
        };
        
        PlayFabClientAPI.UpdateUserData(request,
            result =>
            {
                Debug.Log($"<color=lime>✓ Avatar saved to PlayFab: {currentAvatarName}</color>");
                completed = true;
            },
            error =>
            {
                Debug.LogError($"<color=red>❌ Failed to save avatar to PlayFab: {error.ErrorMessage}</color>");
                completed = true;
            });
        
        yield return new WaitUntil(() => completed);
    }
    
    private IEnumerator FetchPlayerAvatarFromPlayFab(string playFabId, Action<string> onSuccess, Action onFailure)
    {
        if (!IsOnline())
        {
            onFailure?.Invoke();
            yield break;
        }
        
        bool completed = false;
        string fetchedAvatar = DEFAULT_AVATAR_NAME;
        bool success = false;
        
        var request = new GetUserDataRequest
        {
            PlayFabId = playFabId,
            Keys = new List<string> { PLAYFAB_AVATAR_KEY }
        };
        
        PlayFabClientAPI.GetUserData(request,
            result =>
            {
                if (result.Data != null && result.Data.ContainsKey(PLAYFAB_AVATAR_KEY))
                {
                    fetchedAvatar = result.Data[PLAYFAB_AVATAR_KEY].Value;
                    playerAvatarCache[playFabId] = fetchedAvatar;
                    success = true;
                }
                completed = true;
            },
            error =>
            {
                Debug.LogError($"<color=red>❌ Failed to fetch avatar for {playFabId}: {error.ErrorMessage}</color>");
                completed = true;
            });
        
        yield return new WaitUntil(() => completed);
        
        if (success)
        {
            onSuccess?.Invoke(fetchedAvatar);
        }
        else
        {
            onFailure?.Invoke();
        }
    }
    
    private bool IsOnline()
    {
        return PlayFabAuthManager.Instance != null && PlayFabAuthManager.Instance.IsAuthenticated;
    }
}
