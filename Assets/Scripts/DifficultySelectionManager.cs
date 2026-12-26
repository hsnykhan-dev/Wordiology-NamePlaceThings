using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class DifficultySelectionManager : MonoBehaviour
{
    [Header("Scene Names")]
    [SerializeField] private string gameSceneName = "Backup - Word Clash - Name Place Things";
    [SerializeField] private string mainMenuSceneName = "Main Menu";

    [Header("Buttons")]
    [SerializeField] private Button easyButton;
    [SerializeField] private Button mediumButton;
    [SerializeField] private Button hardButton;
    [SerializeField] private Button backButton;

    [Header("Description Texts")]
    [SerializeField] private TextMeshProUGUI easyDescription;
    [SerializeField] private TextMeshProUGUI mediumDescription;
    [SerializeField] private TextMeshProUGUI hardDescription;

    private void Start()
    {
        easyButton.onClick.AddListener(() => OnDifficultySelected(Difficulty.Easy));
        mediumButton.onClick.AddListener(() => OnDifficultySelected(Difficulty.Medium));
        hardButton.onClick.AddListener(() => OnDifficultySelected(Difficulty.Hard));
        backButton.onClick.AddListener(OnBackClicked);

        SetupDescriptions();
    }

    private void SetupDescriptions()
    {
        if (easyDescription != null)
            easyDescription.text = "6 random categories from 8\\nName, Place, Thing, Food, Animal, Entertainment, Brand, Sports";
        
        if (mediumDescription != null)
            mediumDescription.text = "7 random categories from 8\\nMore categories to challenge";
        
        if (hardDescription != null)
            hardDescription.text = "All 8 categories\\nMaximum challenge";
    }

    private void OnDifficultySelected(Difficulty difficulty)
    {
        DifficultySettings.SetDifficulty(difficulty);
        Debug.Log($"Selected difficulty: {difficulty}");
        
        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.LoadScene("Loading Screen");
        }
        else
        {
            SceneManager.LoadScene("Loading Screen", LoadSceneMode.Single);
        }
    }

    private void OnBackClicked()
    {
        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.LoadScene(mainMenuSceneName);
        }
        else
        {
            SceneManager.LoadScene(mainMenuSceneName);
        }
    }
}
