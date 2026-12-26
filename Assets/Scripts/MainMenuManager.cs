using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Threading.Tasks;
using Photon.Pun;

public class MainMenuManager : MonoBehaviour
{
    [Header("Scene Names")]
    [SerializeField] private string playSceneName = "Play Screen";
    [SerializeField] private string gameSceneName = "Game Screen";
    [SerializeField] private string leaderboardSceneName = "Leaderboard";
    [SerializeField] private string profileSceneName = "ProfileSettingScreen";
    [SerializeField] private string socialSceneName = "Social Circle";
    [SerializeField] private string tasksSceneName = "Tasks";

    [Header("Header UI")]
    [SerializeField] private TextMeshProUGUI energyText;
    [SerializeField] private TextMeshProUGUI levelText;
    [SerializeField] private TextMeshProUGUI coinsText;
    [SerializeField] private Image energyBarFill;
    [SerializeField] private Image xpBarFill;
    [SerializeField] private Image rankBadgeImage;

    [Header("Main Buttons")]
    [SerializeField] private Button profileButton;
    [SerializeField] private Button playButton;

    [Header("Left Panel Buttons")]
    [SerializeField] private Button dailyFreebiesButton;
    [SerializeField] private Button coinsBundleButton;
    [SerializeField] private Button shopButton;

    [Header("Right Panel Buttons")]
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button socialCircleButton;
    [SerializeField] private Button dailyTasksButton;

    [Header("Bottom Navigation Buttons")]
    [SerializeField] private Button homeButton;
    [SerializeField] private Button leaderboardButton;
    [SerializeField] private Button howToButton;

    [Header("Navigation Selected States")]
    [SerializeField] private GameObject homeSelectedBackground;
    [SerializeField] private GameObject leaderboardSelectedBackground;
    [SerializeField] private GameObject howToSelectedBackground;

    [Header("Social Notification")]
    [SerializeField] private GameObject socialNotificationBadge;

    [Header("Profile Avatar")]
    [SerializeField] private Image profileAvatarImage;

    private int currentEnergy = 100;
    private int maxEnergy = 100;
    private int currentCoins = 1000;
    private int currentLevel = 1;
    private float currentXP = 0f;
    private float maxXP = 100f;
    
    private RankBadgeDatabase badgeDatabase;

    private void Start()
    {
        EnsureXPManagerExists();
        Debug.Log($"<color=cyan>🏠 MainMenuManager.Start() - Photon Status: Connected={PhotonNetwork.IsConnected}, InRoom={PhotonNetwork.InRoom}, CurrentRoom={PhotonNetwork.CurrentRoom?.Name ?? "null"}</color>");
        LoadBadgeDatabase();
        
        SetupButtons();
        WordiologyMatchSetup.ShowHome(transform, OnProfileClicked, OnPlayClicked, OnLeaderboardClicked, OnSocialCircleClicked);
        SetActiveNavigationButton(0);
        
        WaitForPlayFabAndLoad();
    }

    private async void WaitForPlayFabAndLoad()
    {
        while (PlayFabAuthManager.Instance == null || !PlayFabAuthManager.Instance.IsAuthenticated)
        {
            await Task.Delay(100);
        }
        
        LoadUserData();
        CheckForFriendRequests();
    }

    private void SetupButtons()
    {
        profileButton?.onClick.AddListener(OnProfileClicked);
        playButton?.onClick.AddListener(OnPlayClicked);
        
        dailyFreebiesButton?.onClick.AddListener(OnDailyFreebiesClicked);
        coinsBundleButton?.onClick.AddListener(OnCoinsBundleClicked);
        shopButton?.onClick.AddListener(OnShopClicked);
        
        settingsButton?.onClick.AddListener(OnSettingsClicked);
        socialCircleButton?.onClick.AddListener(OnSocialCircleClicked);
        dailyTasksButton?.onClick.AddListener(OnDailyTasksClicked);
        
        homeButton?.onClick.AddListener(OnHomeClicked);
        leaderboardButton?.onClick.AddListener(OnLeaderboardClicked);
        howToButton?.onClick.AddListener(OnHowToClicked);
    }

