using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls the visual state of a single mission task card.
/// Handles progress display, checkbox, reward, and Claim/Go button.
/// </summary>
public class TaskCardUI : MonoBehaviour
{
    [Header("Checkbox")]
    [SerializeField] private Image  checkboxImage;
    [SerializeField] private Sprite checkedSprite;
    [SerializeField] private Sprite uncheckedSprite;

    [Header("Task Info")]
    [SerializeField] private TextMeshProUGUI titleText;

    [Header("Progress")]
    [SerializeField] private Image           progressBarFill;   // Image with Fill type
    [SerializeField] private TextMeshProUGUI progressText;      // "3/5" — hidden for single-step tasks

    [Header("Reward")]
    [SerializeField] private Image           rewardIcon;
    [SerializeField] private TextMeshProUGUI rewardAmountText;

    [Header("Action Button")]
    [SerializeField] private Button          actionButton;
    [SerializeField] private Image           actionButtonImage;
    [SerializeField] private TextMeshProUGUI actionButtonText;

    [Header("Button Colors")]
    [SerializeField] private Color claimColor   = new Color(1.00f, 0.65f, 0.10f, 1f); // orange
    [SerializeField] private Color goColor      = new Color(0.20f, 0.60f, 0.90f, 1f); // blue
    [SerializeField] private Color claimedColor = new Color(0.55f, 0.55f, 0.55f, 1f); // grey

    private TaskDefinition   definition;
    private Action<string>   onClaimCallback;

    // ── Setup ──────────────────────────────────────────────────────────────────

    /// <summary>
    /// Populates the card. Call once after Instantiate.
    /// onClaim is invoked with the taskId when the Claim button is pressed.
    /// </summary>
    public void Setup(TaskDefinition def, TaskProgressData progress, Action<string> onClaim)
    {
        definition      = def;
        onClaimCallback = onClaim;

        if (titleText != null)
            titleText.text = def.displayName;

        if (rewardIcon != null && def.rewardIcon != null)
            rewardIcon.sprite = def.rewardIcon;

        if (rewardAmountText != null)
            rewardAmountText.text = def.rewardAmount.ToString();

        actionButton.onClick.RemoveAllListeners();
        actionButton.onClick.AddListener(OnActionButtonClicked);

        RefreshState(progress);
    }

    // ── State Refresh ──────────────────────────────────────────────────────────

    /// <summary>Updates all visuals to reflect the latest progress snapshot.</summary>
    public void RefreshState(TaskProgressData progress)
    {
        if (definition == null) return;

        bool isComplete  = progress.IsComplete(definition.targetCount);
        bool isClaimed   = progress.isClaimed;
        bool isClaimable = progress.IsClaimable(definition.targetCount);

        // Checkbox
        if (checkboxImage != null)
            checkboxImage.sprite = isComplete ? checkedSprite : uncheckedSprite;

        // Progress bar
        float fill = definition.targetCount > 0
            ? Mathf.Clamp01((float)progress.currentProgress / definition.targetCount)
            : 1f;

        if (progressBarFill != null)
            progressBarFill.fillAmount = fill;

        // Progress text — only shown for multi-step tasks
        if (progressText != null)
        {
            bool showText = definition.targetCount > 1;
            progressText.gameObject.SetActive(showText);
            if (showText)
            {
                int clamped = Mathf.Min(progress.currentProgress, definition.targetCount);
                progressText.text = $"{clamped}/{definition.targetCount}";
            }
        }

        // Action button
        if (isClaimed)
        {
            SetButton("CLAIMED", claimedColor, interactable: false);
        }
        else if (isClaimable)
        {
            SetButton("CLAIM", claimColor, interactable: true);
        }
        else
        {
            SetButton("GO", goColor, interactable: true);
        }
    }

    // ── Button ─────────────────────────────────────────────────────────────────

    private async void OnActionButtonClicked()
    {
        if (TaskManager.Instance == null || definition == null) return;

        TaskProgressData progress = TaskManager.Instance.GetProgress(definition.taskId);

        if (progress.IsClaimable(definition.targetCount))
        {
            // Immediately disable to prevent double-tap
            actionButton.interactable = false;

            bool claimed = await TaskManager.Instance.ClaimTaskAsync(definition.taskId);

            if (claimed)
            {
                SetButton("CLAIMED", claimedColor, interactable: false);
                onClaimCallback?.Invoke(definition.taskId);
            }
            else
            {
                // Re-enable on failure so the player can retry
                actionButton.interactable = true;
            }
        }
        else
        {
            // GO — navigate to Play Screen
            SceneTransitionManager.Instance?.LoadScene("Play Screen");
        }
    }

    private void SetButton(string label, Color color, bool interactable)
    {
        if (actionButtonText  != null) actionButtonText.text     = label;
        if (actionButtonImage != null) actionButtonImage.color   = color;
        if (actionButton      != null) actionButton.interactable = interactable;
    }
}
