using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Threading.Tasks;
using PlayFab;
using PlayFab.ClientModels;
using System;



public class EditProfileManager : MonoBehaviour
{
    [Header("Edit Profile Panel")]
    [SerializeField] private GameObject editProfilePanel;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button saveButton;

    [Header("User Display")]
    [SerializeField] private Image avatarPreviewImage;
    [SerializeField] private TextMeshProUGUI usernameDisplayText;
    [SerializeField] private Button editUsernameButton;

    [Header("Tabs")]
    [SerializeField] private Button avatarTabButton;
    [SerializeField] private Button badgeTabButton;
    [SerializeField] private Button countryTabButton;
    [SerializeField] private GameObject avatarTabContent;
    [SerializeField] private GameObject badgeTabContent;
    [SerializeField] private GameObject countryTabContent;

    [Header("Selection Grid")]
    [SerializeField] private Transform avatarGridContainer;
    [SerializeField] private Transform badgeGridContainer;
    [SerializeField] private Transform countryGridContainer;
    [SerializeField] private GameObject selectionItemPrefab;

    [Header("Edit Username Panel")]
    [SerializeField] private GameObject editUsernamePanel;
    [SerializeField] private TMP_InputField usernameInputField;
    [SerializeField] private Button saveUsernameButton;
    [SerializeField] private Button cancelUsernameButton;

    [Header("Configuration")]
    [SerializeField] private ProfileAssetConfig assetConfig;

    private PlayerProfile tempProfile;
    private PlayerProfile currentProfile;
    private ProfileScreenManager profileScreenManager;
    private string tempSelectedAvatar;

    private enum Tab { Avatar, Badge, Country }
    private Tab currentTab = Tab.Avatar;

    private void Awake()
    {
        if (editProfilePanel != null)
            editProfilePanel.SetActive(false);

        if (editUsernamePanel != null)
            editUsernamePanel.SetActive(false);
    }

    private void Start()
    {
        SetupButtons();
    }

    private void SetupButtons()
    {
        closeButton?.onClick.AddListener(CloseEditProfile);
        saveButton?.onClick.AddListener(SaveProfileChanges);

        avatarTabButton?.onClick.AddListener(() => SwitchTab(Tab.Avatar));
        badgeTabButton?.onClick.AddListener(() => SwitchTab(Tab.Badge));
        countryTabButton?.onClick.AddListener(() => SwitchTab(Tab.Country));

        editUsernameButton?.onClick.AddListener(OpenUsernameEdit);
        saveUsernameButton?.onClick.AddListener(SaveUsername);
        cancelUsernameButton?.onClick.AddListener(CloseUsernameEdit);
    }

    public void OpenEditProfile(ProfileScreenManager manager)
    {
        profileScreenManager = manager;
        currentProfile = PlayerProfile.Load();
        tempProfile = JsonUtility.FromJson<PlayerProfile>(JsonUtility.ToJson(currentProfile));
        
        if (AvatarManager.Instance != null)
        {
            tempSelectedAvatar = AvatarManager.Instance.GetCurrentAvatarName();
        }

        if (editProfilePanel != null)
        {
            editProfilePanel.SetActive(true);
            UpdatePreview();
            SwitchTab(Tab.Avatar);
            Debug.Log("<color=cyan>Edit Profile opened</color>");
        }
    }

    private void CloseEditProfile()
    {
        if (editProfilePanel != null)
        {
            editProfilePanel.SetActive(false);
            Debug.Log("<color=yellow>Edit Profile closed without saving</color>");
        }
    }

