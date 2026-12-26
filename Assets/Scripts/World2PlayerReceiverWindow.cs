using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Photon.Pun;
using Photon.Realtime;

public class World2PlayerReceiverWindow : MonoBehaviourPunCallbacks
{
    public static World2PlayerReceiverWindow Instance { get; private set; }
    
    [Header("UI References")]
    [SerializeField] private GameObject windowPanel;
    [SerializeField] private TextMeshProUGUI statusText;
    
    [Header("Acceptor Profile")]
    [SerializeField] private AvatarDisplay acceptorAvatarDisplay;
    [SerializeField] private TextMeshProUGUI acceptorUsernameText;
    [SerializeField] private TextMeshProUGUI acceptorRankText;
    
    [Header("Challenger Profile")]
    [SerializeField] private AvatarDisplay challengerAvatarDisplay;
    [SerializeField] private TextMeshProUGUI challengerUsernameText;
    [SerializeField] private TextMeshProUGUI challengerRankText;
    
    private WorldChallenge currentChallenge;
    private bool isWaitingForSync = true;
    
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
        
        if (windowPanel != null)
        {
            windowPanel.SetActive(false);
        }
        
        Debug.Log("<color=cyan>✓ World2PlayerReceiverWindow Instance initialized (WORLD 2-PLAYER ONLY)</color>");
    }
    
    public void ShowMatchReady(WorldChallenge challenge)
    {
        if (challenge.playerCount != 2)
        {
            Debug.Log($"<color=yellow>Ignoring {challenge.playerCount}-player challenge. Match ready window only for 2-player.</color>");
            return;
        }
        
        currentChallenge = challenge;
        isWaitingForSync = true;
        
        if (acceptorUsernameText != null)
        {
            acceptorUsernameText.text = PlayFabAuthManager.Instance.Username;
        }
        
        if (acceptorRankText != null)
        {
            var myStats = PlayFabDataManager.Instance.GetCurrentStats();
            if (myStats != null)
            {
                acceptorRankText.text = $"{myStats.rank} {myStats.rankTier}";
            }
        }
        
        if (acceptorAvatarDisplay != null)
        {
            acceptorAvatarDisplay.LoadPlayerAvatar();
        }
        
        if (challengerUsernameText != null)
        {
            challengerUsernameText.text = challenge.challengerUsername;
        }
        
        if (challengerRankText != null)
        {
            challengerRankText.text = $"{challenge.challengerRank} {challenge.challengerRankTier}";
        }
        
        if (challengerAvatarDisplay != null && !string.IsNullOrEmpty(challenge.challengerId))
        {
            challengerAvatarDisplay.LoadAvatarFromPlayFabId(challenge.challengerId);
        }
        
        if (statusText != null)
        {
            statusText.text = "Match is about to start";
        }
        
        if (windowPanel != null)
        {
            windowPanel.SetActive(true);
        }
        
        Debug.Log($"<color=lime>✓ WORLD ACCEPTOR: Match ready window shown for challenge {challenge.challengeId}</color>");
        
        StartCoroutine(WaitForMatchStart());
    }
    
    private IEnumerator WaitForMatchStart()
    {
        float timeout = 10f;
        float elapsed = 0f;
        
        while (isWaitingForSync && elapsed < timeout)
        {
            if (PhotonNetwork.CurrentRoom != null && PhotonNetwork.CurrentRoom.CustomProperties.ContainsKey("MatchStartTime"))
            {
                double matchStartTime = (double)PhotonNetwork.CurrentRoom.CustomProperties["MatchStartTime"];
                double currentTime = PhotonNetwork.Time;
                float delay = (float)(matchStartTime - currentTime);
                
                if (delay > 0)
                {
                    Debug.Log($"<color=cyan>⏱️ WORLD ACCEPTOR: Waiting {delay:F2}s for match start</color>");
                    yield return new WaitForSeconds(delay);
                }
                
                isWaitingForSync = false;
                break;
            }
            
            yield return new WaitForSeconds(0.1f);
            elapsed += 0.1f;
        }
        
        if (elapsed >= timeout)
        {
            Debug.LogWarning("⚠️ WORLD ACCEPTOR: Timeout waiting for MatchStartTime, proceeding anyway");
            yield return new WaitForSeconds(2f);
        }
        
        HideWindow();
        
        Debug.Log("<color=lime>✓ WORLD ACCEPTOR: Loading Loading Screen scene...</color>");
        UnityEngine.SceneManagement.SceneManager.LoadScene("Loading Screen");
    }
    
    public override void OnRoomPropertiesUpdate(ExitGames.Client.Photon.Hashtable propertiesThatChanged)
    {
        base.OnRoomPropertiesUpdate(propertiesThatChanged);
        
        if (propertiesThatChanged.ContainsKey("MatchStartTime"))
        {
            Debug.Log("<color=cyan>🔔 WORLD ACCEPTOR: MatchStartTime property received</color>");
        }
    }
    
    public void HideWindow()
    {
        currentChallenge = null;
        isWaitingForSync = false;
        
        if (windowPanel != null)
        {
            windowPanel.SetActive(false);
        }
        
        Debug.Log("<color=yellow>WORLD ACCEPTOR: Match ready window hidden</color>");
    }
    
    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
