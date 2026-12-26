using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class CategoryIconPair
{
    public Category category;
    public Sprite icon;
}

public class CategoryIconMapper : MonoBehaviour
{
    private static CategoryIconMapper instance;
    public static CategoryIconMapper Instance
    {
        get
        {
            if (instance == null && Application.isPlaying)
            {
                GameObject prefab = Resources.Load<GameObject>("CategoryIconMapper");
                if (prefab != null)
                {
                    Instantiate(prefab);
                }
            }

            return instance;
        }
    }

    [Header("Category Icons (Universal)")]
    [Tooltip("Single source of truth for all category icons across all screens")]
    public List<CategoryIconPair> categoryIcons = new List<CategoryIconPair>();

    private Dictionary<Category, Sprite> iconDictionary;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        
        Debug.Log("<color=cyan>CategoryIconMapper initialized and set to DontDestroyOnLoad</color>");
        
        BuildIconDictionary();
    }

    private void BuildIconDictionary()
    {
        iconDictionary = new Dictionary<Category, Sprite>();
        
        foreach (var pair in categoryIcons)
        {
            if (!iconDictionary.ContainsKey(pair.category))
            {
                iconDictionary[pair.category] = pair.icon;
            }
            else
            {
                Debug.LogWarning($"<color=yellow>Duplicate icon entry for category: {pair.category}</color>");
            }
        }
        
        Debug.Log($"<color=lime>✓ Loaded {iconDictionary.Count} category icons</color>");
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    public Sprite GetIcon(Category category)
    {
        if (iconDictionary == null || iconDictionary.Count == 0)
        {
            Debug.LogError("<color=red>Icon dictionary not initialized! Rebuilding...</color>");
            BuildIconDictionary();
        }

        Category mainCategory = DifficultySettings.GetMainCategory(category);
        
        if (iconDictionary.ContainsKey(category))
        {
            return iconDictionary[category];
        }
        
        if (category != mainCategory && iconDictionary.ContainsKey(mainCategory))
        {
            return iconDictionary[mainCategory];
        }

        Debug.LogWarning($"<color=yellow>No icon found for category: {category} (main: {mainCategory})</color>");
        return null;
    }

    public List<Sprite> GetIcons(List<Category> categories)
    {
        List<Sprite> icons = new List<Sprite>();
        
        foreach (var category in categories)
        {
            Sprite icon = GetIcon(category);
            if (icon != null)
            {
                icons.Add(icon);
            }
            else
            {
                Debug.LogWarning($"<color=yellow>Skipping category {category} - no icon found</color>");
            }
        }
        
        return icons;
    }

    public bool HasIcon(Category category)
    {
        Category mainCategory = DifficultySettings.GetMainCategory(category);
        return iconDictionary.ContainsKey(category) || iconDictionary.ContainsKey(mainCategory);
    }

    public int GetTotalIconCount()
    {
        return iconDictionary != null ? iconDictionary.Count : 0;
    }

    #region Backward Compatibility (Deprecated)
    
    [System.Obsolete("Use GetIcon() instead")]
    public Sprite GetLoadingScreenIcon(Category category)
    {
        return GetIcon(category);
    }

    [System.Obsolete("Use GetIcon() instead")]
    public Sprite GetGameScreenIcon(Category category)
    {
        return GetIcon(category);
    }

    [System.Obsolete("Use GetIcons() instead")]
    public List<Sprite> GetLoadingScreenIcons(List<Category> categories)
    {
        return GetIcons(categories);
    }

    [System.Obsolete("Use GetIcons() instead")]
    public List<Sprite> GetGameScreenIcons(List<Category> categories)
    {
        return GetIcons(categories);
    }
    
    #endregion
}
