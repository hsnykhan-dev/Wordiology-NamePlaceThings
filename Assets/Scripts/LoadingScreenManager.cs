using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LoadingScreenManager : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI matchTitle;
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private GameObject letterPanel;
    [SerializeField] private TextMeshProUGUI selectedLetterText;
    [SerializeField] private Image transitionFadePanel;

    [SerializeField] private float letterPreviewDuration = 1.4f;
    [SerializeField] private float sceneFadeOutDuration = 0.5f;
    [SerializeField] private string gameSceneName = "Game Screen";

    private static bool practiceRequested;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetPracticeRequest()
    {
        practiceRequested = false;
    }

    internal static void LoadPractice(string sceneName = "Loading Screen")
    {
        var transition = SceneTransitionManager.Instance;
        if (transition != null)
        {
            transition.LoadScene(sceneName, onFadeOutComplete: () => practiceRequested = true);
            return;
        }

        practiceRequested = true;
        SceneManager.LoadScene(sceneName);
    }

    private void Start()
    {
        bool startPractice = practiceRequested;
        practiceRequested = false;
        string mode = PlayerPrefs.GetString("GameMode", "AI");
        bool online = mode == "Friend" || mode == "World";

        if (!online && (mode != "AI" || !startPractice))
        {
            SceneManager.LoadScene("Main Menu");
            return;
        }

        matchTitle.text = mode switch
        {
            "Friend" => "Starting a Friend match",
            "World" => "Starting a World match",
            _ => "Starting Practice"
        };
        statusText.text = "Preparing the round…";
        letterPanel.SetActive(false);
        if (transitionFadePanel != null) transitionFadePanel.gameObject.SetActive(false);

        var difficulty = PlayerPrefs.GetString("Difficulty", "Easy").ToLowerInvariant() switch
        {
            "medium" => Difficulty.Medium,
            "hard" => Difficulty.Hard,
            _ => Difficulty.Easy
        };
        StartCoroutine(LoadRound(difficulty, online));
    }

    private IEnumerator LoadRound(Difficulty difficulty, bool online)
    {
        List<Category> categories;
        char letter;
        if (online)
        {
            float deadline = Time.unscaledTime + 10f;
            var controller = PhotonMatchStateController.Instance;
            while (controller != null && PhotonNetwork.InRoom &&
                !controller.TryGetSyncedGameData(out _, out _) && Time.unscaledTime < deadline)
            {
                yield return new WaitForSecondsRealtime(0.1f);
            }

            if (controller == null || !PhotonNetwork.InRoom ||
                !controller.TryGetSyncedGameData(out letter, out categories))
            {
                Debug.LogWarning("Could not load the shared round data.");
                if (controller != null) controller.ReturnToMenu();
                else SceneManager.LoadScene("Main Menu");
                yield break;
            }
        }
        else
        {
            (categories, letter) = DifficultySettings.CreateRound(difficulty);
        }

        DifficultySettings.SetDifficulty(difficulty);
        DifficultySettings.SetCategories(categories);
        AlphabetManager.SetSelectedLetter(letter);

        selectedLetterText.text = letter.ToString();
        letterPanel.SetActive(true);
        statusText.text = "Countdown starts next";
        yield return new WaitForSeconds(letterPreviewDuration);

        if (online && PhotonNetwork.IsMasterClient)
            PhotonMatchStateController.Instance?.StartMatch();

        var transition = SceneTransitionManager.Instance;
        if (transition != null)
        {
            transition.FadeOut(sceneFadeOutDuration);
            yield return new WaitForSeconds(sceneFadeOutDuration);
        }
        else if (transitionFadePanel != null)
        {
            transitionFadePanel.gameObject.SetActive(true);
            Color color = transitionFadePanel.color;
            float elapsed = 0f;
            while (elapsed < sceneFadeOutDuration)
            {
                color.a = Mathf.Clamp01(elapsed / sceneFadeOutDuration);
                transitionFadePanel.color = color;
                elapsed += Time.deltaTime;
                yield return null;
            }
            color.a = 1f;
            transitionFadePanel.color = color;
        }

        yield return SceneManager.LoadSceneAsync(gameSceneName, LoadSceneMode.Single);
    }
}
