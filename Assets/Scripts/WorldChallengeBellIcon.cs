using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class WorldChallengeBellIcon : MonoBehaviour
{
    public static WorldChallengeBellIcon Instance { get; private set; }
    
    [Header("UI References")]
    [SerializeField] private GameObject bellContainer;
    [SerializeField] private Button bellButton;
    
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
        
        bellButton?.onClick.AddListener(OnBellClicked);
        
        HideBell();
        
        Debug.Log("<color=cyan>✓ WorldChallengeBellIcon Instance initialized (WORLD 2-PLAYER ONLY)</color>");
    }
    
    private void Start()
    {
        if (PhotonWorldChallengeManager.Instance != null)
        {
            PhotonWorldChallengeManager.Instance.OnWorldChallengeReceived += OnChallengeReceived;
            Debug.Log("<color=lime>✓ WorldChallengeBellIcon subscribed to PhotonWorldChallengeManager.OnWorldChallengeReceived</color>");
        }
        else
        {
            Debug.LogWarning("PhotonWorldChallengeManager.Instance is NULL at Start. Will try again later.");
        }
    }
    
    private void OnChallengeReceived(WorldChallenge challenge)
    {
        if (challenge == null || string.IsNullOrEmpty(challenge.challengeId))
        {
            Debug.LogWarning("Invalid challenge received");
            return;
        }
        
        if (challenge.playerCount != 2)
        {
            Debug.Log($"<color=yellow>🔔 Ignoring {challenge.playerCount}-player challenge. Bell only shows for 2-player matches.</color>");
            return;
        }
        
        currentChallenge = challenge;
        
        Debug.Log($"<color=lime>🔔 WORLD 2-PLAYER MATCH: Bell notification shown for challenge from {challenge.challengerUsername}</color>");
        
        ShowBell();
    }
    
    public void RemoveChallenge(string challengeId)
    {
        if (currentChallenge != null && currentChallenge.challengeId == challengeId)
        {
            Debug.Log($"<color=yellow>🔔 WORLD MATCH: Bell notification removed for challenge {challengeId}</color>");
            HideBell();
            currentChallenge = null;
        }
    }
    
    private void ShowBell()
    {
        if (bellContainer != null)
        {
            bellContainer.SetActive(true);
            WordiologyCanvas.Lift(bellContainer);
        }
    }
    
    private void HideBell()
    {
        if (bellContainer != null)
        {
            bellContainer.SetActive(false);
        }
        currentChallenge = null;
    }
    
    private void OnBellClicked()
    {
        if (currentChallenge == null)
        {
            Debug.LogWarning("No pending challenge to show");
            return;
        }
        
        if (WorldChallengeNotificationUI.Instance != null)
        {
            WorldChallengeNotificationUI.Instance.ShowChallenge(currentChallenge);
            Debug.Log($"<color=lime>🔔 WORLD MATCH: Bell clicked, showing challenge from {currentChallenge.challengerUsername}</color>");
        }
        else
        {
            Debug.LogError("WorldChallengeNotificationUI.Instance is NULL!");
        }
    }
    
    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
        
        if (PhotonWorldChallengeManager.Instance != null)
        {
            PhotonWorldChallengeManager.Instance.OnWorldChallengeReceived -= OnChallengeReceived;
        }
    }
}
