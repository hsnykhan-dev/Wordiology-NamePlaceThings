using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manages the Mission/Tasks screen:
/// tab switching, card population, countdown timer, and Claim All logic.
/// </summary>
public class TaskScreenManager : MonoBehaviour
{
    [Header("Tabs")]
    [SerializeField] private Button    dailyTasksTab;
    [SerializeField] private Button    mainTasksTab;
    [SerializeField] private Image     dailyTabImage;
    [SerializeField] private Image     mainTabImage;
    [SerializeField] private Color     activeTabColor   = new Color(1.00f, 0.70f, 0.10f, 1f); // yellow
    [SerializeField] private Color     inactiveTabColor = new Color(0.25f, 0.40f, 0.75f, 1f); // blue

    [Header("Panels")]
    [SerializeField] private GameObject dailyTasksPanel;
    [SerializeField] private GameObject mainTasksPanel;

    [Header("Daily Tasks Content")]
    [SerializeField] private TaskCardUI  taskCardPrefab;
    [SerializeField] private Transform   dailyTasksContent;
    [SerializeField] private TextMeshProUGUI countdownText;

    [Header("Main Tasks Placeholder")]
    [SerializeField] private TextMeshProUGUI mainTasksComingSoonText;

    [Header("Claim All")]
    [SerializeField] private Button claimAllButton;
    [SerializeField] private Image  claimAllButtonImage;
    [SerializeField] private Color  claimAllActiveColor  = new Color(1.00f, 0.70f, 0.10f, 1f);
    [SerializeField] private Color  claimAllClaimedColor = new Color(0.55f, 0.55f, 0.55f, 1f);

    [Header("Navigation")]
    [SerializeField] private Button homeButton;

    // ── Private state ──────────────────────────────────────────────────────────
    private readonly List<TaskCardUI> spawnedCards = new List<TaskCardUI>();
    private Coroutine                 countdownCoroutine;

    // ── Unity lifecycle ────────────────────────────────────────────────────────

    private void Start()
    {
        dailyTasksTab?.onClick.AddListener(() => SwitchTab(showDaily: true));
        mainTasksTab?.onClick.AddListener(()  => SwitchTab(showDaily: false));
        claimAllButton?.onClick.AddListener(OnClaimAllClicked);
        homeButton?.onClick.AddListener(OnHomeClicked);

        SwitchTab(showDaily: true);

        if (TaskManager.Instance == null)
        {
            Debug.LogWarning("<color=yellow>⚠️ TaskManager not found. Waiting for init...</color>");
            StartCoroutine(WaitForTaskManager());
            return;
        }

        BindAndPopulate();
    }

    private void OnDestroy()
    {
        if (TaskManager.Instance != null)
        {
            TaskManager.Instance.OnProgressUpdated -= RefreshUI;
            TaskManager.Instance.OnTaskClaimed     -= OnTaskClaimed;
        }

        if (countdownCoroutine != null) StopCoroutine(countdownCoroutine);
    }

    // ── Initialization ─────────────────────────────────────────────────────────

    private IEnumerator WaitForTaskManager()
    {
        float elapsed = 0f;
        while (TaskManager.Instance == null && elapsed < 10f)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (TaskManager.Instance != null)
            BindAndPopulate();
        else
            Debug.LogError("<color=red>❌ TaskManager never appeared in Tasks scene.</color>");
    }

    private void BindAndPopulate()
    {
        TaskManager.Instance.OnProgressUpdated += RefreshUI;
        TaskManager.Instance.OnTaskClaimed     += OnTaskClaimed;

        if (!TaskManager.Instance.IsInitialized)
            StartCoroutine(WaitForInit());
        else
            PopulateDailyTasks();

        countdownCoroutine = StartCoroutine(CountdownCoroutine());
    }

    private IEnumerator WaitForInit()
    {
        while (!TaskManager.Instance.IsInitialized)
            yield return null;

        PopulateDailyTasks();
    }

