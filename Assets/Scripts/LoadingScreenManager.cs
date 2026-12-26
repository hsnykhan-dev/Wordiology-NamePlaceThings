using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Linq;
using Photon.Pun;
using Photon.Realtime;

public class LoadingScreenManager : MonoBehaviourPunCallbacks
{
    [Header("Player VS UI")]
    [SerializeField] private TextMeshProUGUI player1UsernameText;
    [SerializeField] private Image player1AvatarImage;
    [SerializeField] private AvatarDisplay player1AvatarDisplay;
    [SerializeField] private TextMeshProUGUI player1RankText;
    
    [SerializeField] private TextMeshProUGUI player2UsernameText;
    [SerializeField] private Image player2AvatarImage;
    [SerializeField] private AvatarDisplay player2AvatarDisplay;
    [SerializeField] private TextMeshProUGUI player2RankText;

    [Header("UI References")]
    [SerializeField] private TextMeshProUGUI selectingAlphabetText;
    [SerializeField] private TextMeshProUGUI challengeReadyText;
    [SerializeField] private TextMeshProUGUI selectedLetterText;
    [SerializeField] private TextMeshProUGUI generatingCategoriesText;
    [SerializeField] private Transform iconContainer;
    [SerializeField] private Image iconPrefab;
    [SerializeField] private TextMeshProUGUI randomMessageText;
    [SerializeField] private TextMeshProUGUI tipText;
    [SerializeField] private Image transitionFadePanel;

    [Header("Settings")]
    [SerializeField] private float letterSelectionDuration = 1.5f;
    [SerializeField] private float textFadeDuration = 0.5f;
    [SerializeField] private float iconAppearDelay = 0.2f;
    [SerializeField] private float typingSpeed = 0.05f;
    [SerializeField] private float minimumLoadingTime = 3f;
    [SerializeField] private float sceneFadeOutDuration = 0.5f;
    [SerializeField] private string gameSceneName = "Game Screen";

    private string fullRandomMessage;
    private string gameMode;
    private string difficulty;
    private int playerCount;
    
    private bool gameDataSynced = false;
    private char syncedLetter = '\0';
    private List<Category> syncedCategories = new List<Category>();

    private void Start()
    {
        LoadGameSettings();
        SetupPlayerProfiles();
        SetupCategories();
        
        challengeReadyText.gameObject.SetActive(false);
        generatingCategoriesText.gameObject.SetActive(false);
        randomMessageText.gameObject.SetActive(false);
        
        if (transitionFadePanel != null)
        {
            Color fadeColor = transitionFadePanel.color;
            fadeColor.a = 0f;
            transitionFadePanel.color = fadeColor;
            transitionFadePanel.gameObject.SetActive(false);
        }
        
        ShowTip();
        StartCoroutine(LoadingSequence());
    }

    public override void OnRoomPropertiesUpdate(ExitGames.Client.Photon.Hashtable propertiesThatChanged)
    {
        base.OnRoomPropertiesUpdate(propertiesThatChanged);
        
        if (gameMode == "Friend" || gameMode == "World")
        {
            if (propertiesThatChanged.ContainsKey("Letter") || propertiesThatChanged.ContainsKey("Categories") || propertiesThatChanged.ContainsKey("GameDataReady"))
            {
                Debug.Log($"<color=magenta>🔔 Room properties updated! Keys: {string.Join(", ", propertiesThatChanged.Keys)}</color>");
                
                if (PhotonMatchStateController.Instance != null && PhotonMatchStateController.Instance.TryGetSyncedGameData(out char letter, out List<Category> categories))
                {
                    syncedLetter = letter;
                    syncedCategories = new List<Category>(categories);
                    gameDataSynced = true;
                    
                    Debug.Log($"<color=lime>✓✓✓ Game data synced via callback: Letter={letter}, Categories={categories.Count}</color>");
                    
                    string catNames = string.Join(", ", categories);
                    Debug.Log($"<color=lime>✓ Synced categories are: {catNames}</color>");
                }
            }
        }
    }

    private void LoadGameSettings()
    {
        gameMode = PlayerPrefs.GetString("GameMode", "AI");
        difficulty = PlayerPrefs.GetString("Difficulty", "Easy");
        playerCount = PlayerPrefs.GetInt("PlayerCount", 2);
        
        Debug.Log($"Loading game: Mode={gameMode}, Difficulty={difficulty}, Players={playerCount}");
    }

