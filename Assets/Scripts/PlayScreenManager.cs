using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections.Generic;
using Photon.Pun;


public class PlayScreenManager : MonoBehaviour
{
    [Header("Scene Names")]
    [SerializeField] private string loadingSceneName = "Loading Screen";

    [Header("Header UI")]
    [SerializeField] private Button backButton;
    [SerializeField] private TextMeshProUGUI energyText;
    [SerializeField] private TextMeshProUGUI[] powerupQuantityTexts;

    [Header("Difficulty Buttons")]
    [SerializeField] private Button easyButton;
    [SerializeField] private Button mediumButton;
    [SerializeField] private Button hardButton;
    [SerializeField] private GameObject easyOutline;
    [SerializeField] private GameObject mediumOutline;
    [SerializeField] private GameObject hardOutline;

    [Header("Player Count Buttons")]
    [SerializeField] private Button twoPlayersButton;
    [SerializeField] private Button fourPlayersButton;
    [SerializeField] private GameObject twoPlayersOutline;
    [SerializeField] private GameObject fourPlayersOutline;

    [Header("VS Buttons")]
    [SerializeField] private Button aiButton;
    [SerializeField] private Button friendButton;
    [SerializeField] private Button worldButton;
    [SerializeField] private GameObject aiOutline;
    [SerializeField] private GameObject friendOutline;
    [SerializeField] private GameObject worldOutline;

    [Header("Main Buttons")]
    [SerializeField] private Button startButton;
    [SerializeField] private TMP_Text startLabel;

    [Header("Popups")]
    [SerializeField] private GameObject friendListPopup;
    [SerializeField] private FriendListPopupManager friendListPopupManager;

    [Header("Energy Settings")]
    [SerializeField] private int energyCostPerGame = 10;

    [Header("Bottom Navigation Buttons")]
    [SerializeField] private Button homeButton;
    [SerializeField] private Button leaderboardButton;
    [SerializeField] private Button howToButton;

    [Header("Navigation Selected States")]
    [SerializeField] private GameObject homeSelectedBackground;
    [SerializeField] private GameObject leaderboardSelectedBackground;
    [SerializeField] private GameObject howToSelectedBackground;


    private GameDifficulty selectedDifficulty = GameDifficulty.Easy;
    private int selectedPlayerCount = 2;
    private OpponentType selectedOpponent = OpponentType.AI;
    private bool bestOfThree;
    private RectTransform formatSelector;
    private Button singleRoundButton;
    private Button bestOfThreeButton;
    private VerticalLayoutGroup playLayout;
    private float playLayoutSpacing;
    private int currentEnergy = 100;
    private WordiologyMatchSetup presentation;

    private void Start()
    {
        Debug.Log($"<color=cyan>🎮 PlayScreenManager.Start() - Photon Status: Connected={PhotonNetwork.IsConnected}, InRoom={PhotonNetwork.InRoom}, CurrentRoom={PhotonNetwork.CurrentRoom?.Name ?? "null"}</color>");
        
        SetupButtons();
        CreateMatchFormatSelector();
        presentation = new WordiologyMatchSetup(transform, OnBackClicked, SelectOpponent, SelectDifficulty,
            SelectPlayerCount, SelectMatchFormat, OnStartClicked);
        SetDefaultSelections();
        SetActiveNavigationButton(-1);
        LoadUserData();
    }

    private void SetupButtons()
    {
        backButton?.onClick.AddListener(OnBackClicked);
        
        easyButton?.onClick.AddListener(() => SelectDifficulty(GameDifficulty.Easy));
        mediumButton?.onClick.AddListener(() => SelectDifficulty(GameDifficulty.Medium));
        hardButton?.onClick.AddListener(() => SelectDifficulty(GameDifficulty.Hard));
        
        twoPlayersButton?.onClick.AddListener(() => SelectPlayerCount(2));
        fourPlayersButton?.onClick.AddListener(() => SelectPlayerCount(4));
        
        aiButton?.onClick.AddListener(() => SelectOpponent(OpponentType.AI));
        friendButton?.onClick.AddListener(() => SelectOpponent(OpponentType.Friend));
        worldButton?.onClick.AddListener(() => SelectOpponent(OpponentType.World));
        
        startButton?.onClick.AddListener(OnStartClicked);

        homeButton?.onClick.AddListener(OnHomeClicked);
        leaderboardButton?.onClick.AddListener(OnLeaderboardClicked);
        howToButton?.onClick.AddListener(OnHowToClicked);
    }

