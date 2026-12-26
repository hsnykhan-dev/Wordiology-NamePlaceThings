using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using TMPro;

public class FriendInviteNotificationUI : MonoBehaviour
{
    public static FriendInviteNotificationUI Instance { get; private set; }

    [Header("Panel")]
    [SerializeField] private GameObject notificationPanel;

    [Header("Sender Info")]
    [SerializeField] private Image senderAvatarImage;
    [SerializeField] private TextMeshProUGUI senderUsernameText;
    [SerializeField] private TextMeshProUGUI senderRankText;
    [SerializeField] private TextMeshProUGUI messageText;

    [Header("Buttons")]
    [SerializeField] private Button acceptButton;
    [SerializeField] private Button rejectButton;

    private GameInvite currentInvite;
    private bool isSubscribed;
    private Coroutine subscribeRetryCoroutine;

    private const string GAME_SCENE_2P = "Game Screen 1vs1";
    private const string GAME_SCENE_4P = "Game Screen";
    private const string LOADING_SCENE = "Loading Screen";

    // -------------------------------------------------------------------------

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        notificationPanel?.SetActive(false);
        acceptButton?.onClick.AddListener(OnAcceptClicked);
        rejectButton?.onClick.AddListener(OnRejectClicked);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        TrySubscribe();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        Unsubscribe();

        if (subscribeRetryCoroutine != null)
        {
            StopCoroutine(subscribeRetryCoroutine);
            subscribeRetryCoroutine = null;
        }
    }

    // -------------------------------------------------------------------------

    /// <summary>Shows the incoming friend invite notification.</summary>
    public void ShowInvite(GameInvite invite)
    {
        if (IsInGameScene())
        {
            Debug.Log("<color=yellow>FriendInviteNotificationUI: In-game scene — ignoring notification</color>");
            return;
        }

        if (invite == null)
        {
            Debug.LogError("<color=red>FriendInviteNotificationUI: ShowInvite called with null invite</color>");
            return;
        }

        currentInvite = invite;
        PopulateUI(invite);
        notificationPanel?.SetActive(true);
        WordiologyCanvas.Lift(notificationPanel);

        Debug.Log($"<color=lime>✓ FriendInviteNotificationUI: Showing invite from '{invite.senderUsername}'</color>");
    }

    /// <summary>Hides the notification panel and clears the current invite.</summary>
    public void HideNotification()
    {
        currentInvite = null;
        notificationPanel?.SetActive(false);
    }

    // -------------------------------------------------------------------------

    private void TrySubscribe()
    {
        if (isSubscribed)
            return;

        if (PlayFabInviteManager.Instance != null)
        {
            PlayFabInviteManager.Instance.OnGameInviteReceived += OnInviteReceived;
            isSubscribed = true;
            Debug.Log("<color=cyan>✓ FriendInviteNotificationUI: Subscribed to PlayFabInviteManager.OnGameInviteReceived</color>");
        }
        else if (subscribeRetryCoroutine == null)
        {
            subscribeRetryCoroutine = StartCoroutine(RetrySubscribeCoroutine());
        }
    }

    private void Unsubscribe()
    {
        if (!isSubscribed)
            return;

        if (PlayFabInviteManager.Instance != null)
            PlayFabInviteManager.Instance.OnGameInviteReceived -= OnInviteReceived;

        isSubscribed = false;
    }

    private IEnumerator RetrySubscribeCoroutine()
    {
        while (!isSubscribed)
        {
            yield return null;

            if (PlayFabInviteManager.Instance != null)
            {
                PlayFabInviteManager.Instance.OnGameInviteReceived += OnInviteReceived;
                isSubscribed = true;
                Debug.Log("<color=cyan>✓ FriendInviteNotificationUI: Subscribed after retry</color>");
            }
        }

        subscribeRetryCoroutine = null;
    }

    private void OnInviteReceived(GameInvite invite) => ShowInvite(invite);

    private void PopulateUI(GameInvite invite)
    {
        if (senderUsernameText != null)
            senderUsernameText.text = invite.senderUsername;

        if (senderRankText != null)
            senderRankText.text = string.IsNullOrEmpty(invite.senderRank)
                ? string.Empty
                : $"{invite.senderRank} {invite.senderRankTier}";

        if (messageText != null)
        {
            string mode = invite.playerCount > 2 ? $"{invite.playerCount}-Player" : "2-Player";
            messageText.text = invite.bestOfThree
                ? $"Invites you to Best of 3 • {invite.difficulty}"
                : $"Invites you to a {mode} {invite.difficulty} match!";
        }

        LoadSenderAvatar(invite);
    }

    private void LoadSenderAvatar(GameInvite invite)
    {
        if (senderAvatarImage == null || AvatarManager.Instance == null)
            return;

        string cachedName = AvatarManager.Instance.GetCachedPlayerAvatar(invite.senderId);
        if (!string.IsNullOrEmpty(cachedName) && cachedName != "DefaultAvatar")
        {
            ApplyAvatarSprite(cachedName);
            return;
        }

        AvatarManager.Instance.FetchPlayerAvatar(
            invite.senderId,
            avatarName => ApplyAvatarSprite(avatarName),
            () => ApplyAvatarSprite("DefaultAvatar")
        );
    }

    private void ApplyAvatarSprite(string avatarName)
    {
        if (senderAvatarImage == null || AvatarManager.Instance == null)
            return;

        Sprite sprite = AvatarManager.Instance.LoadAvatarSprite(avatarName);
        if (sprite != null)
        {
            senderAvatarImage.sprite = sprite;
            senderAvatarImage.preserveAspect = true;
            senderAvatarImage.color = Color.white;
        }
        else
        {
            Debug.LogWarning($"<color=yellow>FriendInviteNotificationUI: Avatar sprite not found — {avatarName}</color>");
        }
    }

    private void OnAcceptClicked()
    {
        if (currentInvite == null)
        {
            Debug.LogError("<color=red>FriendInviteNotificationUI: Accept clicked but no invite pending</color>");
            return;
        }

        Debug.Log($"<color=lime>✓ Accepting invite from {currentInvite.senderUsername}</color>");

        GameInvite inviteToAccept = currentInvite;
        HideNotification();

        if (PlayFabInviteManager.Instance != null)
            PlayFabInviteManager.Instance.AcceptInvite(inviteToAccept);
        else
            Debug.LogError("<color=red>❌ PlayFabInviteManager.Instance is null — cannot accept</color>");
    }

    private void OnRejectClicked()
    {
        if (currentInvite == null)
            return;

        Debug.Log($"<color=yellow>Rejecting invite from {currentInvite.senderUsername}</color>");

        GameInvite inviteToReject = currentInvite;
        HideNotification();

        PlayFabInviteManager.Instance?.RejectInvite(inviteToReject);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == GAME_SCENE_2P || scene.name == GAME_SCENE_4P || scene.name == LOADING_SCENE)
            HideNotification();
    }

    private bool IsInGameScene()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        return sceneName == GAME_SCENE_2P || sceneName == GAME_SCENE_4P || sceneName == LOADING_SCENE;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
