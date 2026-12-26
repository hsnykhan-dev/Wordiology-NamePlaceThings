using UnityEngine;
using TMPro;

public class MatchPreparingUI : MonoBehaviour
{
    public static MatchPreparingUI Instance { get; private set; }
    
    [Header("UI References")]
    [SerializeField] private GameObject preparingPanel;
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private TextMeshProUGUI subStatusText;
    
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        Instance = this;
        
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas != null && canvas.transform.parent == null)
        {
            DontDestroyOnLoad(canvas.gameObject);
        }
        else if (transform.parent == null)
        {
            DontDestroyOnLoad(gameObject);
        }
    }
    
    private void Start()
    {
        if (preparingPanel != null)
        {
            preparingPanel.SetActive(false);
        }
    }
    
    public void ShowPreparingPanel()
    {
        if (preparingPanel != null)
        {
            preparingPanel.SetActive(true);
        }
        
        if (statusText != null)
        {
            statusText.text = "Match Preparing";
        }
        
        if (subStatusText != null)
        {
            subStatusText.text = "Setting up game...";
        }
        
        Debug.Log("<color=lime>✓ Showing preparing panel</color>");
    }
    
    public void HidePreparingPanel()
    {
        if (preparingPanel != null)
        {
            preparingPanel.SetActive(false);
        }
        
        Debug.Log("<color=cyan>✓ Hiding preparing panel</color>");
    }
    
    public void UpdateStatus(string status, string subStatus)
    {
        if (statusText != null)
        {
            statusText.text = status;
        }
        
        if (subStatusText != null)
        {
            subStatusText.text = subStatus;
        }
    }
    
    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
