using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ProfileManager : MonoBehaviour
{
    [Header("Profile Panel")]
    [SerializeField] private GameObject profilePanel;
    [SerializeField] private Button closeButton;

    [Header("Avatar Section")]
    [SerializeField] private Image avatarImage;
    [SerializeField] private Button changeAvatarButton;

    [Header("Username Section")]
    [SerializeField] private TMP_InputField usernameInputField;
    [SerializeField] private Button saveButton;
    [SerializeField] private TextMeshProUGUI saveButtonText;

    [Header("Region Section (Coming Soon)")]
    [SerializeField] private GameObject regionSection;
    [SerializeField] private TextMeshProUGUI regionText;

    [Header("Rank Section (Coming Soon)")]
    [SerializeField] private GameObject rankSection;
    [SerializeField] private TextMeshProUGUI rankText;

    [Header("Level Section (Coming Soon)")]
    [SerializeField] private GameObject levelSection;
    [SerializeField] private TextMeshProUGUI levelText;
    [SerializeField] private Slider xpBar;

    [Header("Validation")]
    [SerializeField] private int minUsernameLength = 3;
    [SerializeField] private int maxUsernameLength = 15;
    [SerializeField] private Color validColor = Color.green;
    [SerializeField] private Color invalidColor = Color.red;

    private PlayerProfile currentProfile;
    private string originalUsername;

    private void Awake()
    {
        if (profilePanel != null)
        {
            profilePanel.SetActive(false);
        }

        DisableComingSoonSections();
    }

    private void Start()
    {
        if (closeButton != null)
        {
            closeButton.onClick.AddListener(CloseProfile);
        }

        if (saveButton != null)
        {
            saveButton.onClick.AddListener(SaveProfile);
        }

        if (changeAvatarButton != null)
        {
            changeAvatarButton.interactable = false;
        }

        if (usernameInputField != null)
        {
            usernameInputField.onValueChanged.AddListener(OnUsernameChanged);
        }
    }

    private void DisableComingSoonSections()
    {
        if (regionSection != null) regionSection.SetActive(false);
        if (rankSection != null) rankSection.SetActive(false);
        if (levelSection != null) levelSection.SetActive(false);
    }

    public void OpenProfile()
    {
        currentProfile = PlayerProfile.Load();
        originalUsername = currentProfile.username;
        
        LoadProfileData();
        
        if (profilePanel != null)
        {
            profilePanel.SetActive(true);
        }

        Debug.Log("<color=cyan>Profile opened</color>");
    }

    private void LoadProfileData()
    {
        if (usernameInputField != null)
        {
            usernameInputField.text = currentProfile.username;
        }

        if (regionText != null)
        {
            regionText.text = currentProfile.countryCode;
        }

        if (rankText != null)
        {
            rankText.text = $"Rank: {currentProfile.rank}";
        }

        if (levelText != null)
        {
            levelText.text = $"Level {currentProfile.level}";
        }

        if (xpBar != null)
        {
            xpBar.value = currentProfile.GetXPProgress();
        }
    }

    private void OnUsernameChanged(string newUsername)
    {
        bool isValid = ValidateUsername(newUsername);
        UpdateSaveButton(isValid);
    }

    private bool ValidateUsername(string username)
    {
        if (string.IsNullOrEmpty(username))
            return false;

        string trimmed = username.Trim();

        if (trimmed.Length < minUsernameLength || trimmed.Length > maxUsernameLength)
            return false;

        return true;
    }

    private void UpdateSaveButton(bool isValid)
    {
        if (saveButton != null)
        {
            saveButton.interactable = isValid;
        }

        if (saveButtonText != null)
        {
            saveButtonText.color = isValid ? validColor : invalidColor;
        }
    }

    private void SaveProfile()
    {
        if (usernameInputField != null)
        {
            string newUsername = usernameInputField.text.Trim();

            if (ValidateUsername(newUsername))
            {
                currentProfile.username = newUsername;
                currentProfile.Save();

                if (saveButtonText != null)
                {
                    saveButtonText.text = "Saved!";
                    saveButtonText.color = validColor;
                }

                Invoke(nameof(ResetSaveButtonText), 2f);

                Debug.Log($"<color=lime>✓ Username saved: {newUsername}</color>");
            }
            else
            {
                Debug.LogWarning("Invalid username!");
            }
        }
    }

    private void ResetSaveButtonText()
    {
        if (saveButtonText != null)
        {
            saveButtonText.text = "Save";
            saveButtonText.color = Color.white;
        }
    }

    public void CloseProfile()
    {
        if (profilePanel != null)
        {
            profilePanel.SetActive(false);
        }

        Debug.Log("<color=cyan>Profile closed</color>");
    }
}
