using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Photon.Pun;

public class World2PlayerSenderWindow : MonoBehaviour
{
    public static World2PlayerSenderWindow Instance { get; private set; }
    
    [Header("UI References")]
    [SerializeField] private GameObject windowPanel;
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private Button closeButton;
    
    [Header("Challenger Profile")]
    [SerializeField] private AvatarDisplay challengerAvatarDisplay;
    [SerializeField] private TextMeshProUGUI challengerUsernameText;
    [SerializeField] private TextMeshProUGUI challengerRankText;
    
    [Header("Acceptor Profile")]
    [SerializeField] private GameObject acceptorProfileSection;
    [SerializeField] private AvatarDisplay acceptorAvatarDisplay;
    [SerializeField] private TextMeshProUGUI acceptorUsernameText;
    [SerializeField] private TextMeshProUGUI acceptorRankText;
    
    private WorldChallenge currentChallenge;
    private bool isWaitingForAcceptor = true;
    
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
        
        closeButton?.onClick.AddListener(OnCloseClicked);
        
        if (windowPanel != null)
        {
            windowPanel.SetActive(false);
        }
        
        Debug.Log("<color=cyan>✓ World2PlayerSenderWindow Instance initialized (WORLD 2-PLAYER ONLY)</color>");
    }
    
    public void ShowWaitingForAcceptor(WorldChallenge challenge)
    {
        if (challenge.playerCount != 2)
        {
            Debug.Log($"<color=yellow>Ignoring {challenge.playerCount}-player challenge. Waiting window only for 2-player.</color>");
            return;
        }
        
        currentChallenge = challenge;
        isWaitingForAcceptor = true;
        
        if (challengerUsernameText != null)
        {
            challengerUsernameText.text = PlayFabAuthManager.Instance.Username;
        }
        
        if (challengerRankText != null)
        {
            var myStats = PlayFabDataManager.Instance.GetCurrentStats();
            if (myStats != null)
            {
                challengerRankText.text = $"{myStats.rank} {myStats.rankTier}";
            }
        }
        
        if (challengerAvatarDisplay != null)
        {
            challengerAvatarDisplay.LoadPlayerAvatar();
        }
        
        if (acceptorProfileSection != null)
        {
            acceptorProfileSection.SetActive(false);
        }
        
        if (statusText != null)
        {
            statusText.text = "Waiting for player to join";
        }
        
        if (closeButton != null)
        {
            closeButton.gameObject.SetActive(true);
        }
        
        if (windowPanel != null)
        {
            windowPanel.SetActive(true);
        }
        
        Debug.Log($"<color=lime>✓ WORLD CHALLENGER: Waiting window shown for challenge {challenge.challengeId}</color>");
    }
    
    public void OnAcceptorAccepted(WorldChallenge challenge)
    {
        if (currentChallenge == null || currentChallenge.challengeId != challenge.challengeId)
        {
            Debug.LogWarning("Acceptor accepted, but challenge ID mismatch");
            return;
        }
        
        isWaitingForAcceptor = false;
        
        if (acceptorUsernameText != null)
        {
            acceptorUsernameText.text = "Opponent";
        }
        
        if (acceptorRankText != null)
        {
            acceptorRankText.text = "";
        }
        
        if (acceptorAvatarDisplay != null && !string.IsNullOrEmpty(challenge.acceptedBy))
        {
            acceptorAvatarDisplay.LoadAvatarFromPlayFabId(challenge.acceptedBy);
        }
        
        if (acceptorProfileSection != null)
        {
            acceptorProfileSection.SetActive(true);
        }
        
        if (statusText != null)
        {
            statusText.text = "Player joined the match, Match is about to start";
        }
        
        if (closeButton != null)
        {
            closeButton.gameObject.SetActive(false);
        }
        
        Debug.Log($"<color=lime>✓ WORLD CHALLENGER: Acceptor joined, showing both profiles</color>");
        
        StartCoroutine(WaitAndStartMatch());
    }
    
    private IEnumerator WaitAndStartMatch()
    {
        Debug.Log($"<color=cyan>⏳ WORLD CHALLENGER: Waiting to join match room...</color>");
        
        // Wait for challenger to be in the match room (not GLOBAL_LOBBY)
        float timeout = 10f;
        float elapsed = 0f;
        while (elapsed < timeout)
        {
            if (PhotonNetwork.InRoom && 
                PhotonNetwork.CurrentRoom != null && 
                PhotonNetwork.CurrentRoom.Name != "GLOBAL_LOBBY" &&
                PhotonNetwork.IsMasterClient)
            {
                Debug.Log($"<color=lime>✓ WORLD CHALLENGER: Now in match room {PhotonNetwork.CurrentRoom.Name}, setting MatchStartTime...</color>");
                break;
            }
            
            yield return new WaitForSeconds(0.2f);
            elapsed += 0.2f;
        }
        
        if (elapsed >= timeout)
        {
            Debug.LogError($"<color=red>❌ WORLD CHALLENGER: Timeout waiting to join match room!</color>");
            HideWindow();
            yield break;
        }
        
        // Now set the match start time
        double matchStartTime = PhotonNetwork.Time + 2.0;
        
        ExitGames.Client.Photon.Hashtable props = new ExitGames.Client.Photon.Hashtable
        {
            { "MatchStartTime", matchStartTime }
        };
        
        PhotonNetwork.CurrentRoom.SetCustomProperties(props);
        
        Debug.Log($"<color=cyan>⏱️ WORLD CHALLENGER: Set MatchStartTime = {matchStartTime}</color>");
        
        yield return new WaitForSeconds(2f);
        
        HideWindow();
        
        Debug.Log("<color=lime>✓ WORLD CHALLENGER: Loading Loading Screen scene...</color>");
        UnityEngine.SceneManagement.SceneManager.LoadScene("Loading Screen");
    }
    
    private void OnCloseClicked()
    {
        if (!isWaitingForAcceptor)
        {
            Debug.LogWarning("Cannot close - acceptor already joined");
            return;
        }
        
        if (currentChallenge == null)
        {
            Debug.LogWarning("Cannot close - no active challenge");
            return;
        }
        
        Debug.Log($"<color=yellow>🚫 WORLD CHALLENGER: Cancelling challenge {currentChallenge.challengeId}</color>");
        
        if (PhotonWorldChallengeManager.Instance != null)
        {
            PhotonWorldChallengeManager.Instance.CancelChallenge(currentChallenge);
        }
        
        HideWindow();
    }
    
    public void HideWindow()
    {
        currentChallenge = null;
        isWaitingForAcceptor = true;
        
        if (windowPanel != null)
        {
            windowPanel.SetActive(false);
        }
        
        Debug.Log("<color=yellow>WORLD CHALLENGER: Waiting window hidden</color>");
    }
    
    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
