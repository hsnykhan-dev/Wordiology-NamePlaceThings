using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Threading.Tasks;
using PlayFab;
using PlayFab.ClientModels;

public class ProfileScreenManager : MonoBehaviour
{
    [Header("Screen Navigation")]
    [SerializeField] private Button backButton;
    
    [Header("Avatar Section")]
    [SerializeField] private Image avatarImage;
    
    [Header("Username Section")]
    [SerializeField] private TextMeshProUGUI usernameText;
    [SerializeField] private Button editUsernameButton;
    [SerializeField] private GameObject usernameEditPanel;
    [SerializeField] private TMP_InputField usernameInputField;
    [SerializeField] private Button saveUsernameButton;
    [SerializeField] private Button cancelUsernameButton;
    
    [Header("Country Section")]
    [SerializeField] private TextMeshProUGUI countryText;
    [SerializeField] private Button editCountryButton;
    [SerializeField] private Image countryFlagImage;
    
    [Header("Display ID Section")]
    [SerializeField] private TextMeshProUGUI displayIdText;
    
    [Header("Stats Section")]
    [SerializeField] private TextMeshProUGUI tierText;
    [SerializeField] private TextMeshProUGUI rankText;
    [SerializeField] private TextMeshProUGUI xpText;
    [SerializeField] private Slider xpProgressBar;
    [SerializeField] private Image rankBadgeImage;
    
    [Header("Currency & Powerups Section")]
    [SerializeField] private TextMeshProUGUI coinsText;
    [SerializeField] private TextMeshProUGUI freezeTimePowerupsText;
    [SerializeField] private TextMeshProUGUI skipQuestionPowerupsText;
    [SerializeField] private TextMeshProUGUI doublePointsPowerupsText;
    
    [Header("Sign-In Section")]
    [SerializeField] private GameObject signInSection;
    [SerializeField] private Button googleSignInButton;
    [SerializeField] private Button appleSignInButton;
    [SerializeField] private Button anonymousSignInButton;
    [SerializeField] private Button signOutButton;
    
    [Header("Email/Password Login Panel")]
    [SerializeField] private GameObject emailLoginPanel;
    [SerializeField] private TMP_InputField emailInputField;
    [SerializeField] private TMP_InputField passwordInputField;
    [SerializeField] private Button loginButton;
    [SerializeField] private Button registerButton;
    [SerializeField] private Button closeLoginPanelButton;
    [SerializeField] private Button showLoginPanelButton;
    
    [Header("Loading")]
    [SerializeField] private GameObject loadingIndicator;
    [SerializeField] private TextMeshProUGUI statusText;

    [Header("Edit Profile")]
    [SerializeField] private EditProfileManager editProfileManager;

    [Header("Configuration")]
    [SerializeField] private ProfileAssetConfig assetConfig;
    [SerializeField] private RankBadgeDatabase rankBadgeDatabase;

    [SerializeField] private Image badgeImage;

    
    
    private PlayerStats currentPlayerStats;
    private bool isAuthenticated = false;
    
    private void Start()
    {
        Debug.Log("<color=cyan>🔵 ProfileScreenManager.Start() - Scene loaded</color>");
        
        SetupButtons();
        
        if (usernameEditPanel != null)
        {
            usernameEditPanel.SetActive(false);
        }
        
        if (emailLoginPanel != null)
        {
            emailLoginPanel.SetActive(false);
        }
        
        CheckAuthenticationState();
        
        Debug.Log("<color=cyan>✓ ProfileSettingScreen initialization complete</color>");
    }
    
    private void SetupButtons()
    {
        Debug.Log("<color=yellow>🔧 Setting up buttons...</color>");
        
        if (backButton != null)
        {
            backButton.onClick.RemoveAllListeners();
            backButton.onClick.AddListener(BackToMainMenu);
            Debug.Log("  ✓ backButton listener added");
        }
        else
        {
            Debug.LogWarning("  ✗ backButton is NULL");
        }
        
        editUsernameButton?.onClick.AddListener(OpenEditProfile);
    
        editCountryButton?.onClick.AddListener(OpenEditProfile);
    
        googleSignInButton?.onClick.AddListener(OnGoogleSignInClicked);
        appleSignInButton?.onClick.AddListener(OnAppleSignInClicked);
        anonymousSignInButton?.onClick.AddListener(OnAnonymousSignInClicked);
        signOutButton?.onClick.AddListener(OnSignOutClicked);
    
        showLoginPanelButton?.onClick.AddListener(ShowEmailLoginPanel);
        closeLoginPanelButton?.onClick.AddListener(HideEmailLoginPanel);
        loginButton?.onClick.AddListener(OnEmailLoginClicked);
        registerButton?.onClick.AddListener(OnEmailRegisterClicked);
        
        Debug.Log($"<color=cyan>✓ Buttons Setup Complete</color>");
    }
    
