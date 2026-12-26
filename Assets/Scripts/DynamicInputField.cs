using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using System;

public class DynamicInputField : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TMP_InputField inputField;
    [SerializeField] private Button submitButton;
    
    private bool isActive = false;
    
    public event Action<string> OnAnswerSubmitted;
    public bool HasText => !string.IsNullOrWhiteSpace(inputField?.text);

    internal void Bind(TMP_InputField entry, Button submit)
    {
        inputField = entry;
        submitButton = submit;
    }
    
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
    
    public void Open(string categoryName, string answer)
    {
        if (inputField == null) return;

        gameObject.SetActive(true);
        isActive = true;
        inputField.SetTextWithoutNotify(answer);
        if (inputField.placeholder is TMP_Text placeholder)
            placeholder.text = $"Enter an answer for {categoryName}";
        inputField.Select();
        inputField.ActivateInputField();
    }
    
    public void Clear()
    {
        isActive = false;
        if (!gameObject.activeSelf) return;

        if (inputField != null)
        {
            inputField.DeactivateInputField();
            inputField.SetTextWithoutNotify(string.Empty);
        }

        var events = EventSystem.current;
        if (events != null && events.currentSelectedGameObject != null &&
            events.currentSelectedGameObject.transform.IsChildOf(transform))
            events.SetSelectedGameObject(null);

        gameObject.SetActive(false);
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