    // ── Tab Switching ──────────────────────────────────────────────────────────

    private void SwitchTab(bool showDaily)
    {
        if (dailyTasksPanel != null) dailyTasksPanel.SetActive(showDaily);
        if (mainTasksPanel  != null) mainTasksPanel.SetActive(!showDaily);

        if (dailyTabImage != null) dailyTabImage.color = showDaily  ? activeTabColor : inactiveTabColor;
        if (mainTabImage  != null) mainTabImage.color  = !showDaily ? activeTabColor : inactiveTabColor;
    }

    // ── Card Population ────────────────────────────────────────────────────────

    private void PopulateDailyTasks()
    {
        // Clear previous cards
        foreach (Transform child in dailyTasksContent)
            Destroy(child.gameObject);
        spawnedCards.Clear();

        List<TaskDefinition> defs = TaskManager.Instance.GetDailyTaskDefinitions();

        foreach (TaskDefinition def in defs)
        {
            if (def == null) continue;

            TaskCardUI card     = Instantiate(taskCardPrefab, dailyTasksContent);
            TaskProgressData progress = TaskManager.Instance.GetProgress(def.taskId);
            card.Setup(def, progress, OnCardClaimed);
            spawnedCards.Add(card);
        }

        RefreshClaimAllButton();
    }

    // ── UI Refresh ─────────────────────────────────────────────────────────────

    private void RefreshUI()
    {
        List<TaskDefinition> defs = TaskManager.Instance.GetDailyTaskDefinitions();

        for (int i = 0; i < spawnedCards.Count && i < defs.Count; i++)
        {
            TaskProgressData progress = TaskManager.Instance.GetProgress(defs[i].taskId);
            spawnedCards[i].RefreshState(progress);
        }

        RefreshClaimAllButton();
    }

    private void RefreshClaimAllButton()
    {
        if (TaskManager.Instance == null) return;

        bool anyClaimable = false;
        foreach (TaskDefinition def in TaskManager.Instance.GetDailyTaskDefinitions())
        {
            if (def == null) continue;
            if (TaskManager.Instance.GetProgress(def.taskId).IsClaimable(def.targetCount))
            {
                anyClaimable = true;
                break;
            }
        }

        if (claimAllButton      != null) claimAllButton.interactable   = anyClaimable;
        if (claimAllButtonImage != null) claimAllButtonImage.color     = anyClaimable
            ? claimAllActiveColor
            : claimAllClaimedColor;
    }

    // ── Claim All ──────────────────────────────────────────────────────────────

    private async void OnClaimAllClicked()
    {
        if (TaskManager.Instance == null) return;

        // Disable immediately to prevent double-tap
        if (claimAllButton != null) claimAllButton.interactable = false;

        await TaskManager.Instance.ClaimAllAsync();

        // RefreshUI is triggered via OnProgressUpdated, but call explicitly for safety
        RefreshUI();
    }

    // ── Claim Callbacks ────────────────────────────────────────────────────────

    private void OnCardClaimed(string taskId)
    {
        RefreshClaimAllButton();
    }

    private void OnTaskClaimed(string taskId)
    {
        RefreshClaimAllButton();
    }

    // ── Countdown ─────────────────────────────────────────────────────────────

    private IEnumerator CountdownCoroutine()
    {
        while (true)
        {
            if (TaskManager.Instance != null && countdownText != null)
            {
                long seconds = TaskManager.Instance.GetSecondsUntilReset();
                TimeSpan ts  = TimeSpan.FromSeconds(seconds);
                countdownText.text = $"New Daily Tasks in : {ts.Hours:D2}:{ts.Minutes:D2}:{ts.Seconds:D2}";
            }

            yield return new WaitForSeconds(1f);
        }
    }

    // ── Navigation ─────────────────────────────────────────────────────────────

    private void OnHomeClicked()
    {
        SceneTransitionManager.Instance?.LoadScene("Main Menu");
    }
}