    private void CheckAuthenticationState()
    {
        Debug.Log("<color=magenta>🔍 Checking authentication state...</color>");
        
        if (PlayFabAuthManager.Instance != null)
        {
            isAuthenticated = PlayFabAuthManager.Instance.IsAuthenticated;
            Debug.Log($"  isAuthenticated: {isAuthenticated}");
            Debug.Log($"  Username: {PlayFabAuthManager.Instance.Username}");
            
            UpdateSignInUI();
            
            if (isAuthenticated)
            {
                Debug.Log("<color=lime>  ✓ User authenticated - loading data...</color>");
                LoadUserData();
            }
            else
            {
                Debug.LogWarning("<color=yellow>  ⚠ User not authenticated</color>");
                ShowLoading(false, "Please sign in to view your profile");
            }
        }
        else
        {
            Debug.LogError("<color=red>  ❌ PlayFabAuthManager not found!</color>");
            ShowLoading(false, "PlayFab not initialized");
        }
    }
    
    private void OpenEditProfile()
    {
        if (editProfileManager != null)
        {
            editProfileManager.OpenEditProfile(this);
        }
    else
        {
            Debug.LogError("EditProfileManager not assigned!");
        }
    }

    public void RefreshProfile()
    {
        UpdateUI();
    }

    private void BackToMainMenu()
    {
        Debug.Log("<color=yellow>⬅️ BackToMainMenu() - Going back to Main Menu...</color>");
        
        if (SceneTransitionManager.Instance != null)
        {
            Debug.Log("  Using SceneTransitionManager");
            SceneTransitionManager.Instance.LoadScene("Main Menu");
        }
        else
        {
            Debug.LogWarning("  SceneTransitionManager not found, using direct load");
            SceneManager.LoadScene("Main Menu");
        }
    }
    
    private async void LoadUserData()
{
    Debug.Log("<color=cyan>📥 LoadUserData() started...</color>");
    
    if (!isAuthenticated || PlayFabAuthManager.Instance == null)
    {
        Debug.LogWarning("<color=yellow>⚠ User not authenticated - cannot load data</color>");
        return;
    }
    
    ShowLoading(true, "Loading profile...");
    
    try
    {
        Debug.Log("  Initializing PlayFab player data...");
        await PlayFabDataManager.Instance.InitializePlayerData();
        
        currentPlayerStats = PlayFabDataManager.Instance.GetCurrentStats();
        Debug.Log($"  Current level: {currentPlayerStats?.level}");
        
        // Load profile from PlayFab
        Debug.Log("  Loading profile from PlayFab...");
        await LoadProfileFromPlayFab();
        
        Debug.Log("  Updating UI...");
        UpdateUI();
        ShowLoading(false);
        
        Debug.Log("<color=lime>✓ LoadUserData() completed successfully</color>");
    }
    catch (Exception e)
    {
        Debug.LogError($"<color=red>❌ Error loading user data: {e.Message}</color>");
        Debug.LogError($"  Stack trace: {e.StackTrace}");
        ShowLoading(false, "Failed to load profile");
    }
}

    
    private void UpdateUI()
{
    PlayerProfile profile = PlayerProfile.Load();

    if (PlayFabAuthManager.Instance != null)
    {
        if (usernameText != null)
            usernameText.text = PlayFabAuthManager.Instance.Username ?? profile.username;
        
        if (displayIdText != null)
            displayIdText.text = $"ID # {PlayFabAuthManager.Instance.DisplayId}";
    }
    else
    {
        if (usernameText != null)
            usernameText.text = profile.username;
    }

    // Load avatar
    if (avatarImage != null && AvatarManager.Instance != null)
    {
        string avatarName = AvatarManager.Instance.GetCurrentAvatarName();
        Sprite avatarSprite = AvatarManager.Instance.LoadAvatarSprite(avatarName);
        if (avatarSprite != null)
        {
            avatarImage.sprite = avatarSprite;
            avatarImage.preserveAspect = true;
        }
    }

    if (assetConfig != null)
    {
        // Update badge
        if (badgeImage != null)
        {
            Sprite badgeSprite = assetConfig.GetBadgeSprite(profile.badgeID);
            if (badgeSprite != null)
            {
                badgeImage.sprite = badgeSprite;
                badgeImage.gameObject.SetActive(true);
                Debug.Log($"<color=cyan>Badge updated: ID {profile.badgeID}</color>");
            }
        }

        // Update country flag
        if (countryFlagImage != null)
        {
            Sprite countrySprite = assetConfig.GetCountryFlag(profile.countryCode);
            if (countrySprite != null)
            {
                countryFlagImage.sprite = countrySprite;
                countryFlagImage.gameObject.SetActive(true);
                Debug.Log($"<color=cyan>Country flag updated: {profile.countryCode}</color>");
            }
        }
    }
    else
    {
        Debug.LogWarning("ProfileAssetConfig not assigned!");
    }

    // Update country text
    if (countryText != null)
        countryText.text = "Country";

    UpdateTierRankXP();
    
    if (PlayFabDataManager.Instance != null)
    {
        int coins = PlayFabDataManager.Instance.GetCurrentCoins();
        
        if (coinsText != null)
            coinsText.text = coins.ToString();
        
        if (freezeTimePowerupsText != null)
            freezeTimePowerupsText.text = "0";
        
        if (skipQuestionPowerupsText != null)
            skipQuestionPowerupsText.text = "0";
        
        if (doublePointsPowerupsText != null)
            doublePointsPowerupsText.text = "0";
    }
}

    
    private void UpdateSignInUI()
    {
        if (signInSection != null)
        {
            signInSection.SetActive(!isAuthenticated);
        }
        
        if (signOutButton != null)
        {
            signOutButton.gameObject.SetActive(isAuthenticated);
        }
    }
    
