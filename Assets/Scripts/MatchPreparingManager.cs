using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using Photon.Pun;
using Photon.Realtime;
using System.Linq;
using Hashtable = ExitGames.Client.Photon.Hashtable;

[System.Obsolete("This class is deprecated. Use PhotonMatchStateController with MatchPreparingUI instead.")]
public class MatchPreparingManager : MonoBehaviourPunCallbacks
{
    public static MatchPreparingManager Instance { get; private set; }
    
    [Header("UI References")]
    [SerializeField] private GameObject preparingPanel;
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private TextMeshProUGUI subStatusText;
    
    [Header("Settings")]
    [SerializeField] private float maxWaitTime = 10f;
    [SerializeField] private string loadingSceneName = "Loading Screen";
    
    private bool gameDataReady = false;
    
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas != null && canvas.transform.parent == null)
            {
                DontDestroyOnLoad(canvas.gameObject);
                Debug.Log("<color=cyan>✓ MatchPreparingManager Canvas set to DontDestroyOnLoad</color>");
            }
            else if (transform.parent == null)
            {
                DontDestroyOnLoad(gameObject);
                Debug.Log("<color=cyan>✓ MatchPreparingManager set to DontDestroyOnLoad</color>");
            }
            else
            {
                Debug.LogWarning("<color=yellow>⚠ MatchPreparingPanel should be on a root Canvas for DontDestroyOnLoad to work!</color>");
            }
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
        }
    }
    
    private void Start()
    {
        if (preparingPanel != null)
        {
            preparingPanel.SetActive(false);
        }
    }
    
    public void ShowAndPrepareMatch()
    {
        if (preparingPanel != null)
        {
            preparingPanel.SetActive(true);
        }
        
        gameDataReady = false;
        
        bool isSender = PhotonNetwork.IsMasterClient;
        
        if (isSender)
        {
            if (statusText != null)
                statusText.text = "Opponent accepted your challenge";
            
            if (subStatusText != null)
                subStatusText.text = "Preparing the match...";
            
            Debug.Log("<color=cyan>🎮 SENDER (Master): Generating game data...</color>");
            GenerateGameData();
        }
        else
        {
            if (statusText != null)
                statusText.text = "Joining match...";
            
            if (subStatusText != null)
                subStatusText.text = "Setting up game rules...";
            
            Debug.Log("<color=cyan>⏳ RECEIVER: Waiting for game data...</color>");
        }
        
        StartCoroutine(WaitForGameDataReady());
    }
    
    private void GenerateGameData()
    {
        string difficulty = PlayerPrefs.GetString("Difficulty", "Easy");
        
        var selectedCategories = GenerateCategories(difficulty);
        char selectedLetter = AlphabetManager.SelectPlayableLetter(selectedCategories);
        
        string categoriesStr = string.Join(",", selectedCategories.Select(c => c.ToString()));
        
        Hashtable gameData = new Hashtable
        {
            { PhotonMatchManager.StopCallerKey, 0 },
            { "Letter", selectedLetter.ToString() },
            { "Categories", categoriesStr },
            { "Difficulty", difficulty },
            { "GameDataReady", true }
        };
        
        PhotonNetwork.CurrentRoom.SetCustomProperties(gameData);
        
        Debug.Log($"<color=lime>✓ Game data synced: Letter={selectedLetter}, Categories={selectedCategories.Count}</color>");
        gameDataReady = true;
    }
    
    public override void OnRoomPropertiesUpdate(Hashtable propertiesThatChanged)
    {
        if (propertiesThatChanged.ContainsKey("GameDataReady"))
        {
            bool ready = (bool)propertiesThatChanged["GameDataReady"];
            
            if (ready)
            {
                Debug.Log("<color=lime>✓ RECEIVER: Game data received!</color>");
                gameDataReady = true;
            }
        }
    }
    
    private IEnumerator WaitForGameDataReady()
    {
        float elapsed = 0f;
        
        Debug.Log($"<color=yellow>⏳ Waiting for game data... (Master: {PhotonNetwork.IsMasterClient})</color>");
        
        while (!gameDataReady && elapsed < maxWaitTime)
        {
            yield return new WaitForSeconds(0.1f);
            elapsed += 0.1f;
            
            if (elapsed % 1f < 0.15f)
            {
                Debug.Log($"<color=yellow>⏳ Still waiting... {elapsed:F1}s / {maxWaitTime}s (GameDataReady: {gameDataReady})</color>");
            }
        }
        
        if (!gameDataReady)
        {
            Debug.LogError("<color=red>⚠ Game data sync timeout!</color>");
            if (preparingPanel != null)
            {
                preparingPanel.SetActive(false);
            }
        }
        else
        {
            Debug.Log("<color=lime>✓✓✓ Game data ready! Loading screen...</color>");
            
            yield return new WaitForSeconds(1.5f);
            
            if (preparingPanel != null)
            {
                preparingPanel.SetActive(false);
            }
            
            SceneManager.LoadScene(loadingSceneName);
        }
    }
    
    private List<Category> GenerateCategories(string difficulty)
    {
        System.Enum.TryParse(difficulty, true, out Difficulty selected);
        return DifficultySettings.GetRoundCategories(selected);
    }

}