    private void SetDefaultSelections()
    {
        SelectDifficulty(GameDifficulty.Easy);
        SelectPlayerCount(2);
        SelectOpponent(OpponentType.World);
    }

    private void CreateMatchFormatSelector()
    {
        if (startButton == null) return;

        Transform parent = startButton.transform.parent;
        playLayout = parent.GetComponent<VerticalLayoutGroup>();
        if (playLayout != null) playLayoutSpacing = playLayout.spacing;

        formatSelector = MatchFormatUI.CreateRect(parent, "Match Format");
        formatSelector.SetSiblingIndex(startButton.transform.GetSiblingIndex());
        var layout = formatSelector.gameObject.AddComponent<LayoutElement>();
        layout.preferredHeight = 82;
        layout.preferredWidth = 720;

        singleRoundButton = MatchFormatUI.CreateButton(formatSelector, "Single Round", startLabel?.font, 33);
        bestOfThreeButton = MatchFormatUI.CreateButton(formatSelector, "Best of 3", startLabel?.font, 33);
        MatchFormatUI.Place((RectTransform)singleRoundButton.transform, new Vector2(348, 82), new Vector2(-182, 0));
        MatchFormatUI.Place((RectTransform)bestOfThreeButton.transform, new Vector2(348, 82), new Vector2(182, 0));
        singleRoundButton.onClick.AddListener(() => SelectMatchFormat(false));
        bestOfThreeButton.onClick.AddListener(() => SelectMatchFormat(true));
    }

    private void SelectMatchFormat(bool useBestOfThree)
    {
        bestOfThree = useBestOfThree;
        RefreshMatchFormatSelector();
    }

    private void RefreshMatchFormatSelector()
    {
        bool available = selectedPlayerCount == 2 && selectedOpponent != OpponentType.AI;
        if (!available) bestOfThree = false;
        RefreshPresentation();
        if (formatSelector == null) return;

        formatSelector.gameObject.SetActive(available);
        if (playLayout != null) playLayout.spacing = available ? Mathf.Min(playLayoutSpacing, 24) : playLayoutSpacing;
        singleRoundButton.image.color = bestOfThree ? MatchFormatUI.InactiveColor : MatchFormatUI.ActiveColor;
        bestOfThreeButton.image.color = bestOfThree ? MatchFormatUI.ActiveColor : MatchFormatUI.InactiveColor;
    }

    private void RefreshPresentation() =>
        presentation?.SetSelections(selectedOpponent, selectedDifficulty, selectedPlayerCount, bestOfThree);

    private async void LoadUserData()
    {
        if (PlayFabAuthManager.Instance == null || !PlayFabAuthManager.Instance.IsAuthenticated)
        {
            UpdateUI();
            return;
        }

        try
        {
            currentEnergy = PlayFabDataManager.Instance.GetCurrentEnergy();
            
            if (energyText != null)
            {
                energyText.text = currentEnergy.ToString();
            }

            if (powerupQuantityTexts.Length >= 3)
            {
                powerupQuantityTexts[0].text = "3";
                powerupQuantityTexts[1].text = "2";
                powerupQuantityTexts[2].text = "2";
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"Could not load user data: {e.Message}");
        }

        UpdateUI();
    }

    private void UpdateUI()
    {
        if (energyText != null && energyText.text == "")
        {
            energyText.text = "100";
            currentEnergy = 100;
        }
    }

    private void SelectDifficulty(GameDifficulty difficulty)
    {
        selectedDifficulty = difficulty;
        
        if (easyOutline != null) easyOutline.SetActive(difficulty == GameDifficulty.Easy);
        if (mediumOutline != null) mediumOutline.SetActive(difficulty == GameDifficulty.Medium);
        if (hardOutline != null) hardOutline.SetActive(difficulty == GameDifficulty.Hard);
        RefreshPresentation();
        
        Debug.Log($"Selected Difficulty: {difficulty}");
    }

    private void SelectPlayerCount(int count)
{
    selectedPlayerCount = count;
    
    if (twoPlayersOutline != null) twoPlayersOutline.SetActive(count == 2);
    if (fourPlayersOutline != null) fourPlayersOutline.SetActive(count == 4);
    RefreshMatchFormatSelector();
    
    // Update start button text based on player count and opponent type
    
    
    Debug.Log($"Selected Player Count: {count}");
}




