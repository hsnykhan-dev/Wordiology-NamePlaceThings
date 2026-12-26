using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using System.Threading.Tasks;

public class BootstrapManager : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private string mainMenuScene = "Main Menu";
    
    private async void Start()
    {
        UpdateStatus("Initializing systems...");
        InitializeXPManager();
        
        UpdateStatus("Initializing PlayFab...");
        await WaitForPlayFab();
        
        UpdateStatus("Logging in...");
        await AutoLogin();
        
        UpdateStatus("Connecting to Photon...");
        await WaitForPhoton();
        
        UpdateStatus("Loading game...");
        await Task.Delay(500);
        
        LoadMainMenu();
    }
    
    private void InitializeXPManager()
    {
        if (XPManager.Instance == null)
        {
            GameObject xpManagerObj = new GameObject("XPManager");
            xpManagerObj.AddComponent<XPManager>();
            Debug.Log("<color=cyan>✓ XPManager initialized in Bootstrap</color>");
        }
    }
    
    private async Task WaitForPlayFab()
    {
        int timeout = 0;
        while ((PlayFabAuthManager.Instance == null || !PlayFabAuthManager.Instance.IsInitialized) && timeout < 100)
        {
            await Task.Delay(100);
            timeout++;
        }
        
        if (timeout >= 100)
        {
            Debug.LogError("PlayFab initialization timeout!");
        }
    }
    
    private async Task AutoLogin()
    {
        if (PlayFabAuthManager.Instance != null)
        {
            if (PlayerPrefs.GetInt("RememberMe", 0) == 0)
            {
                Debug.Log("<color=yellow>⚠ Auto-login disabled - user logged out</color>");
                return;
            }
            
            bool success = await PlayFabAuthManager.Instance.LoginWithDevice();
            
            if (success)
            {
                Debug.Log("<color=lime>✓ Auto-login successful</color>");
                await PlayFabDataManager.Instance.InitializePlayerData();
            }
            else
            {
                Debug.LogWarning("Auto-login failed");
            }
        }
    }
    
    private async Task WaitForPhoton()
    {
        int timeout = 0;
        while (PhotonNetworkManager.Instance != null && !PhotonNetworkManager.Instance.IsConnected && timeout < 100)
        {
            await Task.Delay(100);
            timeout++;
        }
    }
    
    private void UpdateStatus(string message)
    {
        if (statusText != null)
        {
            statusText.text = message;
        }
        Debug.Log($"<color=cyan>{message}</color>");
    }
    
    private void LoadMainMenu()
    {
        SceneManager.LoadScene(mainMenuScene);
    }
}
