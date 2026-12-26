using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;


public class GameUIManager : MonoBehaviour
{
    [Header("Game Screen")]
    public GameObject gameScreen;
    public TextMeshProUGUI difficultyModeText;
    public TextMeshProUGUI timerText;
    public Transform categoryContainer;
    public GameObject categoryRowPrefab;
    public Button submitButton;

    [Header("Results Screen")]
    public GameObject resultsScreen;

    [Header("Scene Names")]
    public string mainMenuSceneName = "Main Menu";
    public string difficultySelectionSceneName = "Difficulty Selection";

    [Header("Alphabet Display")]
    public Image alphabetBox;
    public TextMeshProUGUI alphabetText;

    [Header("Grid Layout")]
    public Transform categoryGridContent;
    public GameObject categoryCardPrefab;
    public ScrollRect categoryScrollView;
    public ScrollController scrollController;

    [Header("Timer Animation")]
    public float timerFadeInDuration = 0.5f;
    public float timerShowDelay = 2.5f;

    private Dictionary<Category, CategoryCardUI> categoryCards;
    private Dictionary<Category, TMP_InputField> dynamicInputFields;
    private RoundManager roundManager;
    private List<Category> activeCategories;
    private bool uiCreated = false;
    private bool listenersRegistered = false;
    private bool timerVisible = false;
    private CanvasGroup timerCanvasGroup;
    private bool roundStarted = false;

    private void Awake()
    {
        Debug.Log($"<color=orange>GameUIManager Awake called</color>");
        
        categoryCards = new Dictionary<Category, CategoryCardUI>();
        dynamicInputFields = new Dictionary<Category, TMP_InputField>();
        
        uiCreated = false;
        listenersRegistered = false;
        
        roundManager = GetComponent<RoundManager>();

        if (roundManager == null)
        {
            Debug.LogError("RoundManager component not found on GameManager!");
            return;
        }

        SetupTimerCanvasGroup();
        RegisterAllListeners();
        
        Debug.Log($"<color=orange>GameUIManager Awake completed successfully</color>");
    }

    private void ConfigurePlayerStatusUI()
    {
        int playerCount = PlayerPrefs.GetInt("PlayerCount", 2);
    
        if (FourPlayerStatusUI.Instance != null)
        {
            FourPlayerStatusUI.Instance.SetupForPlayerCount(playerCount);
        
            // Assign local player
            string localPlayerId = PlayFabAuthManager.Instance?.PlayFabId;
            string localUsername = PlayFabAuthManager.Instance?.Username;
            if (string.IsNullOrEmpty(localPlayerId)) localPlayerId = "Player";
            if (string.IsNullOrEmpty(localUsername)) localUsername = "You";
            FourPlayerStatusUI.Instance.AssignPlayer(localPlayerId, localUsername, 0, true);
        
            Debug.Log($"<color=cyan>Configured player status UI for {playerCount} players</color>");
        }
    }

    private void SetupTimerCanvasGroup()
    {
        if (timerText != null)
        {
            timerCanvasGroup = timerText.GetComponent<CanvasGroup>();
            if (timerCanvasGroup == null)
            {
                timerCanvasGroup = timerText.gameObject.AddComponent<CanvasGroup>();
            }
            timerCanvasGroup.alpha = 0f;
            timerVisible = false;
            Debug.Log("<color=cyan>Timer CanvasGroup setup - initially hidden</color>");
        }
        else
        {
            Debug.LogWarning("<color=yellow>TimerText is NULL in Awake - will be set later when scene loads</color>");
        }
    }

    private void RegisterAllListeners()
    {
        if (listenersRegistered)
        {
            Debug.LogWarning("Listeners already registered, skipping...");
            return;
        }

        if (submitButton != null)
        {
            submitButton.onClick.RemoveAllListeners();
            submitButton.onClick.AddListener(OnSubmitClicked);
            Debug.Log("<color=cyan>Submit button listener registered</color>");
        }

        if (roundManager != null)
        {
            roundManager.OnRoundStarted -= OnRoundStarted;
            roundManager.OnTimerUpdate -= OnTimerUpdate;
            roundManager.OnTimeExpired -= OnTimeExpired;
            
            roundManager.OnRoundStarted += OnRoundStarted;
            roundManager.OnTimerUpdate += OnTimerUpdate;
            roundManager.OnTimeExpired += OnTimeExpired;
            Debug.Log("<color=cyan>RoundManager event listeners registered</color>");
        }

        listenersRegistered = true;
    }

