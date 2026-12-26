using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class InventoryUI : MonoBehaviour
{
    [Header("Power-Up Count Displays")]
    public TextMeshProUGUI doubleScoreCountText;
    public TextMeshProUGUI timeFreezeCountText;
    public TextMeshProUGUI autoFillCountText;

    [Header("Coins Display")]
    public TextMeshProUGUI coinsText;

    [Header("Power-Up Icons (Optional)")]
    public Image doubleScoreIcon;
    public Image timeFreezeIcon;
    public Image autoFillIcon;

    private void OnEnable()
    {
        if (PowerUpManager.Instance != null)
        {
            PowerUpManager.Instance.OnInventoryUpdated += UpdatePowerUpDisplay;
            UpdatePowerUpDisplay();
        }

        if (PlayFabDataManager.Instance != null)
        {
            UpdateCoinsDisplay();
        }
    }

    private void OnDisable()
    {
        if (PowerUpManager.Instance != null)
        {
            PowerUpManager.Instance.OnInventoryUpdated -= UpdatePowerUpDisplay;
        }
    }

    private void Start()
    {
        RefreshInventory();
    }

    public async void RefreshInventory()
    {
        if (PowerUpManager.Instance != null)
        {
            await PowerUpManager.Instance.LoadInventoryFromPlayFab();
        }

        if (PlayFabDataManager.Instance != null)
        {
            UpdateCoinsDisplay();
        }
    }

    private void UpdatePowerUpDisplay()
    {
        if (PowerUpManager.Instance == null) return;

        if (doubleScoreCountText != null)
        {
            doubleScoreCountText.text = PowerUpManager.Instance.GetInventoryCount(PowerUpType.DoubleScore).ToString();
        }

        if (timeFreezeCountText != null)
        {
            timeFreezeCountText.text = PowerUpManager.Instance.GetInventoryCount(PowerUpType.TimeFreeze).ToString();
        }

        if (autoFillCountText != null)
        {
            autoFillCountText.text = PowerUpManager.Instance.GetInventoryCount(PowerUpType.AutoFill).ToString();
        }

        Debug.Log($"<color=cyan>✓ Inventory UI updated: 2x={PowerUpManager.Instance.GetInventoryCount(PowerUpType.DoubleScore)}, Freeze={PowerUpManager.Instance.GetInventoryCount(PowerUpType.TimeFreeze)}, Auto={PowerUpManager.Instance.GetInventoryCount(PowerUpType.AutoFill)}</color>");
    }

    private void UpdateCoinsDisplay()
    {
        if (coinsText != null && PlayFabDataManager.Instance != null)
        {
            int coins = PlayFabDataManager.Instance.GetCurrentCoins();
            coinsText.text = coins.ToString("#,0");
        }
    }
}
