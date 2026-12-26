using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>Controls a single row in the leaderboard scroll list.</summary>
public class LeaderboardEntryUI : MonoBehaviour
{
    [Header("Rank")]
    [SerializeField] private TextMeshProUGUI rankText;

    [Header("Avatar")]
    [SerializeField] private AvatarDisplay avatarDisplay;

    [Header("Player Info")]
    [SerializeField] private TextMeshProUGUI usernameText;
    [SerializeField] private TextMeshProUGUI xpText;

    [Header("You Badge")]
    [SerializeField] private GameObject youBadge;

    [Header("Row Highlight")]
    [SerializeField] private Image rowBackground;
    [SerializeField] private Color normalColor   = new Color(0.30f, 0.42f, 0.62f, 1f);
    [SerializeField] private Color highlightColor = new Color(0.22f, 0.55f, 0.78f, 1f);

    /// <summary>Populates the row with data from a LeaderboardEntry.</summary>
    public void Populate(LeaderboardEntry entry)
    {
        if (rankText != null)
            rankText.text = entry.rank.ToString();

        if (usernameText != null)
            usernameText.text = entry.username;

        if (xpText != null)
            xpText.text = $"{entry.totalXP:N0} XP";

        if (youBadge != null)
            youBadge.SetActive(entry.isLocalPlayer);

        if (rowBackground != null)
            rowBackground.color = entry.isLocalPlayer ? highlightColor : normalColor;

        // Avatar resolution: prefer cached name, fall back to PlayFab fetch
        if (avatarDisplay != null)
        {
            if (!string.IsNullOrEmpty(entry.avatarName))
                avatarDisplay.SetAvatar(entry.avatarName);
            else if (!string.IsNullOrEmpty(entry.playFabId))
                avatarDisplay.LoadAvatarFromPlayFabId(entry.playFabId);
        }
    }
}