    private void ShowEmailLoginPanel()
    {
        if (emailLoginPanel != null)
        {
            emailLoginPanel.SetActive(true);
        }
        
        if (emailInputField != null)
        {
            emailInputField.text = "";
        }
        
        if (passwordInputField != null)
        {
            passwordInputField.text = "";
        }
    }
    
    private void HideEmailLoginPanel()
    {
        if (emailLoginPanel != null)
        {
            emailLoginPanel.SetActive(false);
        }
    }
    
    private async void OnEmailLoginClicked()
    {
        if (emailInputField == null || passwordInputField == null)
        {
            ShowLoading(false, "Input fields not configured");
            return;
        }
        
        string email = emailInputField.text.Trim();
        string password = passwordInputField.text;
        
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            ShowLoading(false, "Email and password required");
            return;
        }
        
        if (!IsValidEmail(email))
        {
            ShowLoading(false, "Invalid email format");
            return;
        }
        
        ShowLoading(true, "Logging in...");
        
        if (PlayFabAuthManager.Instance != null)
        {
            bool success = await PlayFabAuthManager.Instance.LoginWithEmail(email, password);
            
            if (success)
            {
                isAuthenticated = true;
                UpdateSignInUI();
                HideEmailLoginPanel();
                LoadUserData();
                Debug.Log($"<color=lime>✓ Logged in as: {email}</color>");
            }
            else
            {
                ShowLoading(false, "Login failed. Check credentials.");
            }
        }
    }
    
    private async void OnEmailRegisterClicked()
    {
        Debug.Log("<color=cyan>🔵 Register button clicked!</color>");
        
        if (emailInputField == null || passwordInputField == null)
        {
            Debug.LogError("❌ Input fields not configured!");
            ShowLoading(false, "Input fields not configured");
            return;
        }
        
        string email = emailInputField.text.Trim();
        string password = passwordInputField.text;
        
        Debug.Log($"<color=cyan>📧 Email: {email}, Password Length: {password.Length}</color>");
        
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            Debug.LogWarning("⚠ Email or password is empty");
            ShowLoading(false, "Email and password required");
            return;
        }
        
        if (!IsValidEmail(email))
        {
            Debug.LogWarning($"⚠ Invalid email format: {email}");
            ShowLoading(false, "Invalid email format");
            return;
        }
        
        if (password.Length < 6)
        {
            Debug.LogWarning($"⚠ Password too short: {password.Length} characters");
            ShowLoading(false, "Password must be at least 6 characters");
            return;
        }
        
        string username = email.Split('@')[0];
        
        Debug.Log($"<color=yellow>🚀 Starting registration for: {email}, username: {username}</color>");
        ShowLoading(true, "Creating account...");
        
        if (PlayFabAuthManager.Instance != null)
        {
            bool success = await PlayFabAuthManager.Instance.RegisterWithEmail(email, password, username);
            
            if (success)
            {
                isAuthenticated = true;
                UpdateSignInUI();
                HideEmailLoginPanel();
                LoadUserData();
                Debug.Log($"<color=lime>✓ Account created: {email}</color>");
            }
            else
            {
                Debug.LogError("❌ Registration failed!");
                ShowLoading(false, "Registration failed");
            }
        }
        else
        {
            Debug.LogError("❌ PlayFabAuthManager.Instance is NULL!");
            ShowLoading(false, "Authentication manager not available");
        }
    }
    
    private bool IsValidEmail(string email)
    {
        try
        {
            var addr = new System.Net.Mail.MailAddress(email);
            return addr.Address == email;
        }
        catch
        {
            return false;
        }
    }
    
    private void OpenUsernameEditPanel()
    {
        if (usernameEditPanel != null)
        {
            usernameEditPanel.SetActive(true);
            
            if (usernameInputField != null && PlayFabAuthManager.Instance != null)
            {
                usernameInputField.text = PlayFabAuthManager.Instance.Username;
            }
        }
    }
    
    private void CloseUsernameEditPanel()
    {
        if (usernameEditPanel != null)
        {
            usernameEditPanel.SetActive(false);
        }
    }
    
    private async void SaveUsername()
    {
        if (usernameInputField == null || string.IsNullOrEmpty(usernameInputField.text))
        {
            Debug.LogWarning("Username is empty");
            ShowLoading(false, "Username cannot be empty");
            return;
        }
        
        string newUsername = usernameInputField.text.Trim();
        
        if (newUsername.Length < 3 || newUsername.Length > 20)
        {
            ShowLoading(false, "Username must be 3-20 characters");
            return;
        }
        
        ShowLoading(true, "Saving username...");
        
        try
        {
            if (PlayFabAuthManager.Instance == null || !PlayFabAuthManager.Instance.IsAuthenticated)
            {
                ShowLoading(false, "Not signed in");
                return;
            }
            
            bool success = await UpdateUsernameAsync(newUsername);
            
            if (success)
            {
                if (usernameText != null)
                {
                    usernameText.text = newUsername;
                }
                
                CloseUsernameEditPanel();
                ShowLoading(false, "Username saved!");
                Debug.Log($"<color=lime>✓ Username updated to: {newUsername}</color>");
            }
            else
            {
                ShowLoading(false, "Failed to save username");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Error saving username: {e.Message}");
            ShowLoading(false, "Error saving username");
        }
    }
    
    private void OnEditCountryClicked()
    {
        Debug.Log("Edit country clicked - Not implemented yet");
    }
    
    private void OnGoogleSignInClicked()
    {
        Debug.Log("<color=yellow>Google Sign-In - Use Email/Password for testing</color>");
        ShowEmailLoginPanel();
    }
    
    private void OnAppleSignInClicked()
    {
        Debug.Log("<color=yellow>Apple Sign-In - Use Email/Password for testing</color>");
        ShowEmailLoginPanel();
    }
    
    private async void OnAnonymousSignInClicked()
    {
        ShowLoading(true, "Signing in...");
        
        if (PlayFabAuthManager.Instance != null)
        {
            bool success = await PlayFabAuthManager.Instance.LoginWithDevice();
            
            if (success)
            {
                isAuthenticated = true;
                UpdateSignInUI();
                LoadUserData();
            }
            else
            {
                ShowLoading(false, "Sign-in failed");
            }
        }
    }
    
    private void OnSignOutClicked()
    {
        ShowLoading(true, "Signing out...");
        
        if (PlayFabAuthManager.Instance != null)
        {
            PlayFabAuthManager.Instance.Logout();
            isAuthenticated = false;
            currentPlayerStats = null;
            
            UpdateSignInUI();
            ShowLoading(false, "Signed out successfully");
            
            Debug.Log("<color=yellow>Signed out</color>");
        }
    }
    
    private void ShowLoading(bool show, string message = "")
    {
        if (loadingIndicator != null)
        {
            loadingIndicator.SetActive(show);
        }
        
        if (statusText != null && !string.IsNullOrEmpty(message))
        {
            statusText.text = message;
            statusText.gameObject.SetActive(true);
            
            if (!show)
            {
                Invoke(nameof(HideStatusText), 2f);
            }
        }
    }
    
    private void HideStatusText()
    {
        if (statusText != null)
        {
            statusText.gameObject.SetActive(false);
        }
    }

    private Task<bool> UpdateUsernameAsync(string newUsername)
    {
        var tcs = new TaskCompletionSource<bool>();
        
        var request = new UpdateUserTitleDisplayNameRequest
        {
            DisplayName = newUsername
        };
        
        PlayFabClientAPI.UpdateUserTitleDisplayName(request,
            result =>
            {
                Debug.Log($"<color=lime>✓ Username updated to: {newUsername}</color>");
                tcs.SetResult(true);
            },
            error =>
            {
                Debug.LogError($"Failed to update username: {error.ErrorMessage}");
                tcs.SetResult(false);
            });
        
        return tcs.Task;
    }

    private async Task LoadProfileFromPlayFab()
{
    if (PlayFabAuthManager.Instance == null || !PlayFabAuthManager.Instance.IsAuthenticated)
        return;

    try
    {
        var tcs = new TaskCompletionSource<bool>();

        var request = new GetUserDataRequest
        {
            PlayFabId = PlayFabAuthManager.Instance.PlayFabId
        };

        PlayFabClientAPI.GetUserData(request,
            result =>
            {
                PlayerProfile profile = PlayerProfile.Load();
                bool hasChanges = false;

                if (result.Data.ContainsKey("avatarID"))
                {
                    profile.avatarID = int.Parse(result.Data["avatarID"].Value);
                    hasChanges = true;
                }

                if (result.Data.ContainsKey("badgeID"))
                {
                    profile.badgeID = int.Parse(result.Data["badgeID"].Value);
                    hasChanges = true;
                }

                if (result.Data.ContainsKey("countryCode"))
                {
                    profile.countryCode = result.Data["countryCode"].Value;
                    hasChanges = true;
                }

                if (hasChanges)
                {
                    profile.Save();
                    UpdateUI();
                    Debug.Log("<color=lime>✓ Profile loaded from PlayFab</color>");
                }

                tcs.SetResult(true);
            },
            error =>
            {
                Debug.LogWarning($"Could not load profile from PlayFab: {error.ErrorMessage}");
                tcs.SetResult(false);
            });

        await tcs.Task;
    }
    catch (Exception e)
    {
        Debug.LogError($"Exception loading profile from PlayFab: {e.Message}");
    }
}

private void UpdateAvatarDisplay()
{
    if (avatarImage != null && AvatarManager.Instance != null)
    {
        Sprite avatarSprite = AvatarManager.Instance.GetCurrentAvatarSprite();
        if (avatarSprite != null)
        {
            avatarImage.sprite = avatarSprite;
            Debug.Log("<color=cyan>✓ Avatar updated from AvatarManager</color>");
        }
    }
}

private void UpdateTierRankXP()
{
    if (XPManager.Instance == null)
    {
        Debug.LogWarning("<color=yellow>⚠️ XPManager not available</color>");
        return;
    }
    
    RankInfo rankInfo = XPManager.Instance.GetCurrentRank();
    
    if (tierText != null)
    {
        tierText.text = rankInfo.tier.ToString().ToUpper();
    }
    
    if (rankText != null)
    {
        rankText.text = rankInfo.rank.ToString().ToUpper();
    }
    
    if (xpText != null)
    {
        xpText.text = $"XP {rankInfo.currentXP} / {rankInfo.maxXP}";
    }
    
    if (xpProgressBar != null)
    {
        xpProgressBar.value = rankInfo.progress;
    }
    
    if (rankBadgeImage != null && rankBadgeDatabase != null)
    {
        Sprite badgeSprite = rankBadgeDatabase.GetBadgeForRank(rankInfo.tier, rankInfo.rank);
        if (badgeSprite != null)
        {
            rankBadgeImage.sprite = badgeSprite;
            Debug.Log($"<color=cyan>✓ Rank badge updated: {rankInfo.tier} {rankInfo.rank}</color>");
        }
    }
    
    Debug.Log($"<color=lime>✓ Profile Tier/Rank/XP updated: {rankInfo.tier} {rankInfo.rank} - {rankInfo.currentXP}/{rankInfo.maxXP} XP</color>");
}


}
