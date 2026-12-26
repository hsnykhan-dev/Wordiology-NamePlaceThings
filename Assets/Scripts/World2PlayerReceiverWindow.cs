using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class World2PlayerReceiverWindow : MonoBehaviour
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
            WordiologyCanvas.Lift(windowPanel);
        }
        
        Debug.Log($"<color=lime>✓ WORLD ACCEPTOR: Match ready window shown for challenge {challenge.challengeId}</color>");
    }

    public void HideWindow()
    {
        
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