    private void Start()
    {
        Debug.Log($"<color=orange>GameUIManager Start called. GameManager.Instance: {(GameManager.Instance != null ? "EXISTS" : "NULL")}</color>");
        
        if (GameManager.Instance == null)
        {
            Debug.LogError("GameManager.Instance is null! Cannot get active categories.");
            return;
        }

        activeCategories = GameManager.Instance.GetActiveCategories();
        
        if (activeCategories == null || activeCategories.Count == 0)
        {
            Debug.LogError("Active categories is null or empty!");
            return;
        }

        Debug.Log($"<color=orange>GameUIManager Start() - Got {activeCategories.Count} categories. Creating UI...</color>");
        
        UpdateDifficultyDisplay();
        if (GameManager.Instance.newGameUI == null)
        {
            CreateDynamicUI();
        }
        else
        {
            SetupAlphabetAndDifficultyDisplay();
        }
        ConfigurePlayerStatusUI();

    }

    private void SetupAlphabetAndDifficultyDisplay()
    {
        char selectedLetter = AlphabetManager.GetSelectedLetter();
        Color difficultyColor = DifficultySettings.GetCurrentDifficultyColor();
        
        if (alphabetBox != null)
        {
            alphabetBox.color = difficultyColor;
        }
        
        if (alphabetText != null)
        {
            alphabetText.text = selectedLetter.ToString();
            alphabetText.color = Color.white;
        }
        
        if (difficultyModeText != null)
        {
            difficultyModeText.text = DifficultySettings.GetDifficultyName();
            difficultyModeText.color = difficultyColor;
        }
        
        Debug.Log($"<color=cyan>Alphabet Display: Letter={selectedLetter}, Color={difficultyColor}</color>");
    }

    private void UpdateDifficultyDisplay()
    {
        string difficultyName = DifficultySettings.GetDifficultyName();

        if (difficultyModeText != null)
        {
            difficultyModeText.text = $"Mode: {difficultyName}";
        }
    }

    private void CreateDynamicUI()
    {
        Debug.Log($"<color=orange>CreateDynamicUI called. uiCreated={uiCreated}</color>");
        
        if (uiCreated)
        {
            Debug.LogWarning("UI already created, skipping...");
            return;
        }

        if (categoryRowPrefab == null)
        {
            Debug.LogError("CategoryRowPrefab is not assigned in Inspector!");
            return;
        }

        SetupAlphabetAndDifficultyDisplay();
        ClearExistingDynamicUI();
        CreateGameScreenInputs();
        
        uiCreated = true;
        Debug.Log($"<color=lime>✓ Created dynamic UI for {activeCategories.Count} categories</color>");
    }

    private void ClearExistingDynamicUI()
    {
        if (categoryGridContent != null)
        {
            int childCount = categoryGridContent.childCount;
            for (int i = childCount - 1; i >= 0; i--)
            {
                DestroyImmediate(categoryGridContent.GetChild(i).gameObject);
            }
            Debug.Log($"<color=yellow>Cleared {childCount} existing category cards</color>");
        }
        
        categoryCards.Clear();
        dynamicInputFields.Clear();
    }

