using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class WorldChallengeNotificationUI : MonoBehaviour
{
    public static WorldChallengeNotificationUI Instance { get; private set; }
    
    [Header("Notification Panel")]
    [SerializeField] private GameObject notificationPanel;
    [SerializeField] private Image challengerAvatarImage;
    [SerializeField] private TextMeshProUGUI challengerUsernameText;
    [SerializeField] private TextMeshProUGUI challengerRankText;
    [SerializeField] private TextMeshProUGUI messageText;
    [SerializeField] private Button acceptButton;
    [SerializeField] private Button rejectButton;
    
    private WorldChallenge currentChallenge;
    
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
        
        if (notificationPanel != null)
        {
            notificationPanel.SetActive(false);
        }
        
        acceptButton?.onClick.AddListener(OnAcceptClicked);
        rejectButton?.onClick.AddListener(OnRejectClicked);
    }
    
    private void Start()
    {
        Debug.Log("<color=cyan>✓ WorldChallengeNotificationUI initialized (bell-triggered mode)</color>");
    }
    
    public void ShowChallenge(WorldChallenge challenge)
    {
        if (IsInGameScene())
        {
            Debug.Log("In game, ignoring challenge notification");
            return;
        }
        
        currentChallenge = challenge;
        
        if (challengerUsernameText != null)
        {
            challengerUsernameText.text = challenge.challengerUsername;
        }
        
        if (challengerRankText != null)
        {
            challengerRankText.text = $"{challenge.challengerRank} {challenge.challengerRankTier}";
        }
        
        if (messageText != null)
        {
            messageText.text = challenge.bestOfThree
                ? $"Challenges you to Best of 3 • {challenge.difficulty}"
                : $"Challenges you to a {challenge.difficulty} mode duel!";
        }
        
        if (notificationPanel != null)
        {
            notificationPanel.SetActive(true);
            WordiologyCanvas.Lift(notificationPanel);
        }
        
        Debug.Log($"<color=lime>🌍 Showing challenge from {challenge.challengerUsername}</color>");
    }
    
    public void HideNotification()
    {
        if (currentChallenge != null && WorldChallengeBellIcon.Instance != null)
        {
            WorldChallengeBellIcon.Instance.RemoveChallenge(currentChallenge.challengeId);
        }
        
        currentChallenge = null;
        
        if (notificationPanel != null)
        {
            notificationPanel.SetActive(false);
        }
    }
    
    private void OnMyChallengeAccepted(WorldChallenge challenge)
    {
        Debug.Log($"<color=lime>🎮 Your challenge was accepted!</color>");
        
        PlayerPrefs.SetString("GameMode", "World");
        PlayerPrefs.SetString("Difficulty", challenge.difficulty);
        PlayerPrefs.SetInt("PlayerCount", challenge.playerCount);
        PlayerPrefs.SetString("OpponentId", challenge.acceptedBy);
        PlayerPrefs.SetString("MatchId", challenge.matchId);
        PlayerPrefs.Save();
        
        Debug.Log("<color=yellow>⏳ PhotonWorldChallengeManager will load Loading Screen after creating room...</color>");
    }
    
    private void OnAcceptClicked()
    {
        if (currentChallenge == null)
        {
            Debug.LogError("<color=red>No challenge to accept!</color>");
            return;
        }

        Debug.Log($"<color=lime>✓ Accepting challenge from {currentChallenge.challengerUsername}</color>");

        if (PhotonWorldChallengeManager.Instance != null)
        {
            PhotonWorldChallengeManager.Instance.AcceptWorldChallenge(currentChallenge);
        }

        HideNotification();
        
        Debug.Log("<color=yellow>⏳ PhotonWorldChallengeManager will load Loading Screen after joining room...</color>");
    }
    
    private void OnRejectClicked()
    {
        if (currentChallenge == null) return;
        
        Debug.Log($"<color=yellow>Rejecting challenge from {currentChallenge.challengerUsername}</color>");
        
        if (PhotonWorldChallengeManager.Instance != null)
        {
            PhotonWorldChallengeManager.Instance.RejectChallenge(currentChallenge);
        }
        
        HideNotification();
    }
    
    private bool IsInGameScene()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        return sceneName == "Game Screen" || sceneName == "Game Screen 1vs1";
    }
    
    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void HideNotificationIfMatches(string challengeId)
    {
        if (currentChallenge != null && currentChallenge.challengeId == challengeId)
        {
            Debug.Log($"<color=yellow>Hiding notification - challenge {challengeId} was accepted by someone else</color>");
            HideNotification();
        }
    }
}
