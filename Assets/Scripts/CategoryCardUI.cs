using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CategoryCardUI : MonoBehaviour
{
    [Header("UI Elements")]
    [Tooltip("The parent GameObject with AspectRatioFitter")]
    public GameObject categoryIconContainer;
    
    [Tooltip("The child Image component")]
    public Image categoryIcon;
    
    public TextMeshProUGUI categoryLabel;
    public TMP_InputField inputField;

    private Category category;

    public void Initialize(Category cat, Sprite icon, string displayName)
    {
        category = cat;
        
        Debug.Log($"<color=yellow>Initializing CategoryCard for {cat}</color>");
        Debug.Log($"  Icon: {(categoryIcon != null ? "OK" : "NULL")}, Sprite: {(icon != null ? icon.name : "NULL")}");
        Debug.Log($"  Label: {(categoryLabel != null ? "OK" : "NULL")}, Text: {displayName}");
        Debug.Log($"  InputField: {(inputField != null ? "OK" : "NULL")}");
        
        if (categoryIcon != null && icon != null)
        {
            categoryIcon.sprite = icon;
            categoryIcon.enabled = true;
            Debug.Log($"  ✓ Set icon sprite to {icon.name}");
        }
        else
        {
            Debug.LogWarning($"  ✗ Cannot set icon! categoryIcon: {categoryIcon}, icon: {icon}");
        }
        
        if (categoryLabel != null)
        {
            categoryLabel.text = displayName;
            Debug.Log($"  ✓ Set label text to '{displayName}'");
        }
        else
        {
            Debug.LogWarning($"  ✗ categoryLabel is NULL!");
        }
        
        if (inputField != null)
        {
            inputField.text = "";
            
            if (inputField.placeholder != null)
            {
                TextMeshProUGUI placeholderText = inputField.placeholder.GetComponent<TextMeshProUGUI>();
                if (placeholderText != null)
                {
                    placeholderText.text = $"Enter {displayName}...";
                }
            }
            Debug.Log($"  ✓ Set input field placeholder");
        }
        else
        {
            Debug.LogWarning($"  ✗ inputField is NULL!");
        }
    }

    public Category GetCategory()
    {
        return category;
    }

    public string GetAnswer()
    {
        return inputField != null ? inputField.text : "";
    }

    public void ClearInput()
    {
        if (inputField != null)
        {
            inputField.text = "";
        }
    }

    public TMP_InputField GetInputField()
    {
        return inputField;
    }
}
