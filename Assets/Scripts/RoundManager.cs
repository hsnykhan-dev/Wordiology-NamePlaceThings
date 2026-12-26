using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class RoundManager : MonoBehaviour
{
    public const int MinimumStopAnswers = 4;
    public event Action<int> OnRoundStarted;
    public event Action<RoundData> OnRoundEnded;
    public event Action<float> OnTimerUpdate;
    public event Action OnTimeExpired;
    public event Action OnStopCalled;
    public event Action OnAnswersLocked;

    [Header("Round Settings")]
    public float roundDuration = 60f;

    [Header("Countdown Settings")]
    [SerializeField] private GameScreenController screenController;
    public float countdownDuration = 3f;
    public GameObject countdownOverlay;
    public TextMeshProUGUI countdownText;
    public UnityEngine.UI.Image fadePanel;
    public GameObject gameScreen;

    private int currentRound;
    private float timeRemaining;
    private bool isRoundActive;
    private bool inputEnabled;
    private bool countdownComplete;
    private bool localPlayerSubmitted = false;
    private Dictionary<Category, string> playerAnswers;
    private RoundData currentRoundData;
    private Coroutine timerCoroutine;
    public bool IsStopCountdown { get; private set; }
    public bool IsOnlineRound { get; private set; }

    private void Awake()
    {
        playerAnswers = new Dictionary<Category, string>();
    }

    public void StartRound(int roundNumber, bool showCountdown)
{
    currentRound = roundNumber;
    timeRemaining = roundDuration;
    isRoundActive = true;
    inputEnabled = false;
    countdownComplete = false;
    localPlayerSubmitted = false;
    IsStopCountdown = false;
    string mode = PlayerPrefs.GetString("GameMode", "AI");
    IsOnlineRound = mode == "Friend" || mode == "World";
    playerAnswers.Clear();

    // CRITICAL: Create fresh RoundData to prevent old data from showing
    currentRoundData = new RoundData(roundNumber);
    
    Debug.Log($"<color=lime>✓ Fresh RoundData created for Round {roundNumber}</color>");
    Debug.Log($"<color=cyan>Starting Round {roundNumber}</color>");

    if (showCountdown)
    {
        StartCoroutine(WaitForCountdownComplete());
    }
    else
    {
        countdownComplete = true;
        EnableGameInput();
        StartTimer();
    }

    OnRoundStarted?.Invoke(roundNumber);
}

    private IEnumerator WaitForCountdownComplete()
    {
        GameScreenController controller = screenController != null ? screenController : GetComponent<GameScreenController>();

        if (controller != null && controller.isActiveAndEnabled)
        {
            while (!controller.IsCountdownComplete())
            {
                yield return null;
            }

            countdownComplete = true;
            EnableGameInput();
            StartTimer();
        }
        else
        {
            yield return StartCoroutine(CountdownSequence());
        }
    }

    private IEnumerator CountdownSequence()
    {
        if (countdownOverlay != null)
        {
            countdownOverlay.SetActive(true);
        }

        if (gameScreen != null)
        {
            gameScreen.SetActive(false);
        }

        if (fadePanel != null)
        {
            fadePanel.gameObject.SetActive(true);
            Color fadeColor = fadePanel.color;
            fadeColor.a = 0.8f;
            fadePanel.color = fadeColor;
        }

        int countdown = Mathf.CeilToInt(countdownDuration);

        for (int i = countdown; i > 0; i--)
        {
            if (countdownText != null)
            {
                countdownText.text = i.ToString();
                Debug.Log($"<color=yellow>Countdown: {i}</color>");
            }

            yield return new WaitForSeconds(1f);
        }

        if (countdownText != null)
        {
            countdownText.text = "GO!";
        }

        yield return new WaitForSeconds(0.5f);

        if (countdownOverlay != null)
        {
            countdownOverlay.SetActive(false);
        }

        if (gameScreen != null)
        {
            gameScreen.SetActive(true);
        }

        countdownComplete = true;
        Debug.Log("<color=lime>✓ Countdown complete! Game starting...</color>");

        EnableGameInput();
        StartTimer();
    }

    public void EnableGameInput()
    {
        inputEnabled = true;
        Debug.Log("<color=lime>✓ Game input enabled</color>");
    }

    private void StartTimer()
    {
        if (timerCoroutine != null)
        {
            StopCoroutine(timerCoroutine);
        }

        timerCoroutine = StartCoroutine(RoundTimer());
        Debug.Log("<color=cyan>Timer started</color>");
    }

    private IEnumerator RoundTimer()
    {
        while (isRoundActive)
        {
            bool isTimeFrozen = !IsOnlineRound && PowerUpManager.Instance != null && PowerUpManager.Instance.isTimeFreezeActive;
            
            if (!isTimeFrozen)
            {
                timeRemaining -= Time.deltaTime;
            }

            if (IsOnlineRound && PhotonMatchManager.TryGetStopTime(out float stopTime))
            {
                timeRemaining = Mathf.Min(timeRemaining, stopTime);
                if (!IsStopCountdown)
                {
                    IsStopCountdown = true;
                    OnStopCalled?.Invoke();
                }
            }

            if (timeRemaining <= 0)
            {
                timeRemaining = 0;
                OnTimerUpdate?.Invoke(timeRemaining);

                OnTimeExpired?.Invoke();
                Debug.Log("<color=yellow>⏱ Time expired!</color>");

                PlayerPressedDone();
                break;
            }

            OnTimerUpdate?.Invoke(timeRemaining);
            yield return null;
        }
    }

    public void SubmitPlayerAnswer(Category category, string answer)
    {
        if (!inputEnabled)
        {
            return;
        }

        playerAnswers[category] = answer;
        
    }

    public void PlayerPressedDone()
{
    if (localPlayerSubmitted || !isRoundActive)
    {
        Debug.Log("<color=yellow>Player already submitted!</color>");
        return;
    }

    localPlayerSubmitted = true;
    inputEnabled = false;
    
    StopTimer();

    Debug.Log($"<color=cyan>🎮 Player pressed Done! {playerAnswers.Count} answers</color>");

    AddMyAnswersToRoundData();
    OnAnswersLocked?.Invoke();

    string gameMode = PlayerPrefs.GetString("GameMode", "AI");
    bool isMultiplayerMode = (gameMode == "Friend" || gameMode == "World");

    if (isMultiplayerMode)
    {
        if (PhotonMatchManager.Instance != null)
        {
            PhotonMatchManager.Instance.PlayerFinishedRound(playerAnswers);
        }
        
        if (gameMode == "Friend")
        {
            FriendMatchRoundController friendController = GetComponent<FriendMatchRoundController>();
            if (friendController != null)
            {
                friendController.OnLocalPlayerFinished();
            }
        }
        else if (gameMode == "World")
        {
            WorldMatchRoundController worldController = GetComponent<WorldMatchRoundController>();
            if (worldController != null)
            {
                worldController.OnLocalPlayerFinished();
            }
        }
    }

    else
    {
        OnRoundEnded?.Invoke(currentRoundData);
    }
}


    private void AddMyAnswersToRoundData()
    {
        string playerName = "Player";

        if (PlayFabAuthManager.Instance != null && PlayFabAuthManager.Instance.IsAuthenticated)
        {
            playerName = PlayFabAuthManager.Instance.Username ?? "Player";
        }
        else if (Photon.Pun.PhotonNetwork.IsConnected)
        {
            playerName = Photon.Pun.PhotonNetwork.LocalPlayer.NickName;
        }

        // Store as the authoritative local-player identifier so ResultScreenManager
        // can attribute scores correctly, regardless of display name fallbacks.
        currentRoundData.localPlayerName = playerName;

        if (IsOnlineRound)
        {
            foreach (Category category in DifficultySettings.GetCurrentCategories())
            {
                string answer = playerAnswers.TryGetValue(category, out string submitted) ? submitted : string.Empty;
                currentRoundData.AddAnswer(new PlayerAnswer(playerName, category, answer));
            }
            return;
        }

        foreach (var kvp in playerAnswers)
        {
            PlayerAnswer playerAnswer = new PlayerAnswer(playerName, kvp.Key, kvp.Value);
            currentRoundData.AddAnswer(playerAnswer);
            Debug.Log($"<color=cyan>Added my answer: {kvp.Key} = '{kvp.Value}'</color>");
        }
    }

    private void StopTimer()
    {
        if (timerCoroutine != null)
        {
            StopCoroutine(timerCoroutine);
            timerCoroutine = null;
        }
        isRoundActive = false;
    }

    public void ForceStopTimer()
    {
        if (timerCoroutine != null)
        {
            StopCoroutine(timerCoroutine);
            timerCoroutine = null;
        }
        isRoundActive = false;
        inputEnabled = false;
        Debug.Log("<color=yellow>⏱ Timer force-stopped!</color>");
    }

    public void TriggerMultiplayerRoundEnd()
    {
        StopTimer();
        Debug.Log("<color=lime>✓ Multiplayer round ending, showing results...</color>");
        OnRoundEnded?.Invoke(currentRoundData);
    }

    public RoundData GetCurrentRoundData()
    {
        return currentRoundData;
    }

    public Dictionary<Category, string> GetPlayerAnswers()
    {
        return new Dictionary<Category, string>(playerAnswers);
    }

    public bool IsInputEnabled()
    {
        return inputEnabled;
    }

    public bool IsCountdownComplete()
    {
        return countdownComplete;
    }

    public float GetTimeRemaining()
    {
        return timeRemaining;
    }

    public bool HasLocalPlayerSubmitted()
    {
        return localPlayerSubmitted;
    }

    public void SubmitAllAnswers()
    {
        if (!inputEnabled) return;
        if (IsOnlineRound && !IsStopCountdown)
        {
            if (playerAnswers.Count < MinimumStopAnswers) return;
            if (!PhotonMatchManager.RequestStop(timeRemaining)) return;
        }
        PlayerPressedDone();
    }

    public void ResetForNewGame()
{
    playerAnswers.Clear();
    currentRoundData = null;
    localPlayerSubmitted = false;
    inputEnabled = false;
    isRoundActive = false;
    
    if (timerCoroutine != null)
    {
        StopCoroutine(timerCoroutine);
        timerCoroutine = null;
    }
    
    Debug.Log("<color=lime>✓ RoundManager reset for new game</color>");
}


}