    private void CreateGameScreenInputs()
    {
        if (categoryGridContent == null)
        {
            Debug.LogError("CategoryGridContent is not assigned!");
            return;
        }

        if (categoryCardPrefab == null)
        {
            Debug.LogError("CategoryCardPrefab is not assigned!");
            return;
        }

        if (CategoryIconMapper.Instance == null)
        {
            Debug.LogError("<color=red>CategoryIconMapper.Instance is NULL! Make sure CategoryIconMapper exists in the scene.</color>");
            return;
        }

        Debug.Log($"<color=cyan>Creating category cards for {activeCategories.Count} categories...</color>");

        foreach (Category category in activeCategories)
        {
            GameObject cardObj = Instantiate(categoryCardPrefab, categoryGridContent);
            CategoryCardUI cardUI = cardObj.GetComponent<CategoryCardUI>();

            if (cardUI != null)
            {
                Sprite icon = CategoryIconMapper.Instance.GetIcon(category);
                string displayName = DifficultySettings.GetCategoryDisplayName(category);
                
                Debug.Log($"<color=yellow>Creating card for {category}: icon={(icon != null ? icon.name : "NULL")}, name={displayName}</color>");
                
                cardUI.Initialize(category, icon, displayName);
                categoryCards[category] = cardUI;

                TMP_InputField inputField = cardUI.GetInputField();
                if (inputField != null)
                {
                    dynamicInputFields[category] = inputField;
                    inputField.onValueChanged.AddListener((value) => OnInputFieldChanged(category, value));
                }

                Debug.Log($"<color=lime>✓ Created card for {category}</color>");
            }
            else
            {
                Debug.LogError($"<color=red>CategoryCardUI component not found on instantiated prefab!</color>");
            }
        }

        Canvas.ForceUpdateCanvases();
        Debug.Log($"<color=lime>Finished creating {categoryCards.Count} category cards</color>");
    }

    private void OnInputFieldChanged(Category category, string value)
    {
        roundManager.SubmitPlayerAnswer(category, value);
    }

    private void OnRoundStarted(int roundNumber)
    {
        if (gameScreen != null && !gameScreen.activeSelf)
        {
            gameScreen.SetActive(true);
        }
        
        if (resultsScreen != null)
        {
            resultsScreen.SetActive(false);
        }

        if (timerCanvasGroup != null)
        {
            timerCanvasGroup.alpha = 0f;
            timerVisible = false;
            Debug.Log("<color=cyan>Timer hidden for new round start</color>");
        }

        ClearInputFields();
        UpdateDifficultyDisplay();
        
        roundStarted = true;
        StartCoroutine(ShowTimerAfterDelay());
        
        Debug.Log("<color=lime>Game screen activated for round start</color>");
    }

    private IEnumerator ShowTimerAfterDelay()
    {
        Debug.Log($"<color=yellow>Waiting {timerShowDelay}s before showing timer (countdown time)...</color>");
        
        yield return new WaitForSeconds(timerShowDelay);
        
        yield return StartCoroutine(ShowTimer());
    }

    private IEnumerator ShowTimer()
    {
        if (timerCanvasGroup == null)
        {
            if (timerText != null)
            {
                timerCanvasGroup = timerText.GetComponent<CanvasGroup>();
                if (timerCanvasGroup == null)
                {
                    timerCanvasGroup = timerText.gameObject.AddComponent<CanvasGroup>();
                }
            }
            else
            {
                Debug.LogError("<color=red>TimerText is NULL! Cannot show timer</color>");
                yield break;
            }
        }

        if (timerVisible)
        {
            Debug.LogWarning("<color=yellow>Timer already visible, skipping animation</color>");
            yield break;
        }

        Debug.Log("<color=lime>Timer appearing with fade-in animation</color>");

        float elapsed = 0f;
        while (elapsed < timerFadeInDuration)
        {
            elapsed += Time.deltaTime;
            timerCanvasGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / timerFadeInDuration);
            yield return null;
        }

        timerCanvasGroup.alpha = 1f;
        timerVisible = true;
        