    private async void SaveProfileChanges()
{
    currentProfile.username = tempProfile.username;
    currentProfile.avatarID = tempProfile.avatarID;
    currentProfile.badgeID = tempProfile.badgeID;
    currentProfile.countryCode = tempProfile.countryCode;
    
    currentProfile.Save();
    
    if (AvatarManager.Instance != null && !string.IsNullOrEmpty(tempSelectedAvatar))
    {
        AvatarManager.Instance.SetAvatar(tempSelectedAvatar);
    }

    bool playfabSuccess = await SyncToPlayFab();
    
    if (playfabSuccess)
    {
        Debug.Log("<color=lime>✓ Profile synced to PlayFab!</color>");
    }
    else
    {
        Debug.Log("<color=yellow>⚠ Profile saved locally only (PlayFab sync failed or not authenticated)</color>");
    }

    if (profileScreenManager != null)
    {
        profileScreenManager.RefreshProfile();
    }

    CloseEditProfile();
}

private async Task<bool> SyncToPlayFab()
{
    if (PlayFabAuthManager.Instance == null || !PlayFabAuthManager.Instance.IsAuthenticated)
    {
        Debug.Log("<color=yellow>Not authenticated - profile saved locally only</color>");
        return false;
    }

    try
    {
        var tcs = new TaskCompletionSource<bool>();

        // Save profile data to PlayFab
        var profileData = new Dictionary<string, string>
        {
            { "avatarID", currentProfile.avatarID.ToString() },
            { "badgeID", currentProfile.badgeID.ToString() },
            { "countryCode", currentProfile.countryCode }
        };

        var request = new PlayFab.ClientModels.UpdateUserDataRequest
        {
            Data = profileData,
            Permission = PlayFab.ClientModels.UserDataPermission.Public
        };

        PlayFabClientAPI.UpdateUserData(request,
            result =>
            {
                Debug.Log("<color=lime>✓ Profile data synced to PlayFab</color>");
                tcs.SetResult(true);
            },
            error =>
            {
                Debug.LogError($"Failed to sync profile to PlayFab: {error.ErrorMessage}");
                tcs.SetResult(false);
            });

        // Also update username on PlayFab
        var usernameRequest = new PlayFab.ClientModels.UpdateUserTitleDisplayNameRequest
        {
            DisplayName = currentProfile.username
        };

        PlayFabClientAPI.UpdateUserTitleDisplayName(usernameRequest,
            result =>
            {
                Debug.Log($"<color=lime>✓ Username synced to PlayFab: {currentProfile.username}</color>");
            },
            error =>
            {
                Debug.LogWarning($"Failed to sync username: {error.ErrorMessage}");
            });

        return await tcs.Task;
    }
    catch (Exception e)
    {
        Debug.LogError($"Exception syncing to PlayFab: {e.Message}");
        return false;
    }
}


    private void UpdatePreview()
    {
        if (usernameDisplayText != null)
            usernameDisplayText.text = tempProfile.username;

        if (avatarPreviewImage != null && AvatarManager.Instance != null)
        {
            Sprite avatarSprite = AvatarManager.Instance.LoadAvatarSprite(tempSelectedAvatar);
            if (avatarSprite != null)
                avatarPreviewImage.sprite = avatarSprite;
        }
    }

    private void SwitchTab(Tab tab)
    {
        currentTab = tab;

        if (avatarTabContent != null) avatarTabContent.SetActive(tab == Tab.Avatar);
        if (badgeTabContent != null) badgeTabContent.SetActive(tab == Tab.Badge);
        if (countryTabContent != null) countryTabContent.SetActive(tab == Tab.Country);

        PopulateGrid();
    }

    private void PopulateGrid()
    {
        if (assetConfig == null)
        {
            Debug.LogError("ProfileAssetConfig not assigned!");
            return;
        }

        switch (currentTab)
        {
            case Tab.Avatar:
                PopulateAvatarGrid();
                break;
            case Tab.Badge:
                PopulateBadgeGrid();
                break;
            case Tab.Country:
                PopulateCountryGrid();
                break;
        }
    }

