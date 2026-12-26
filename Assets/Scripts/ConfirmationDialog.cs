using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public class ConfirmationDialog : MonoBehaviour
{
    [Header("UI Elements")]
    [SerializeField] private GameObject dialogPanel;
    [SerializeField] private TextMeshProUGUI messageText;
    [SerializeField] private Button confirmButton;
    [SerializeField] private Button cancelButton;
    [SerializeField] private TextMeshProUGUI confirmButtonText;
    [SerializeField] private TextMeshProUGUI cancelButtonText;
    
    private Action onConfirm;
    private Action onCancel;
    
    private void Awake()
    {
        if (confirmButton != null)
        {
            confirmButton.onClick.AddListener(HandleConfirm);
        }
        
        if (cancelButton != null)
        {
            cancelButton.onClick.AddListener(HandleCancel);
        }
        
        // The first Show call can activate this component and trigger Awake.
        if (onConfirm == null)
        {
            Hide();
        }
    }
    
    public void Show(string message, Action confirmAction, Action cancelAction = null, 
                     string confirmText = "Lock it", string cancelText = "Rethink")
    {
        onConfirm = confirmAction;
        onCancel = cancelAction;

        if (dialogPanel != null)
        {
            dialogPanel.SetActive(true);
            WordiologyCanvas.Lift(dialogPanel);
        }
        
        if (messageText != null)
        {
            messageText.text = message;
        }
        
        if (confirmButtonText != null)
        {
            confirmButtonText.text = confirmText;
        }
        
        if (cancelButtonText != null)
        {
            cancelButtonText.text = cancelText;
        }
        
        Debug.Log("<color=yellow>Confirmation dialog shown</color>");
    }
    
    public void Hide()
    {
        if (dialogPanel != null)
        {
            dialogPanel.SetActive(false);
        }
        
        onConfirm = null;
        onCancel = null;
    }
    
    private void HandleConfirm()
    {
        Debug.Log("<color=lime>User confirmed action</color>");
        onConfirm?.Invoke();
        Hide();
    }
    
    private void HandleCancel()
    {
        Debug.Log("<color=cyan>User cancelled action</color>");
        onCancel?.Invoke();
        Hide();
    }
    
    private void OnDestroy()
    {
        if (confirmButton != null)
        {
            confirmButton.onClick.RemoveListener(HandleConfirm);
        }
        
        if (cancelButton != null)
        {
            cancelButton.onClick.RemoveListener(HandleCancel);
        }
    }
}
