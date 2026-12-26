using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MatchHistoryOpponentUI : MonoBehaviour
{
    [SerializeField] private Image avatarImage;
    [SerializeField] private TextMeshProUGUI usernameText;

    /// <summary>Populates the opponent slot with avatar and username.</summary>
    public void Setup(OpponentData opponent)
    {
        if (usernameText != null)
            usernameText.text = opponent.username ?? "Player";

        LoadOpponentAvatar(opponent);
    }

    /// <summary>
    /// Loads the opponent avatar directly via AvatarManager — no AvatarDisplay
    /// component needed, so no Background child is ever spawned at runtime.
    /// </summary>
    private void LoadOpponentAvatar(OpponentData opponent)
    {
        if (avatarImage == null || AvatarManager.Instance == null) return;

        if (!string.IsNullOrEmpty(opponent.avatarName))
        {
            // Avatar name already known — load sprite directly
            ApplySprite(AvatarManager.Instance.LoadAvatarSprite(opponent.avatarName));
        }
        else if (opponent.userId == "AI")
        {
            ApplySprite(AvatarManager.Instance.LoadAvatarSprite("AI"));
        }
        else if (!string.IsNullOrEmpty(opponent.userId))
        {
            // Fetch from PlayFab then apply
            AvatarManager.Instance.FetchPlayerAvatar(
                opponent.userId,
                avatarName => ApplySprite(AvatarManager.Instance.LoadAvatarSprite(avatarName)),
                () => ApplySprite(AvatarManager.Instance.LoadAvatarSprite("DefaultAvatar"))
            );
        }
        else
        {
            ApplySprite(AvatarManager.Instance.LoadAvatarSprite("DefaultAvatar"));
        }
    }

    private void ApplySprite(Sprite sprite)
    {
        if (avatarImage == null) return;
        if (sprite != null)
        {
            avatarImage.sprite = sprite;
            avatarImage.preserveAspect = true;
        }
    }
}