    private async void SetupPlayerProfiles()
    {
        if (player1UsernameText != null && PlayFabAuthManager.Instance != null && PlayFabAuthManager.Instance.IsAuthenticated)
        {
            try
            {
                string username = PlayFabAuthManager.Instance.Username ?? "PLAYER";
                player1UsernameText.text = username.ToUpper();

                var stats = PlayFabDataManager.Instance.GetCurrentStats();
                if (stats != null && player1RankText != null)
                {
                    player1RankText.text = $"{stats.rank} {stats.rankTier}";
                }
                else if (player1RankText != null)
                {
                    player1RankText.text = "Bronze 1";
                }
                
                if (player1AvatarDisplay != null)
                {
                    player1AvatarDisplay.LoadPlayerAvatar();
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"Could not load player profile: {e.Message}");
                player1UsernameText.text = "PLAYER";
                if (player1RankText != null) player1RankText.text = "Bronze 1";
            }
        }
        else
        {
            if (player1UsernameText != null) player1UsernameText.text = "PLAYER";
            if (player1RankText != null) player1RankText.text = "Bronze 1";
        }
        
        if (gameMode == "AI")
        {
            if (playerCount == 4)
            {
                if (player2UsernameText != null) player2UsernameText.text = "AI BOTS x 3";
                if (player2RankText != null) player2RankText.gameObject.SetActive(false);
                if (player2AvatarDisplay != null) player2AvatarDisplay.SetAvatar("DefaultAvatar");
            }
            else
            {
                if (player2UsernameText != null) player2UsernameText.text = "AI";
                if (player2RankText != null) player2RankText.gameObject.SetActive(false);
                if (player2AvatarDisplay != null) player2AvatarDisplay.SetAvatar("DefaultAvatar");
            }
        }
        else if (gameMode == "Friend" || gameMode == "World")
        {
            string opponentName = "OPPONENT";
            string opponentRank = "Bronze 1";
            string opponentAvatarName = "DefaultAvatar";
            string opponentId = PlayerPrefs.GetString("OpponentId", "");
            
            if (PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom.PlayerCount >= 2)
            {
                foreach (var player in PhotonNetwork.PlayerList)
                {
                    if (!player.IsLocal)
                    {
                        opponentName = player.NickName.ToUpper();
                        
                        if (player.CustomProperties.ContainsKey("AvatarName"))
                        {
                            opponentAvatarName = player.CustomProperties["AvatarName"].ToString();
                        }
                        
                        Debug.Log($"<color=lime>✓ Found opponent in Photon room: {opponentName}, avatar: {opponentAvatarName}</color>");
                        break;
                    }
                }
            }
            
            if (!string.IsNullOrEmpty(opponentId) && PlayFabFriendsManager.Instance != null)
            {
                try
                {
                    var friendsList = PlayFabFriendsManager.Instance.GetFriendsList();
                    var opponentFriend = friendsList.Find(f => f.playFabId == opponentId);
                    
                    if (opponentFriend != null)
                    {
                        opponentName = opponentFriend.username.ToUpper();
                        opponentRank = $"{opponentFriend.rank} {opponentFriend.rankTier}";
                        Debug.Log($"<color=lime>✓ Found opponent in friends list: {opponentName}</color>");
                    }
                    else
                    {
                        Debug.Log($"<color=yellow>Opponent not in friends list, using Photon nickname: {opponentName}</color>");
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"Could not load opponent from friends: {e.Message}. Using Photon nickname: {opponentName}");
                }
            }
            else
            {
                Debug.Log($"<color=yellow>No OpponentId in PlayerPrefs, using Photon nickname: {opponentName}</color>");
            }
            
            if (player2UsernameText != null) player2UsernameText.text = opponentName;
            if (player2RankText != null) player2RankText.text = opponentRank;
            
            if (player2AvatarDisplay != null)
            {
                if (!string.IsNullOrEmpty(opponentAvatarName) && opponentAvatarName != "DefaultAvatar")
                {
                    player2AvatarDisplay.SetAvatar(opponentAvatarName);
                }
                else if (!string.IsNullOrEmpty(opponentId))
                {
                    player2AvatarDisplay.LoadAvatarFromPlayFabId(opponentId);
                }
                else
                {
                    player2AvatarDisplay.SetAvatar("DefaultAvatar");
                }
            }
        }
    }

    private void SetupCategories()
    {
        if (gameMode != "Friend" && gameMode != "World")
        {
            GenerateAndSetCategories();
        }
    }

    private void GenerateAndSetCategories()
    {
        Difficulty selected = ParseDifficulty(difficulty);
        DifficultySettings.SetDifficulty(selected);
        DifficultySettings.SetCategories(DifficultySettings.GetRoundCategories(selected));
    }

    private Difficulty ParseDifficulty(string difficultyStr)
    {
        switch (difficultyStr.ToLower())
        {
            case "easy": return Difficulty.Easy;
            case "medium": return Difficulty.Medium;
            case "hard": return Difficulty.Hard;
            default: return Difficulty.Easy;
        }
    }

