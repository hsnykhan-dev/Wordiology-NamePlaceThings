using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PowerUpUI : MonoBehaviour
{
    [Header("Power-Up Buttons")]
    public Button doubleScoreButton;
    public Button timeFreezeButton;
    public Button autoFillButton;

    [Header("Power-Up Icons")]
    public Image doubleScoreIcon;
    public Image timeFreezeIcon;
    public Image autoFillIcon;

    [Header("Usage Count Text")]
    public TextMeshProUGUI doubleScoreCountText;
    public TextMeshProUGUI timeFreezeCountText;
    public TextMeshProUGUI autoFillCountText;

    [Header("Grayscale Settings")]
    public Color normalColor = Color.white;
    public Color grayscaleColor = new Color(0.5f, 0.5f, 0.5f, 1f);

    private bool inputEnabled;

    private void Start()
    {
        if (doubleScoreButton != null)
            doubleScoreButton.onClick.AddListener(() => OnPowerUpButtonClicked(PowerUpType.DoubleScore));

        if (timeFreezeButton != null)
            timeFreezeButton.onClick.AddListener(() => OnPowerUpButtonClicked(PowerUpType.TimeFreeze));

        if (autoFillButton != null)
            autoFillButton.onClick.AddListener(() => OnPowerUpButtonClicked(PowerUpType.AutoFill));

        if (PowerUpManager.Instance != null)
        {
            PowerUpManager.Instance.OnInventoryUpdated += UpdateUI;
            PowerUpManager.Instance.OnPowerUpUsed += OnPowerUpUsed;
            PowerUpManager.Instance.OnUsageTrackerUpdated += OnUsageTrackerUpdated;
        }

        UpdateUI();
    }

    private void Update()
    {
        var round = GameManager.Instance != null ? GameManager.Instance.roundManager : null;
        bool canPlay = round != null && round.IsInputEnabled();
        if (canPlay == inputEnabled) return;

        inputEnabled = canPlay;
        UpdateUI();
    }

    private void OnDestroy()
    {
        if (PowerUpManager.Instance != null)
        {
            PowerUpManager.Instance.OnInventoryUpdated -= UpdateUI;
            PowerUpManager.Instance.OnPowerUpUsed -= OnPowerUpUsed;
            PowerUpManager.Instance.OnUsageTrackerUpdated -= OnUsageTrackerUpdated;
        }
    }

    private void OnPowerUpButtonClicked(PowerUpType type)
    {
        if (PowerUpManager.Instance != null)
        {
            PowerUpManager.Instance.UsePowerUp(type);
        }
    }

    private void OnPowerUpUsed(PowerUpType type)
    {
        UpdateUI();
    }

    private void OnUsageTrackerUpdated(PowerUpUsageTracker tracker)
    {
        UpdateUI();
    }

    private void UpdateUI()
    {
        if (PowerUpManager.Instance == null) return;

        UpdatePowerUpButton(PowerUpType.DoubleScore, doubleScoreButton, doubleScoreIcon, doubleScoreCountText);
        UpdatePowerUpButton(PowerUpType.TimeFreeze, timeFreezeButton, timeFreezeIcon, timeFreezeCountText);
        UpdatePowerUpButton(PowerUpType.AutoFill, autoFillButton, autoFillIcon, autoFillCountText);
    }

    private void UpdatePowerUpButton(PowerUpType type, Button button, Image icon, TextMeshProUGUI countText)
    {
        if (button == null) return;

        int usedCount = PowerUpManager.Instance.GetUsedCount(type);
        int limit = PowerUpManager.Instance.GetLimit(type);
        bool canUse = inputEnabled && PowerUpManager.Instance.CanUsePowerUp(type);

        if (countText != null)
        {
            countText.text = $"{usedCount}/{limit}";
        }

        button.interactable = canUse;

        if (icon != null)
        {
            icon.color = canUse ? normalColor : grayscaleColor;
        }
    }
}
