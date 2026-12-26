using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class PowerupDisplayManager : MonoBehaviour
{
    [Header("Powerup Slots")]
    [SerializeField] private List<PowerupSlot> powerupSlots = new List<PowerupSlot>();
    
    [System.Serializable]
    public class PowerupSlot
    {
        public Image iconImage;
        public TextMeshProUGUI quantityText;
        public Button button;
    }
    
    [Header("Powerup Icons")]
    [SerializeField] private Sprite freezeTimeIcon;
    [SerializeField] private Sprite skipQuestionIcon;
    [SerializeField] private Sprite doublePointsIcon;
    
    private int freezeTimeCount = 0;
    private int skipQuestionCount = 0;
    private int doublePointsCount = 0;
    
    private void Start()
    {
        LoadPowerupQuantities();
        UpdateDisplay();
    }
    
    private async void LoadPowerupQuantities()
    {
        if (PlayFabAuthManager.Instance == null || !PlayFabAuthManager.Instance.IsAuthenticated)
        {
            SetDefaultQuantities();
            return;
        }
        
        try
        {
            await PlayFabDataManager.Instance.InitializePlayerData();
            
            freezeTimeCount = 0;
            skipQuestionCount = 0;
            doublePointsCount = 0;
            
            UpdateDisplay();
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"Could not load powerup quantities: {e.Message}");
            SetDefaultQuantities();
        }
    }
    
    private void SetDefaultQuantities()
    {
        freezeTimeCount = 0;
        skipQuestionCount = 0;
        doublePointsCount = 0;
        UpdateDisplay();
    }
    
    private void UpdateDisplay()
    {
        if (powerupSlots.Count >= 3)
        {
            SetupPowerupSlot(0, freezeTimeIcon, freezeTimeCount);
            SetupPowerupSlot(1, skipQuestionIcon, skipQuestionCount);
            SetupPowerupSlot(2, doublePointsIcon, doublePointsCount);
        }
    }
    
    private void SetupPowerupSlot(int index, Sprite icon, int quantity)
    {
        if (index >= powerupSlots.Count) return;
        
        var slot = powerupSlots[index];
        
        if (slot.iconImage != null && icon != null)
        {
            slot.iconImage.sprite = icon;
        }
        
        if (slot.quantityText != null)
        {
            slot.quantityText.text = quantity.ToString();
        }
        
        if (slot.button != null)
        {
            slot.button.interactable = quantity > 0;
        }
    }
    
    public void UsePowerup(int powerupIndex)
    {
        switch (powerupIndex)
        {
            case 0:
                if (freezeTimeCount > 0)
                {
                    freezeTimeCount--;
                    Debug.Log("Freeze Time powerup used!");
                }
                break;
            case 1:
                if (skipQuestionCount > 0)
                {
                    skipQuestionCount--;
                    Debug.Log("Skip Question powerup used!");
                }
                break;
            case 2:
                if (doublePointsCount > 0)
                {
                    doublePointsCount--;
                    Debug.Log("Double Points powerup used!");
                }
                break;
        }
        
        UpdateDisplay();
    }
}