    private void ShowTip()
    {
        if (LoadingTipsDatabase.Instance != null)
        {
            tipText.text = LoadingTipsDatabase.Instance.GetRandomTip();
        }
        
        tipText.gameObject.SetActive(true);
    }

    private IEnumerator LoadingSequence()
    {
        float startTime = Time.time;

        if (gameMode == "Friend" || gameMode == "World")
        {
            Debug.Log("<color=cyan>⏳ Waiting for game data to sync from Master Client...</color>");
            
            float timeout = 10f;
            float elapsed = 0f;
            
            while (!gameDataSynced && elapsed < timeout)
            {
                yield return new WaitForSeconds(0.1f);
                elapsed += 0.1f;
                
                if (PhotonMatchStateController.Instance != null && PhotonMatchStateController.Instance.TryGetSyncedGameData(out char letter, out List<Category> categories))
                {
                    syncedLetter = letter;
                    syncedCategories = new List<Category>(categories);
                    gameDataSynced = true;
                    
                    Debug.Log($"<color=lime>✓ Game data synced during wait: Letter={letter}, Categories={categories.Count}</color>");
                    break;
                }
            }
            
            if (!gameDataSynced)
            {
                Debug.LogError("<color=red>⚠ TIMEOUT: Game data not synced after 10s!</color>");
            }
            else
            {
                Debug.Log($"<color=lime>✓✓✓ Game data confirmed ready. Proceeding with loading sequence...</color>");
            }
        }

        yield return StartCoroutine(SelectAlphabetAnimation());
        
        yield return StartCoroutine(FadeOutAndShowReady());
        
        yield return StartCoroutine(ShowCategoryIcons());
        
        yield return StartCoroutine(ShowRandomMessageWithTypingEffect());

        float elapsedTime = Time.time - startTime;
        if (elapsedTime < minimumLoadingTime)
        {
            yield return new WaitForSeconds(minimumLoadingTime - elapsedTime);
        }

        yield return StartCoroutine(FadeToGameScreen());
    }

