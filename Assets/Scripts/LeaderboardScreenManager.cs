using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

/// <summary>
/// Manages the Leaderboard scene UI.
/// Friends tab  — built from the local friends cache (no extra PlayFab call).
/// Global  tab  — fetched from PlayFab GetLeaderboard("TotalXP").
/// </summary>
public class LeaderboardScreenManager : MonoBehaviour
{
    // ─────────────────────────────────────────────
    // Inspector references
    // ─────────────────────────────────────────────

    [Header("Tabs")]
    [SerializeField] private Button friendsTabButton;
    [SerializeField] private Button globalTabButton;

    [Header("Tab Colors")]
    [SerializeField] private Color activeTabColor    = new Color(1f, 0.72f, 0f);
    [SerializeField] private Color inactiveTabColor  = new Color(0.27f, 0.37f, 0.72f);
    [SerializeField] private Color activeTabTextColor   = Color.white;
    [SerializeField] private Color inactiveTabTextColor = Color.white;

    [Header("List")]
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] private GameObject scrollViewObject;   // LeaderboardScrollView GameObject — toggled by loading state
    [SerializeField] private Transform entryContainer;      // Viewport/Content — entries are spawned here
    [SerializeField] private GameObject entryPrefab;

    [Header("Scroll to Self")]
    [SerializeField] private Button scrollToSelfButton;

    [Header("States")]
    [SerializeField] private GameObject loadingPanel;
    [SerializeField] private GameObject emptyPanel;
    [SerializeField] private TextMeshProUGUI emptyText;

    [Header("Bottom Navigation")]
    [SerializeField] private Button homeButton;
    [SerializeField] private GameObject leaderboardNavHighlight;  // SelectedHighlight under LeaderboardButton
    [SerializeField] private GameObject homeNavHighlight;          // SelectedHighlight under HomeButton

    // ─────────────────────────────────────────────
    // Private state
    // ─────────────────────────────────────────────

    private enum Tab { Friends, Global }
    private Tab currentTab = Tab.Friends;

    private readonly List<GameObject> spawnedEntries = new List<GameObject>();
    private int localPlayerEntryIndex = -1;

    // ─────────────────────────────────────────────
    // Lifecycle
    // ─────────────────────────────────────────────

    private void Start()
    {
        // Subscribe BEFORE fetching so callbacks are registered when events fire
        SubscribeToLeaderboardManager();
        SetupButtons();
        SetNavHighlight(isLeaderboard: true);

        // Hide scroll-to-self until we confirm overflow after layout
        if (scrollToSelfButton != null)
            scrollToSelfButton.gameObject.SetActive(false);

        ShowFriendsTab();
    }

    private void OnDestroy()
    {
        UnsubscribeFromLeaderboardManager();
    }

    // ─────────────────────────────────────────────
    // Setup
    // ─────────────────────────────────────────────

    private void SetupButtons()
    {
        friendsTabButton?.onClick.AddListener(ShowFriendsTab);
        globalTabButton?.onClick.AddListener(ShowGlobalTab);
        scrollToSelfButton?.onClick.AddListener(ScrollToLocalPlayer);
        homeButton?.onClick.AddListener(GoHome);
    }

    private void SubscribeToLeaderboardManager()
    {
        if (LeaderboardManager.Instance == null)
        {
            Debug.LogError("<color=red>❌ LeaderboardManager.Instance is null — ensure it lives on PlayFabManagers in Main Menu.</color>");
            // Clear loading state so screen isn't stuck showing nothing
            SetLoading(false);
            ShowEmpty("Could not connect to leaderboard service. Please start from Main Menu.");
            return;
        }
        LeaderboardManager.Instance.OnFriendsLeaderboardLoaded += OnFriendsLoaded;
        LeaderboardManager.Instance.OnGlobalLeaderboardLoaded  += OnGlobalLoaded;
        LeaderboardManager.Instance.OnLeaderboardError         += OnError;
    }

    private void UnsubscribeFromLeaderboardManager()
    {
        if (LeaderboardManager.Instance == null) return;
        LeaderboardManager.Instance.OnFriendsLeaderboardLoaded -= OnFriendsLoaded;
        LeaderboardManager.Instance.OnGlobalLeaderboardLoaded  -= OnGlobalLoaded;
        LeaderboardManager.Instance.OnLeaderboardError         -= OnError;
    }

    // ─────────────────────────────────────────────
    // Bottom nav highlight
    // ─────────────────────────────────────────────

    /// <summary>Shows the SelectedHighlight on the correct nav button.</summary>
    private void SetNavHighlight(bool isLeaderboard)
    {
        if (leaderboardNavHighlight != null) leaderboardNavHighlight.SetActive(isLeaderboard);
        if (homeNavHighlight != null)        homeNavHighlight.SetActive(!isLeaderboard);
    }

    // ─────────────────────────────────────────────
    // Tab switching
    // ─────────────────────────────────────────────

    private void ShowFriendsTab()
    {
        currentTab = Tab.Friends;
        SetTabVisual(friendsTabButton, true);
        SetTabVisual(globalTabButton,  false);
        SetLoading(true);
        LeaderboardManager.Instance?.FetchFriendsLeaderboard();
    }

    private void ShowGlobalTab()
    {
        currentTab = Tab.Global;
        SetTabVisual(globalTabButton,  true);
        SetTabVisual(friendsTabButton, false);
        SetLoading(true);
        _ = LeaderboardManager.Instance?.FetchGlobalLeaderboard();
    }

    private void SetTabVisual(Button tab, bool isActive)
    {
        if (tab == null) return;

        var img = tab.GetComponent<Image>();
        if (img != null)
            img.color = isActive ? activeTabColor : inactiveTabColor;

        var label = tab.GetComponentInChildren<TextMeshProUGUI>();
        if (label != null)
            label.color = isActive ? activeTabTextColor : inactiveTabTextColor;
    }

    // ─────────────────────────────────────────────
    // Leaderboard callbacks
    // ─────────────────────────────────────────────

    private void OnFriendsLoaded(List<LeaderboardEntry> entries)
    {
        SetLoading(false);
        PopulateList(entries, "No friends yet — add some friends to see them here!");
    }

    private void OnGlobalLoaded(List<LeaderboardEntry> entries)
    {
        SetLoading(false);
        PopulateList(entries, "No global rankings yet. Play some matches to appear!");
    }

    private void OnError(string message)
    {
        SetLoading(false);
        ShowEmpty(message);
        Debug.LogError($"<color=red>❌ Leaderboard error: {message}</color>");
    }

    // ─────────────────────────────────────────────
    // List population
    // ─────────────────────────────────────────────

    private void PopulateList(List<LeaderboardEntry> entries, string emptyMessage)
    {
        ClearList();

        if (entries == null || entries.Count == 0)
        {
            ShowEmpty(emptyMessage);
            return;
        }

        HideEmpty();
        localPlayerEntryIndex = -1;

        for (int i = 0; i < entries.Count; i++)
        {
            GameObject go = Instantiate(entryPrefab, entryContainer);
            go.SetActive(true);
            var ui = go.GetComponent<LeaderboardEntryUI>();
            ui?.Populate(entries[i]);
            spawnedEntries.Add(go);

            if (entries[i].isLocalPlayer)
                localPlayerEntryIndex = i;
        }

        // Reset scroll to top
        if (scrollRect != null)
            scrollRect.verticalNormalizedPosition = 1f;

        // Wait one frame for LayoutGroup to rebuild, then decide whether the
        // scroll-to-self button is needed (only when content actually overflows)
        StartCoroutine(CheckScrollOverflow());
    }

    private void ClearList()
    {
        foreach (var go in spawnedEntries)
        {
            if (go != null) Destroy(go);
        }
        spawnedEntries.Clear();
        localPlayerEntryIndex = -1;

        if (scrollToSelfButton != null)
            scrollToSelfButton.gameObject.SetActive(false);
    }

    // ─────────────────────────────────────────────
    // Scroll overflow check (Problem 2 fix)
    // ─────────────────────────────────────────────

    /// <summary>
    /// Waits one frame for Unity's layout system to compute sizes, then shows
    /// the scroll-to-self chevron only when content height exceeds viewport height
    /// AND the local player is not already in view at the top.
    /// </summary>
    private IEnumerator CheckScrollOverflow()
    {
        // Wait for end of frame so ContentSizeFitter has rebuilt
        yield return new WaitForEndOfFrame();

        if (scrollRect == null || scrollToSelfButton == null) yield break;

        RectTransform content  = scrollRect.content;
        RectTransform viewport = scrollRect.viewport;

        if (content == null || viewport == null) yield break;

        bool contentOverflows = content.rect.height > viewport.rect.height;

        // Only show if there is something to scroll to
        bool show = contentOverflows && localPlayerEntryIndex >= 0;
        scrollToSelfButton.gameObject.SetActive(show);
    }

    // ─────────────────────────────────────────────
    // Scroll to local player
    // ─────────────────────────────────────────────

    private void ScrollToLocalPlayer()
    {
        if (localPlayerEntryIndex < 0 || spawnedEntries.Count <= 1 || scrollRect == null)
            return;

        float normalizedPos = 1f - (float)localPlayerEntryIndex / (spawnedEntries.Count - 1);
        scrollRect.verticalNormalizedPosition = Mathf.Clamp01(normalizedPos);
    }

    // ─────────────────────────────────────────────
    // Loading / Empty state
    // ─────────────────────────────────────────────

    private void SetLoading(bool isLoading)
    {
        if (loadingPanel != null)    loadingPanel.SetActive(isLoading);
        if (scrollViewObject != null) scrollViewObject.SetActive(!isLoading);
        if (emptyPanel != null && isLoading) emptyPanel.SetActive(false);
        if (scrollToSelfButton != null && isLoading)
            scrollToSelfButton.gameObject.SetActive(false);
    }

    private void ShowEmpty(string message)
    {
        if (emptyPanel != null) emptyPanel.SetActive(true);
        if (emptyText != null)  emptyText.text = message;
    }

    private void HideEmpty()
    {
        if (emptyPanel != null) emptyPanel.SetActive(false);
    }

    // ─────────────────────────────────────────────
    // Navigation
    // ─────────────────────────────────────────────

    private void GoHome()
    {
        SetNavHighlight(isLeaderboard: false);

        if (SceneTransitionManager.Instance != null)
            SceneTransitionManager.Instance.LoadScene("Main Menu");
        else
            SceneManager.LoadScene("Main Menu");
    }
}