    private void PopulateAvatarGrid()
    {
        ClearGrid(avatarGridContainer);
        
        if (AvatarManager.Instance == null)
        {
            Debug.LogWarning("<color=yellow>⚠️ AvatarManager not available</color>");
            return;
        }

        List<string> avatarNames = AvatarManager.Instance.GetAllAvatarNames();
        Debug.Log($"<color=cyan>Loading {avatarNames.Count} avatars: {string.Join(", ", avatarNames)}</color>");
        
        foreach (string avatarName in avatarNames)
        {
            GameObject item = Instantiate(selectionItemPrefab, avatarGridContainer);
            Image iconImage = item.GetComponent<Image>();
            Button button = item.GetComponent<Button>();

            Sprite avatarSprite = AvatarManager.Instance.LoadAvatarSprite(avatarName);
            
            if (avatarSprite != null)
            {
                Debug.Log($"<color=lime>✓ Loaded avatar sprite: {avatarName}</color>");
                if (iconImage != null)
                {
                    iconImage.sprite = avatarSprite;
                    iconImage.preserveAspect = true;
                    Debug.Log($"<color=lime>✓ Set sprite on Image component for: {avatarName}</color>");
                }
                else
                {
                    Debug.LogError($"<color=red>✗ Image component not found on item!</color>");
                }
            }
            else
            {
                Debug.LogWarning($"<color=yellow>⚠️ Failed to load avatar sprite: {avatarName}</color>");
            }

            if (button != null)
            {
                string name = avatarName;
                button.onClick.AddListener(() => SelectAvatarByName(name));
            }
        }
    }

    private void PopulateBadgeGrid()
    {
        ClearGrid(badgeGridContainer);

        foreach (var badge in assetConfig.badges)
        {
            GameObject item = Instantiate(selectionItemPrefab, badgeGridContainer);
            Image iconImage = item.GetComponent<Image>();
            Button button = item.GetComponent<Button>();

            if (iconImage != null && badge.sprite != null)
                iconImage.sprite = badge.sprite;

            if (button != null)
            {
                int badgeId = badge.id;
                button.onClick.AddListener(() => SelectBadge(badgeId));
            }
        }
    }

    private void PopulateCountryGrid()
    {
        ClearGrid(countryGridContainer);

        foreach (var country in assetConfig.countries)
        {
            GameObject item = Instantiate(selectionItemPrefab, countryGridContainer);
            Image iconImage = item.GetComponent<Image>();
            Button button = item.GetComponent<Button>();

            if (iconImage != null && country.flagSprite != null)
                iconImage.sprite = country.flagSprite;

            if (button != null)
            {
                string code = country.countryCode;
                button.onClick.AddListener(() => SelectCountry(code));
            }
        }
    }

    private void ClearGrid(Transform container)
    {
        if (container == null) return;

        foreach (Transform child in container)
        {
            Destroy(child.gameObject);
        }
    }

    private void SelectAvatar(int avatarID)
    {
        tempProfile.avatarID = avatarID;
        UpdatePreview();
        Debug.Log($"<color=cyan>Avatar selected: {avatarID}</color>");
    }
    
    private void SelectAvatarByName(string avatarName)
    {
        tempSelectedAvatar = avatarName;
        UpdatePreview();
        Debug.Log($"<color=cyan>Avatar selected: {avatarName}</color>");
    }

    private void SelectBadge(int badgeID)
    {
        tempProfile.badgeID = badgeID;
        Debug.Log($"<color=cyan>Badge selected: {badgeID}</color>");
    }

    private void SelectCountry(string countryCode)
    {
        tempProfile.countryCode = countryCode;
        Debug.Log($"<color=cyan>Country selected: {countryCode}</color>");
    }

    private void OpenUsernameEdit()
    {
        if (editUsernamePanel != null)
        {
            editUsernamePanel.SetActive(true);
            if (usernameInputField != null)
                usernameInputField.text = tempProfile.username;
        }
    }

    private void CloseUsernameEdit()
    {
        if (editUsernamePanel != null)
            editUsernamePanel.SetActive(false);
    }

    private void SaveUsername()
    {
        if (usernameInputField == null || string.IsNullOrEmpty(usernameInputField.text))
        {
            Debug.LogWarning("Username is empty");
            return;
        }

        string newUsername = usernameInputField.text.Trim();

        if (newUsername.Length < 3 || newUsername.Length > 20)
        {
            Debug.LogWarning("Username must be 3-20 characters");
            return;
        }

        tempProfile.username = newUsername;
        UpdatePreview();
        CloseUsernameEdit();
        
        Debug.Log($"<color=lime>✓ Username updated to: {newUsername}</color>");
    }
}
