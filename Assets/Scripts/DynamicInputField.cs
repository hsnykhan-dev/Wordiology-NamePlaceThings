using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public class DynamicInputField : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TMP_InputField inputField;
    [SerializeField] private Button submitButton;
    
    private Category currentCategory;
    private bool isActive = false;
    
    public event Action<string> OnAnswerSubmitted;
    public bool HasText => !string.IsNullOrWhiteSpace(inputField?.text);
    
    private void Awake()
    {
        if (submitButton != null)
        {
            submitButton.onClick.AddListener(HandleSubmit);
        }
        
        if (inputField != null)
        {
            inputField.onSubmit.AddListener(HandleInputSubmit);
        }
    }
    
    public void SetCategory(Category category, string categoryName)
    {
        currentCategory = category;
        isActive = true;
        
        if (inputField != null)
        {
            inputField.text = "";
            inputField.placeholder.GetComponent<TextMeshProUGUI>().text = $"Type a {categoryName.ToLower()} here...";
            inputField.ActivateInputField();
        }
    }
    
    public void LoadExistingAnswer(string answer)
    {
        if (inputField != null)
        {
            inputField.text = answer;
        }
    }
    
    public void Clear()
    {
        if (inputField != null)
        {
            inputField.DeactivateInputField();
            inputField.text = "";
        }
        
        isActive = false;
    }

    public void CommitDraft()
    {
        HandleSubmit();
    }
    
    private void HandleSubmit()
    {
        if (!isActive || !HasText) return;
        
        string answer = inputField.text.Trim();
        
        if (!string.IsNullOrEmpty(answer))
        {
            OnAnswerSubmitted?.Invoke(answer);
            Clear();
        }
    }
    
    private void HandleInputSubmit(string text)
    {
        HandleSubmit();
    }
    
    private void OnDestroy()
    {
        if (submitButton != null)
        {
            submitButton.onClick.RemoveListener(HandleSubmit);
        }
        
        if (inputField != null)
        {
            inputField.onSubmit.RemoveListener(HandleInputSubmit);
        }
    }
}