    private IEnumerator FadeToGameScreen()
    {
        if (gameMode == "Friend" || gameMode == "World")
        {
            if (PhotonMatchStateController.Instance != null && PhotonNetwork.IsMasterClient)
            {
                Debug.Log("<color=cyan>🎮 MASTER: Loading complete, setting MatchState to Playing...</color>");
                PhotonMatchStateController.Instance.StartMatch();
            }
            else
            {
                Debug.Log("<color=cyan>⏳ CLIENT: Loading complete, waiting for Playing state...</color>");
            }
        }
        
        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.FadeOut(sceneFadeOutDuration);
            yield return new WaitForSeconds(sceneFadeOutDuration);
            
            AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(gameSceneName, LoadSceneMode.Single);
            asyncLoad.allowSceneActivation = true;
            
            while (!asyncLoad.isDone)
            {
                yield return null;
            }
        }
        else
        {
            if (transitionFadePanel != null)
            {
                transitionFadePanel.gameObject.SetActive(true);
                float elapsed = 0f;
                Color fadeColor = transitionFadePanel.color;
                
                while (elapsed < sceneFadeOutDuration)
                {
                    fadeColor.a = Mathf.Lerp(0f, 1f, elapsed / sceneFadeOutDuration);
                    transitionFadePanel.color = fadeColor;
                    elapsed += Time.deltaTime;
                    yield return null;
                }
                
                fadeColor.a = 1f;
                transitionFadePanel.color = fadeColor;
            }

            AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(gameSceneName, LoadSceneMode.Single);
            asyncLoad.allowSceneActivation = true;
            
            while (!asyncLoad.isDone)
            {
                yield return null;
            }
        }
    }

    private IEnumerator SelectAlphabetAnimation()
{
    selectingAlphabetText.gameObject.SetActive(true);
    selectedLetterText.gameObject.SetActive(true);
    selectedLetterText.color = Color.white;

    char finalLetter = '\0';
    
    if ((gameMode == "Friend" || gameMode == "World") && PhotonMatchStateController.Instance != null)
    {
        Debug.Log("<color=cyan>═══ MULTIPLAYER: Reading pre-generated game data ═══</color>");
        
        if (PhotonMatchStateController.Instance.TryGetSyncedGameData(out char letter, out List<Category> categories))
        {
            finalLetter = letter;
            
            AlphabetManager.SetSelectedLetter(finalLetter);
            DifficultySettings.SetDifficulty(ParseDifficulty(difficulty));
            DifficultySettings.SetCategories(categories);
            
            string catNames = string.Join(", ", categories);
            Debug.Log($"<color=lime>✓✓✓ Loaded synced game data! Letter={finalLetter}, Categories={categories.Count}: {catNames}</color>");
        }
        else
        {
            Debug.LogError("<color=red>⚠ CRITICAL: Failed to read synced data! This should never happen.</color>");
            GenerateAndSetCategories();
            finalLetter = AlphabetManager.SelectPlayableLetter(DifficultySettings.GetCurrentCategories());
        }
    }
    else
    {
        Debug.Log("<color=cyan>Solo/AI mode - generating local data</color>");
        GenerateAndSetCategories();
        finalLetter = AlphabetManager.SelectPlayableLetter(DifficultySettings.GetCurrentCategories());
    }

    float elapsed = 0f;
    string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
    
    while (elapsed < letterSelectionDuration)
    {
        char randomLetter = alphabet[Random.Range(0, alphabet.Length)];
        selectedLetterText.text = randomLetter.ToString();
        elapsed += 0.1f;
        yield return new WaitForSeconds(0.1f);
    }

    selectedLetterText.text = finalLetter.ToString();
    selectedLetterText.color = new Color(1f, 0.84f, 0f);
    
    Debug.Log($"<color=lime>✓ Displaying selected letter: {finalLetter}</color>");
    
    yield return new WaitForSeconds(2f);
    
    selectingAlphabetText.gameObject.SetActive(false);
}


    private IEnumerator FadeOutAndShowReady()
    {
        CanvasGroup selectingGroup = selectingAlphabetText.gameObject.GetComponent<CanvasGroup>();
        if (selectingGroup == null)
        {
            selectingGroup = selectingAlphabetText.gameObject.AddComponent<CanvasGroup>();
        }

        float elapsed = 0f;
        while (elapsed < textFadeDuration)
        {
            selectingGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / textFadeDuration);
            elapsed += Time.deltaTime;
            yield return null;
        }
        selectingGroup.alpha = 0f;
        selectingAlphabetText.gameObject.SetActive(false);

        challengeReadyText.gameObject.SetActive(true);
        CanvasGroup readyGroup = challengeReadyText.gameObject.GetComponent<CanvasGroup>();
        if (readyGroup == null)
        {
            readyGroup = challengeReadyText.gameObject.AddComponent<CanvasGroup>();
        }
        readyGroup.alpha = 0f;

        elapsed = 0f;
        while (elapsed < textFadeDuration)
        {
            readyGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / textFadeDuration);
            elapsed += Time.deltaTime;
            yield return null;
        }
        readyGroup.alpha = 1f;

        yield return new WaitForSeconds(0.5f);
    }

    private IEnumerator ShowCategoryIcons()
    {
        if (generatingCategoriesText != null)
        {
            generatingCategoriesText.gameObject.SetActive(true);
        }

        List<Category> activeCategories = DifficultySettings.GetCurrentCategories();
        CategoryIconMapper mapper = CategoryIconMapper.Instance;
        if (mapper == null || iconPrefab == null || iconContainer == null)
        {
            Debug.LogWarning("Category icon preview is unavailable; continuing to the game.");
            yield break;
        }

        List<Sprite> icons = mapper.GetIcons(activeCategories);

        foreach (Sprite icon in icons)
        {
            if (icon != null)
            {
                Image iconImage = Instantiate(iconPrefab, iconContainer);
                iconImage.sprite = icon;
                iconImage.preserveAspect = true;
                iconImage.SetNativeSize();
                iconImage.gameObject.SetActive(true);
                
                CanvasGroup iconGroup = iconImage.gameObject.GetComponent<CanvasGroup>();
                if (iconGroup == null)
                {
                    iconGroup = iconImage.gameObject.AddComponent<CanvasGroup>();
                }
                iconGroup.alpha = 0f;
                
                StartCoroutine(FadeInIcon(iconGroup, textFadeDuration));
                
                yield return new WaitForSeconds(iconAppearDelay);
            }
        }

        yield return new WaitForSeconds(0.5f);
    }

    private IEnumerator FadeInIcon(CanvasGroup iconGroup, float duration)
    {
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            iconGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / duration);
            elapsed += Time.deltaTime;
            yield return null;
        }
        
        iconGroup.alpha = 1f;
    }

    private IEnumerator ShowRandomMessageWithTypingEffect()
    {
        if (LoadingTipsDatabase.Instance != null)
        {
            fullRandomMessage = LoadingTipsDatabase.Instance.GetRandomMessage();
        }
        else
        {
            fullRandomMessage = "Loading...";
        }

        randomMessageText.text = "";
        randomMessageText.gameObject.SetActive(true);

        foreach (char letter in fullRandomMessage)
        {
            randomMessageText.text += letter;
            yield return new WaitForSeconds(typingSpeed);
        }

        yield return new WaitForSeconds(0.3f);
    }
}
