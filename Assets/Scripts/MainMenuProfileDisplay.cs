using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MainMenuProfileDisplay : MonoBehaviour
{
    [Header("Profile Button")]
    [SerializeField] private Button profileButton;
    [SerializeField] private Image profileAvatarImage;
    [SerializeField] private TextMeshProUGUI profileUsernameText;

    [Header("Configuration")]
    [SerializeField] private ProfileAssetConfig assetConfig;

    private void Start()
    {
        if (profileButton != null)
        {
            profileButton.onClick.AddListener(OpenProfileScreen);
        }

        UpdateProfileDisplay();
    }

    private void OnEnable()
    {
        UpdateProfileDisplay();
    }

    private void UpdateProfileDisplay()
    {
        PlayerProfile profile = PlayerProfile.Load();

        if (profileUsernameText != null)
        {
            profileUsernameText.text = profile.username;
        }

        if (profileAvatarImage != null && assetConfig != null)
        {
            Sprite avatarSprite = assetConfig.GetAvatarSprite(profile.avatarID);
            if (avatarSprite != null)
            {
                profileAvatarImage.sprite = avatarSprite;
            }
        }
    }

    private void OpenProfileScreen()
    {
        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.LoadScene("ProfileSettingScreen");
        }
        else
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene("ProfileSettingScreen");
        }
    }
}
