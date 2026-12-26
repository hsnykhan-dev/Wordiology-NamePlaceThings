using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class NewGameUI : MonoBehaviour
{
    [Header("Player Profiles")]
    [SerializeField] private PlayerProfileDisplay playerProfile;
    [SerializeField] private PlayerProfileDisplay opponentProfile;
    
    [Header("Timer")]
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private TimerPulseEffect timerPulse;
    [SerializeField, Range(0f, 0.2f)] private float stopTimerPulse = 0.12f;
    
    [Header("Alphabet Display")]
    [SerializeField] private TextMeshProUGUI alphabetText;
    
    [Header("Category System")]
    [SerializeField] private CategoryCardGrid categoryGrid;
    
    [Header("Input System")]
    [SerializeField] private DynamicInputField dynamicInput;
    
    [Header("Done Button")]
    [SerializeField] private Button doneButton;
    [SerializeField] private TextMeshProUGUI doneButtonText;
    [SerializeField] private int minimumCategoriesToSubmit = 2;
    
    [Header("Confirmation Dialog")]
    [SerializeField] private ConfirmationDialog confirmationDialog;
    
    [Header("Screens")]
    [SerializeField] private GameObject gameScreenObject;
    [SerializeField] private GameObject resultsScreen;
    
    public GameObject gameScreen => gameScreenObject;
    
    private RoundManager roundManager;
    private Dictionary<Category, string> playerAnswers = new Dictionary<Category, string>();
    private bool roundEnded = false;
    private List<Category> activeCategories;
    private Vector3 timerRestScale;
    private Color timerRestColor;
    private bool lastInputEnabled;
    private WordiologyRound presentation;
    
    private void Awake()
    {
        roundManager = GetComponent<RoundManager>();
        if (timerText != null)
        {
            timerRestScale = timerText.rectTransform.localScale;
            timerRestColor = timerText.color;
        }
        
        if (categoryGrid != null)
        {
            categoryGrid.OnCategorySelected += HandleCategorySelected;
            categoryGrid.OnAnswerSubmitted += HandleAnswerSubmitted;
        }
        
        if (dynamicInput != null)
        {
            dynamicInput.OnAnswerSubmitted += HandleInputSubmit;
        }
        
        if (doneButton != null)
        {
            doneButton.onClick.AddListener(HandleDoneClicked);
            doneButton.interactable = false;
        }
        
        if (roundManager != null)
        {
            roundManager.OnRoundStarted += OnRoundStarted;
            roundManager.OnRoundEnded += OnRoundEnded;
            roundManager.OnTimeExpired += CommitDraft;
            roundManager.OnStopCalled += ShowStopCountdown;
            roundManager.OnAnswersLocked += LockAnswers;
        }
    }
    
    private void Start()
    {
        if (GameManager.Instance != null && activeCategories == null)
        {
            Initialize();
        }
    }
    
    public void Initialize()
    {
        if (GameManager.Instance != null)
        {
            activeCategories = GameManager.Instance.GetActiveCategories();
        }

        if (activeCategories == null || activeCategories.Count == 0)
        {
            Debug.LogError("<color=red>No active categories to initialize!</color>");
            return;
        }
        
        char selectedLetter = AlphabetManager.GetSelectedLetter();
        
        if (alphabetText != null)
        {
            alphabetText.text = selectedLetter.ToString().ToUpper();
        }
        
        if (categoryGrid != null)
        {
            categoryGrid.Initialize(activeCategories);
        }
        
        if (playerProfile != null)
        {
            string username = PlayFabAuthManager.Instance?.Username;
            if (string.IsNullOrEmpty(username)) username = "You";
            playerProfile.SetPlayerInfo(username);
            Debug.Log($"<color=cyan>Loading player avatar for {username}</color>");
            playerProfile.LoadPlayerAvatar();
        }
        else
        {
            Debug.LogWarning("<color=yellow>PlayerProfile is null in NewGameUI!</color>");
        }
        
        if (opponentProfile != null)
        {
            string gameMode = PlayerPrefs.GetString("GameMode", "AI");
            
            if (gameMode == "Friend" || gameMode == "World")
            {
                SetupFriendOpponent();
            }
            else
            {
                Debug.Log("<color=cyan>Setting up AI opponent profile</color>");
                opponentProfile.SetPlayerInfo("AI Bot", "AI");
            }
        }
        else
        {
            Debug.LogWarning("<color=yellow>OpponentProfile is null in NewGameUI!</color>");
        }
        
        playerAnswers.Clear();
        if (presentation == null && categoryGrid != null && gameScreenObject != null && doneButton != null)
        {
            if (dynamicInput != null) dynamicInput.OnAnswerSubmitted -= HandleInputSubmit;
            presentation = WordiologyRound.Create(gameScreenObject.transform, roundManager, categoryGrid, doneButton, activeCategories);
            dynamicInput = presentation.Entry;
            dynamicInput.OnAnswerSubmitted += HandleInputSubmit;
        }
        dynamicInput?.Clear();
        roundEnded = false;
        UpdateDoneButton();
        
        Debug.Log($"<color=lime>✓ NewGameUI initialized with {activeCategories.Count} categories</color>");
    }

    private async void SetupFriendOpponent()
    {
        string opponentId = PlayerPrefs.GetString("OpponentId", "");
        
        if (!string.IsNullOrEmpty(opponentId) && PlayFabFriendsManager.Instance != null)
        {
            try
            {
                var friendsList = PlayFabFriendsManager.Instance.GetFriendsList();
                var opponentFriend = friendsList.Find(f => f.playFabId == opponentId);
                
                if (opponentFriend != null && this.opponentProfile != null)
                {
                    this.opponentProfile.SetPlayerInfo(opponentFriend.username);
                    this.opponentProfile.LoadAvatarFromPlayFabId(opponentFriend.playFabId);
                }
                else
                {
                    if (this.opponentProfile != null)
                    {
                        this.opponentProfile.SetPlayerInfo("Opponent");
                        if (!string.IsNullOrEmpty(opponentId))
                        {
                            this.opponentProfile.LoadAvatarFromPlayFabId(opponentId);
                        }
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"Could not load opponent profile: {e.Message}");
                if (this.opponentProfile != null)
                {
                    this.opponentProfile.SetPlayerInfo("Opponent");
                }
            }
        }
        else
        {
            if (opponentProfile != null)
            {
                opponentProfile.SetPlayerInfo("Opponent");
            }
        }
    }
    
    private void Update()
    {
        if (roundManager != null && !roundEnded)
        {
            if (lastInputEnabled != roundManager.IsInputEnabled())
            {
                lastInputEnabled = roundManager.IsInputEnabled();
                UpdateDoneButton();
            }
            UpdateTimer(roundManager.GetTimeRemaining());
        }
    }
    
    public void UpdateTimer(float timeRemaining)
    {
        if (timerText != null)
        {
            int seconds = Mathf.CeilToInt(timeRemaining);
            if (roundManager != null && roundManager.IsStopCountdown)
            {
                timerText.text = $"00:{seconds:00}";
                float pulse = 1f - Mathf.Clamp01((seconds - timeRemaining) * 4f);
                timerText.rectTransform.localScale = timerRestScale * (1f + stopTimerPulse * pulse);
            }
            else
            {
                timerText.text = seconds.ToString();
            }
        }
        
        if (timerPulse != null)
        {
            timerPulse.UpdatePulse(timeRemaining);
        }
    }
    
    private void OnRoundStarted(int roundNumber)
    {
        if (gameScreenObject != null && !gameScreenObject.activeSelf)
        {
            gameScreenObject.SetActive(true);
        }
        
        if (resultsScreen != null)
        {
            resultsScreen.SetActive(false);
        }
        
        playerAnswers.Clear();
        roundEnded = false;
        lastInputEnabled = false;
        if (timerText != null)
        {
            timerText.rectTransform.localScale = timerRestScale;
            timerText.color = timerRestColor;
        }
        UpdateDoneButton();
        
        if (categoryGrid != null)
        {
            categoryGrid.ClearAllAnswers();
        }
        
        Debug.Log("<color=lime>Round started - UI reset</color>");
    }
    
    private void OnRoundEnded(RoundData roundData)
    {
        roundEnded = true;
        DisableInput();
        
        Debug.Log("<color=cyan>NewGameUI: Round ended, preparing for results screen</color>");
    }
    
    private void HandleCategorySelected(CategoryCard selectedCard)
    {
        if (dynamicInput == null || roundEnded || roundManager == null || !roundManager.IsInputEnabled()) return;
        
        string categoryName = DifficultySettings.GetCategoryDisplayName(selectedCard.Category);
        dynamicInput.Open(categoryName, selectedCard.SubmittedAnswer);
    }
    
    private void HandleInputSubmit(string answer)
    {
        if (categoryGrid != null && !roundEnded && roundManager != null && roundManager.IsInputEnabled())
        {
            categoryGrid.SubmitAnswerForCurrentCategory(answer);
        }
    }
    
    private void HandleAnswerSubmitted(Category category, string answer)
    {
        if (playerAnswers.ContainsKey(category))
        {
            playerAnswers[category] = answer;
        }
        else
        {
            playerAnswers.Add(category, answer);
        }
        
        if (roundManager != null)
        {
            roundManager.SubmitPlayerAnswer(category, answer);
        }
        
        UpdateDoneButton();
        
        Debug.Log($"<color=cyan>Answer submitted: {category} = {answer}</color>");
    }
    
    private void UpdateDoneButton()
    {
        if (doneButton == null) return;
        
        int submittedCount = playerAnswers.Count;
        bool grace = roundManager != null && roundManager.IsStopCountdown;
        bool online = roundManager != null && roundManager.IsOnlineRound;
        bool canFinish = grace || submittedCount >= (online ? RoundManager.MinimumStopAnswers : minimumCategoriesToSubmit);
        
        doneButton.interactable = canFinish && !roundEnded && roundManager != null && roundManager.IsInputEnabled();
        
        if (doneButtonText != null)
        {
            if (roundEnded && online) doneButtonText.text = "LOCKED";
            else if (!online || grace) doneButtonText.text = "Submit";
            else doneButtonText.text = canFinish ? "STOP!" : $"STOP {submittedCount}/{RoundManager.MinimumStopAnswers}";
        }
    }
    
    private void HandleDoneClicked()
    {
        if (roundEnded || roundManager == null || !roundManager.IsInputEnabled()) return;

        CommitDraft();

        if (roundManager.IsOnlineRound)
        {
            ConfirmRoundEnd();
            return;
        }
        
        int submittedCount = playerAnswers.Count;
        
        if (submittedCount < minimumCategoriesToSubmit)
        {
            Debug.LogWarning($"<color=yellow>Need at least {minimumCategoriesToSubmit} categories!</color>");
            return;
        }
        
        if (confirmationDialog != null)
        {
            confirmationDialog.Show(
                "Lock your answers and reveal the scores?",
                ConfirmRoundEnd,
                CancelRoundEnd,
                "Lock it",
                "Rethink"
            );
        }
        else
        {
            ConfirmRoundEnd();
        }
    }
    
    private void ConfirmRoundEnd()
    {
        SubmitRound();
    }

    private void CommitDraft()
    {
        if (dynamicInput != null) dynamicInput.CommitDraft();
    }

    private void ShowStopCountdown()
    {
        confirmationDialog?.Hide();
        opponentProfile?.SetStatus("STOP CALLED");
        if (timerText != null) timerText.color = new Color(1f, 0.45f, 0.38f);
        UpdateDoneButton();
    }

    private void LockAnswers()
    {
        roundEnded = true;
        confirmationDialog?.Hide();
        DisableInput();
        UpdateDoneButton();
    }
    
    private void CancelRoundEnd()
    {
        Debug.Log("<color=cyan>Round end cancelled, resuming game</color>");
    }
    
    private void SubmitRound()
    {
        Debug.Log($"<color=lime>✓ Round ended with {playerAnswers.Count} answers</color>");
        
        if (roundManager != null)
        {
            roundManager.SubmitAllAnswers();
        }
    }
    
    public Dictionary<Category, string> GetPlayerAnswers()
    {
        return new Dictionary<Category, string>(playerAnswers);
    }
    
    public void DisableInput()
    {
        if (doneButton != null)
        {
            doneButton.interactable = false;
        }
        
        if (dynamicInput != null)
        {
            dynamicInput.Clear();
        }
    }
    
    private void OnDestroy()
    {
        if (categoryGrid != null)
        {
            categoryGrid.OnCategorySelected -= HandleCategorySelected;
            categoryGrid.OnAnswerSubmitted -= HandleAnswerSubmitted;
        }
        
        if (dynamicInput != null)
        {
            dynamicInput.OnAnswerSubmitted -= HandleInputSubmit;
        }
        
        if (doneButton != null)
        {
            doneButton.onClick.RemoveListener(HandleDoneClicked);
        }
        
        if (roundManager != null)
        {
            roundManager.OnRoundStarted -= OnRoundStarted;
            roundManager.OnRoundEnded -= OnRoundEnded;
            roundManager.OnTimeExpired -= CommitDraft;
            roundManager.OnStopCalled -= ShowStopCountdown;
            roundManager.OnAnswersLocked -= LockAnswers;
        }
    }

    public void AutoFillEmptyCategories()
    {
        if (activeCategories == null || activeCategories.Count == 0)
        {
            Debug.LogWarning("<color=yellow>No active categories to auto-fill</color>");
            return;
        }

        List<Category> emptyCategories = new List<Category>();
        
        foreach (Category category in activeCategories)
        {
            if (!playerAnswers.ContainsKey(category) || string.IsNullOrWhiteSpace(playerAnswers[category]))
            {
                emptyCategories.Add(category);
            }
        }

        if (emptyCategories.Count == 0)
        {
            Debug.LogWarning("<color=yellow>⚠ AutoFill: No empty categories to fill</color>");
            return;
        }

        Category randomCategory = emptyCategories[Random.Range(0, emptyCategories.Count)];
        char selectedLetter = AlphabetManager.GetSelectedLetter();
        
        Debug.Log($"<color=cyan>🔮 AutoFill: Selected random empty category: {randomCategory}</color>");
        
        List<string> excludeWords = new List<string>();
        foreach (var answer in playerAnswers.Values)
        {
            if (!string.IsNullOrWhiteSpace(answer))
            {
                excludeWords.Add(answer.Trim().ToLower());
            }
        }
        
        Debug.Log($"<color=cyan>🔮 AutoFill: Excluding {excludeWords.Count} words from player's existing answers</color>");
        
        string randomWord = WordDatabase.Instance.GetRandomWordStartingWith(randomCategory, selectedLetter, excludeWords);
        
        if (!string.IsNullOrEmpty(randomWord))
        {
            if (categoryGrid != null)
            {
                categoryGrid.SubmitAnswerForCategory(randomCategory, randomWord);
            }

            if (playerAnswers.ContainsKey(randomCategory))
            {
                playerAnswers[randomCategory] = randomWord;
            }
            else
            {
                playerAnswers.Add(randomCategory, randomWord);
            }

            if (roundManager != null)
            {
                roundManager.SubmitPlayerAnswer(randomCategory, randomWord);
            }

            UpdateDoneButton();
            
            Debug.Log($"<color=lime>✓ AutoFill: Successfully filled {randomCategory} with '{randomWord}'</color>");
        }
        else
        {
            Debug.LogError($"<color=red>✗ AutoFill: Could not find word for {randomCategory} starting with '{selectedLetter}'</color>");
        }
    }
}