    private void SelectOpponent(OpponentType opponent)
{
    selectedOpponent = opponent;
    
    if (aiOutline != null) aiOutline.SetActive(opponent == OpponentType.AI);
    if (friendOutline != null) friendOutline.SetActive(opponent == OpponentType.Friend);
    if (worldOutline != null) worldOutline.SetActive(opponent == OpponentType.World);
    RefreshMatchFormatSelector();
    
    if (startLabel != null)
    {
        startLabel.text = opponent == OpponentType.Friend ? "Invite Friends" :
            opponent == OpponentType.World ? "Find Match" : "Practice";
    }
    
    
    Debug.Log($"Selected Opponent: {opponent}");
}


    private async void OnStartClicked()
    {
        if (selectedOpponent != OpponentType.AI && !PhotonNetwork.IsConnectedAndReady)
        {
            if (startLabel != null) startLabel.text = "Online unavailable";
            presentation?.ShowStatus("Online unavailable");
            return;
        }

        if (currentEnergy < energyCostPerGame)
        {
            presentation?.ShowStatus("Low energy");
            Debug.LogWarning("Not enough energy to start game!");
            return;
        }

        Debug.Log($"Starting game: {selectedDifficulty}, {selectedPlayerCount} players, vs {selectedOpponent}");

        if (PlayFabAuthManager.Instance != null && PlayFabAuthManager.Instance.IsAuthenticated)
        {
            await DeductEnergy();
        }

        switch (selectedOpponent)
        {
            case OpponentType.AI:
                StartAIGame();
                break;
            
            case OpponentType.Friend:
                OpenFriendList();
                break;
            
            case OpponentType.World:
                StartWorldGame();
                break;
        }
    }