        Debug.Log("<color=lime>✓ Timer is now visible and running!</color>");
    }

    private void OnTimerUpdate(float timeRemaining)
    {
        if (timerText != null)
        {
            int seconds = Mathf.CeilToInt(timeRemaining);
            timerText.text = $"{seconds}";
        }
    }

    private void OnTimeExpired()
    {
        CollectAllInputFieldValues();
    }

    private void CollectAllInputFieldValues()
    {
        foreach (var kvp in dynamicInputFields)
        {
            roundManager.SubmitPlayerAnswer(kvp.Key, kvp.Value.text);
        }
        Debug.Log("<color=lime>Collected all input field values for timeout submission</color>");
    }

    private void OnSubmitClicked()
    {
        Debug.Log("<color=yellow>Submit button clicked!</color>");
        CollectAllInputFieldValues();
        NotifySubmissionStatus();  // NEW LINE
        roundManager.SubmitAllAnswers();
    }


    private void ClearInputFields()
    {
        foreach (var input in dynamicInputFields.Values)
        {
            if (input != null)
            {
                input.text = "";
            }
        }
    }

    private void OnDestroy()
    {
        Debug.Log("<color=orange>GameUIManager OnDestroy called</color>");
        
        if (roundManager != null)
        {
            roundManager.OnRoundStarted -= OnRoundStarted;
            roundManager.OnTimerUpdate -= OnTimerUpdate;
            roundManager.OnTimeExpired -= OnTimeExpired;
        }
    }

    private void OnEnable()
{
    PhotonNetwork.NetworkingClient.EventReceived += OnPhotonEvent;
}

private void OnDisable()
{
    if (PhotonNetwork.NetworkingClient != null)
    {
        PhotonNetwork.NetworkingClient.EventReceived -= OnPhotonEvent;
    }
}

private void OnPhotonEvent(ExitGames.Client.Photon.EventData photonEvent)
{
    byte eventCode = photonEvent.Code;
    
    // Event Code 10: Player typing status
    if (eventCode == 10)
    {
        ExitGames.Client.Photon.Hashtable data = (ExitGames.Client.Photon.Hashtable)photonEvent.CustomData;
        
        if (data.ContainsKey("playerId") && data.ContainsKey("isTyping"))
        {
            string playerId = (string)data["playerId"];
            bool isTyping = (bool)data["isTyping"];
            
            if (FourPlayerStatusUI.Instance != null)
            {
                FourPlayerStatusUI.Instance.SetPlayerTyping(playerId, isTyping);
            }
        }
    }
    // Event Code 11: Player submitted
    else if (eventCode == 11)
    {
        ExitGames.Client.Photon.Hashtable data = (ExitGames.Client.Photon.Hashtable)photonEvent.CustomData;
        
        if (data.ContainsKey("playerId"))
        {
            string playerId = (string)data["playerId"];
            
            if (FourPlayerStatusUI.Instance != null)
            {
                FourPlayerStatusUI.Instance.SetPlayerSubmitted(playerId);
            }
        }
    }
}


    public void NotifyTypingStatus(bool isTyping)
{
    if (!PhotonNetwork.InRoom) return;
    
    string localPlayerId = PlayFabAuthManager.Instance.PlayFabId;
    
    ExitGames.Client.Photon.Hashtable eventData = new ExitGames.Client.Photon.Hashtable
    {
        { "playerId", localPlayerId },
        { "isTyping", isTyping }
    };
    
    RaiseEventOptions options = new RaiseEventOptions { Receivers = ReceiverGroup.Others };
    PhotonNetwork.RaiseEvent(10, eventData, options, ExitGames.Client.Photon.SendOptions.SendUnreliable);
}

public void NotifySubmissionStatus()
{
    if (!PhotonNetwork.InRoom) return;
    
    string localPlayerId = PlayFabAuthManager.Instance.PlayFabId;
    
    if (FourPlayerStatusUI.Instance != null)
    {
        FourPlayerStatusUI.Instance.SetPlayerSubmitted(localPlayerId);
    }
    
    ExitGames.Client.Photon.Hashtable eventData = new ExitGames.Client.Photon.Hashtable
    {
        { "playerId", localPlayerId }
    };
    
    RaiseEventOptions options = new RaiseEventOptions { Receivers = ReceiverGroup.Others };
    PhotonNetwork.RaiseEvent(11, eventData, options, ExitGames.Client.Photon.SendOptions.SendReliable);
}

}