    private async void LoadUserData()
    {
        if (PlayFabAuthManager.Instance == null || !PlayFabAuthManager.Instance.IsAuthenticated)
        {
            UpdateUI();
            return;
        }

        try
        {
            await PlayFabDataManager.Instance.InitializePlayerData();
            
            var stats = PlayFabDataManager.Instance.GetCurrentStats();
            
            if (stats != null)
            {
                currentLevel = stats.level;
                currentXP = stats.currentXP;
                maxXP = stats.xpForNextLevel;
            }
            
            currentCoins = PlayFabDataManager.Instance.GetCurrentCoins();
            currentEnergy = PlayFabDataManager.Instance.GetCurrentEnergy();

            UpdateUI();
            
            SubscribeToDataChanges();
            SubscribeToXPManager();
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"Could not load user data: {e.Message}");
            UpdateUI();
        }
    }
    
    private void SubscribeToXPManager()
    {
        if (XPManager.Instance != null)
        {
            XPManager.Instance.OnRankUpdated += HandleRankUpdated;
            UpdateXPDisplay();
        }
    }
    
    private void LoadBadgeDatabase()
    {
        badgeDatabase = Resources.Load<RankBadgeDatabase>("RankBadgeDatabase");
        if (badgeDatabase == null)
        {
            Debug.LogError("<color=red>❌ RankBadgeDatabase not found in Resources folder! Please create it at /Assets/Resources/RankBadgeDatabase.asset</color>");
        }
        else
        {
            Debug.Log("<color=green>✓ RankBadgeDatabase loaded successfully</color>");
        }
    }
    
    private void EnsureXPManagerExists()
    {
        if (XPManager.Instance == null)
        {
            Debug.LogWarning("<color=yellow>⚠️ XPManager not found - creating it now (Bootstrap was skipped)</color>");
            GameObject xpManagerObj = new GameObject("XPManager");
            xpManagerObj.AddComponent<XPManager>();
        }
    }
    
    private void HandleRankUpdated(RankInfo rank)
    {
        UpdateXPDisplay();
    }
    
    private void UpdateXPDisplay()
    {
        if (XPManager.Instance != null)
        {
            RankInfo rank = XPManager.Instance.GetCurrentRank();
            if (rank != null)
            {
                if (levelText != null)
                {
                    levelText.text = $"{rank.tier}\n{rank.rank}";
                }
                
                if (xpBarFill != null)
                {
                    xpBarFill.fillAmount = rank.progress;
                }
                
                if (rankBadgeImage != null && badgeDatabase != null)
                {
                    Sprite badgeSprite = badgeDatabase.GetBadgeForRank(rank);
                    if (badgeSprite != null)
                    {
                        rankBadgeImage.sprite = badgeSprite;
                    }
                }
            }
        }
    }
    
    private void SubscribeToDataChanges()
    {
        if (PlayFabDataManager.Instance != null)
        {
            PlayFabDataManager.Instance.OnStatsUpdated += HandleStatsUpdated;
            PlayFabDataManager.Instance.OnCoinsUpdated += HandleCoinsUpdated;
            PlayFabDataManager.Instance.OnEnergyUpdated += HandleEnergyUpdated;
        }
    }
    
    private void HandleStatsUpdated(PlayerStats stats)
    {
        currentLevel = stats.level;
        currentXP = stats.currentXP;
        maxXP = stats.xpForNextLevel;
        UpdateUI();
    }
    
    private void HandleCoinsUpdated(int coins)
    {
        currentCoins = coins;
        UpdateUI();
    }
    
    private void HandleEnergyUpdated(int energy)
    {
        currentEnergy = energy;
        UpdateUI();
    }

    private void UpdateUI()
    {
        if (energyText != null)
            energyText.text = currentEnergy.ToString();

        if (energyBarFill != null)
            energyBarFill.fillAmount = (float)currentEnergy / maxEnergy;

        UpdateXPDisplay();

        if (coinsText != null)
            coinsText.text = currentCoins.ToString("#,0");
    }

    private async void CheckForFriendRequests()
    {
        if (PlayFabAuthManager.Instance == null || !PlayFabAuthManager.Instance.IsAuthenticated)
        {
            return;
        }

        if (PlayFabFriendsManager.Instance == null)
        {
            return;
        }

        await Task.Delay(1000);

        try
        {
            PlayFabFriendsManager.Instance.LoadFriendsList();
            
            ShowSocialNotification(false);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"Could not check friend requests: {e.Message}");
        }
    }

    private void ShowSocialNotification(bool show)
    {
        if (socialNotificationBadge != null)
        {
            socialNotificationBadge.SetActive(show);
        }
    }

    private void SetActiveNavigationButton(int index)
    {
        if (homeSelectedBackground != null)
            homeSelectedBackground.SetActive(index == 0);
        
        if (leaderboardSelectedBackground != null)
            leaderboardSelectedBackground.SetActive(index == 1);
        
        if (howToSelectedBackground != null)
            howToSelectedBackground.SetActive(index == 2);
    }

    private void OnProfileClicked()
    {
        Debug.Log("Opening Profile...");
        LoadScene(profileSceneName);
    }

    private void OnPlayClicked()
    {
        Debug.Log("Opening Play Screen...");
        LoadScene(playSceneName);
    }

    private void OnDailyFreebiesClicked()
    {
        Debug.Log("Daily Freebies - Coming Soon!");
    }

    private void OnCoinsBundleClicked()
    {
        Debug.Log("Coins Bundle - Coming Soon!");
    }

    private void OnShopClicked()
    {
        Debug.Log("Shop - Coming Soon!");
    }

    private void OnSettingsClicked()
    {
        Debug.Log("Settings - Coming Soon!");
    }

    private void OnSocialCircleClicked()
    {
        Debug.Log("Opening Social Circle...");
        ShowSocialNotification(false);
        LoadScene(socialSceneName);
    }

    private void OnDailyTasksClicked()
    {
        LoadScene(tasksSceneName);
    }

    private void OnHomeClicked()
    {
        SetActiveNavigationButton(0);
        Debug.Log("Already on Home screen");
    }

    private void OnLeaderboardClicked()
    {
        SetActiveNavigationButton(1);
        LoadScene(leaderboardSceneName);
    }

    private void OnHowToClicked()
    {
        SetActiveNavigationButton(2);
        Debug.Log("How To Play - Coming Soon!");
    }

    private void LoadScene(string sceneName)
    {
        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.LoadScene(sceneName);
        }
        else
        {
            SceneManager.LoadScene(sceneName);
        }
    }

    public void UpdateEnergy(int amount)
    {
        currentEnergy = Mathf.Clamp(currentEnergy + amount, 0, maxEnergy);
        UpdateUI();
    }

    public void UpdateCoins(int amount)
    {
        currentCoins += amount;
        UpdateUI();
    }

    public void UpdateXP(float amount)
    {
        currentXP += amount;
        
        while (currentXP >= maxXP && currentLevel < 99)
        {
            currentXP -= maxXP;
            currentLevel++;
            maxXP = currentLevel * 100f;
        }
        
        UpdateUI();
    }
    
    private void OnDestroy()
    {
        if (PlayFabDataManager.Instance != null)
        {
            PlayFabDataManager.Instance.OnStatsUpdated -= HandleStatsUpdated;
            PlayFabDataManager.Instance.OnCoinsUpdated -= HandleCoinsUpdated;
            PlayFabDataManager.Instance.OnEnergyUpdated -= HandleEnergyUpdated;
        }
    }
}