    private async System.Threading.Tasks.Task DeductEnergy()
    {
        try
        {
            bool success = await PlayFabDataManager.Instance.DeductEnergy(energyCostPerGame);
            
            if (success)
            {
                currentEnergy = PlayFabDataManager.Instance.GetCurrentEnergy();
                
                if (energyText != null)
                {
                    energyText.text = currentEnergy.ToString();
                }
                
                Debug.Log($"<color=yellow>⚡ {energyCostPerGame} energy deducted. Remaining: {currentEnergy}</color>");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to deduct energy: {e.Message}");
        }
    }

    private void StartAIGame()
    {
        Debug.Log("Starting AI game...");
        
        if (PhotonMatchManager.Instance != null)
        {
            PhotonMatchManager.Instance.CreateAIMatch(selectedDifficulty, selectedPlayerCount);
        }
        
        PlayerPrefs.SetString("GameMode", "AI");
        PlayerPrefs.SetString("Difficulty", selectedDifficulty.ToString());
        PlayerPrefs.SetInt("PlayerCount", selectedPlayerCount);
        PlayerPrefs.Save();
        
        Debug.Log($"<color=lime>✓ AI Match Setup: Difficulty={selectedDifficulty}, PlayerCount={selectedPlayerCount}</color>");
        
        LoadingScreenManager.LoadPractice(loadingSceneName);
    }

    private void OpenFriendList()
{
    Debug.Log($"<color=cyan>═══ OpenFriendList Called ═══</color>");
    Debug.Log($"<color=yellow>• selectedPlayerCount = {selectedPlayerCount}</color>");
    Debug.Log($"<color=yellow>• selectedDifficulty = {selectedDifficulty}</color>");
    
    if (FriendInviteLobbyManager.Instance != null)
    {
        Debug.Log($"<color=lime>✓ Opening Friend Invite Lobby ({selectedPlayerCount} players)</color>");
        FriendInviteLobbyManager.Instance.gameObject.SetActive(true);
        FriendInviteLobbyManager.Instance.ShowLobbyAsSender(selectedDifficulty, selectedPlayerCount, bestOfThree);
    }
    else
    {
        Debug.LogError("<color=red>✗ FriendInviteLobbyManager.Instance is NULL!</color>");
    }
}



    private void StartWorldGame()
{
    if (!PhotonNetwork.InRoom || PhotonNetwork.CurrentRoom.Name != "GLOBAL_LOBBY")
    {
        Debug.LogWarning("<color=yellow>Not in GLOBAL_LOBBY! Attempting to join...</color>");
        
        if (PhotonNetworkManager.Instance != null)
        {
            // Auto-join GLOBAL_LOBBY and retry after joining
            System.Action onJoinedGlobalLobby = null;
            onJoinedGlobalLobby = () =>
            {
                PhotonNetworkManager.Instance.OnRoomJoined -= onJoinedGlobalLobby;
                Debug.Log("<color=lime>✓ Joined GLOBAL_LOBBY, now broadcasting world challenge...</color>");
                StartWorldGame(); // Retry
            };
            
            PhotonNetworkManager.Instance.OnRoomJoined += onJoinedGlobalLobby;
            PhotonNetworkManager.Instance.JoinGlobalLobby();
        }
        else
        {
            Debug.LogError("<color=red>PhotonNetworkManager not found! Cannot join GLOBAL_LOBBY</color>");
        }
        return;
    }
    
    Debug.Log("<color=cyan>Broadcasting world challenge...</color>");
    
    if (PhotonWorldChallengeManager.Instance != null)
    {
        PhotonWorldChallengeManager.Instance.SendWorldChallenge(selectedDifficulty, selectedPlayerCount, bestOfThree);
        
        PlayerPrefs.SetString("GameMode", "World");
        PlayerPrefs.SetString("Difficulty", selectedDifficulty.ToString());
        PlayerPrefs.SetInt("PlayerCount", selectedPlayerCount);
        PlayerPrefs.Save();
    }
    else
    {
        Debug.LogError("<color=red>PhotonWorldChallengeManager not found!</color>");
    }
}





    private void OnBackClicked()
    {
        Debug.Log("Going back to Main Menu...");
        LoadScene("Main Menu");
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

    private void OnHomeClicked()
    {
        SetActiveNavigationButton(0);
        Debug.Log("Going back to Main Menu...");
        LoadScene("Main Menu");
    }

    private void OnLeaderboardClicked()
    {
        SetActiveNavigationButton(1);
        if (SceneTransitionManager.Instance != null)
            SceneTransitionManager.Instance.LoadScene("Leaderboard");
        else
            SceneManager.LoadScene("Leaderboard");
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

    public async void StartGameWithFriend(string friendPlayFabId)
    {
        Debug.Log($"Starting game with friend: {friendPlayFabId}");
        
        // DON'T deduct energy here - will be deducted when host starts match in lobby
        
        if (PhotonMatchManager.Instance != null)
        {
            PhotonMatchManager.Instance.CreateFriendMatch(friendPlayFabId, selectedDifficulty, selectedPlayerCount);
        }
        
        PlayerPrefs.SetString("GameMode", "Friend");
        PlayerPrefs.SetString("Difficulty", selectedDifficulty.ToString());
        PlayerPrefs.SetInt("PlayerCount", selectedPlayerCount);
        PlayerPrefs.SetString("OpponentId", friendPlayFabId);
        PlayerPrefs.Save();
        
        LoadScene(loadingSceneName);
    }

    private void OnEnable()
{
    if (PhotonWorldChallengeManager.Instance != null)
    {
        PhotonWorldChallengeManager.Instance.OnChallengeAccepted += OnWorldChallengeAccepted;
        PhotonWorldChallengeManager.Instance.OnChallengeFailed += OnWorldChallengeFailed;
    }
}

private void OnDisable()
{
    if (PhotonWorldChallengeManager.Instance != null)
    {
        PhotonWorldChallengeManager.Instance.OnChallengeAccepted -= OnWorldChallengeAccepted;
        PhotonWorldChallengeManager.Instance.OnChallengeFailed -= OnWorldChallengeFailed;
    }
}

private void OnWorldChallengeAccepted(WorldChallenge challenge)
{
    Debug.Log($"<color=lime>✓✓✓ Challenge accepted by {challenge.acceptedBy}! PhotonWorldChallengeManager is handling room creation...</color>");
    
    PlayerPrefs.SetString("OpponentId", challenge.acceptedBy);
    PlayerPrefs.SetString("MatchId", challenge.matchId);
    PlayerPrefs.Save();
    
    Debug.Log("<color=yellow>⏳ PhotonWorldChallengeManager will load Loading Screen after creating room...</color>");
}

private void OnWorldChallengeFailed(string errorMessage)
{
    Debug.LogError($"<color=red>World challenge failed: {errorMessage}</color>");
}

}
