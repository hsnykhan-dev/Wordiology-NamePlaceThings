using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;

public class PlayFabAuthManager : MonoBehaviour
{
    public static PlayFabAuthManager Instance { get; private set; }
    
    public bool IsInitialized { get; private set; }
    public bool IsAuthenticated { get; private set; }
    public string PlayFabId { get; private set; }
    public string Username { get; private set; }
    public string DisplayId { get; private set; }
    
    public event Action OnLoginSuccess;
    public event Action<string> OnLoginFailed;
    
    private const string DEVICE_ID_KEY = "DeviceID";
    private const string USERNAME_KEY = "Username";
    private const string SAVED_EMAIL_KEY = "SavedEmail";
    private const string SAVED_PASSWORD_KEY = "SavedPassword";
    private const string LOGIN_TYPE_KEY = "LoginType";
    private const string REMEMBER_ME_KEY = "RememberMe";
    private const float ONLINE_STATUS_UPDATE_INTERVAL = 120f;
    
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        Instance = this;
        DontDestroyOnLoad(gameObject);
        
        IsInitialized = true;
        Debug.Log("<color=cyan>✓ PlayFabAuthManager initialized</color>");
        
        AutoLogin();
    }
    
    private async void AutoLogin()
    {
        if (PlayerPrefs.GetInt(REMEMBER_ME_KEY, 0) == 0)
        {
            Debug.Log("<color=yellow>Auto-login disabled (user logged out)</color>");
            return;
        }
        
        string loginType = PlayerPrefs.GetString(LOGIN_TYPE_KEY, "");
        
        Debug.Log($"<color=cyan>Attempting auto-login with {loginType}...</color>");
        
        bool success = false;
        
        switch (loginType)
        {
            case "Email":
                string savedEmail = PlayerPrefs.GetString(SAVED_EMAIL_KEY, "");
                string savedPassword = PlayerPrefs.GetString(SAVED_PASSWORD_KEY, "");
                
                if (!string.IsNullOrEmpty(savedEmail) && !string.IsNullOrEmpty(savedPassword))
                {
                    success = await LoginWithEmail(savedEmail, savedPassword, isAutoLogin: true);
                }
                break;
            
            case "Device":
                success = await LoginWithDevice(isAutoLogin: true);
                break;
            
            default:
                Debug.Log("<color=yellow>No saved login method found</color>");
                break;
        }
        
        if (success)
        {
            Debug.Log("<color=lime>✓ Auto-login successful!</color>");
        }
        else
        {
            Debug.Log("<color=yellow>Auto-login failed. Manual login required.</color>");
            ClearLoginCredentials();
        }
    }
    
    public async Task<bool> LoginWithDevice(bool isAutoLogin = false)
    {
        string deviceId = GetOrCreateDeviceId();
        
        var tcs = new TaskCompletionSource<bool>();
        
        var request = new LoginWithCustomIDRequest
        {
            CustomId = deviceId,
            CreateAccount = true,
            InfoRequestParameters = new GetPlayerCombinedInfoRequestParams
            {
                GetPlayerProfile = true,
                GetUserData = true
            }
        };
        
        PlayFabClientAPI.LoginWithCustomID(request,
            result =>
            {
                HandleLoginSuccess(result);
                
                if (!isAutoLogin)
                {
                    PlayerPrefs.SetString(LOGIN_TYPE_KEY, "Device");
                    PlayerPrefs.SetInt(REMEMBER_ME_KEY, 1);
                    PlayerPrefs.Save();
                }
                
                tcs.SetResult(true);
            },
            error =>
            {
                HandleLoginError(error);
                tcs.SetResult(false);
            });
        
        return await tcs.Task;
    }
    
    public async Task<bool> LoginWithEmail(string email, string password, bool isAutoLogin = false)
    {
        var tcs = new TaskCompletionSource<bool>();
        
        var request = new LoginWithEmailAddressRequest
        {
            Email = email,
            Password = password,
            InfoRequestParameters = new GetPlayerCombinedInfoRequestParams
            {
                GetPlayerProfile = true,
                GetUserData = true
            }
        };
        
        PlayFabClientAPI.LoginWithEmailAddress(request,
            result =>
            {
                HandleLoginSuccess(result);
                
                if (!isAutoLogin)
                {
                    SaveLoginCredentials(email, password);
                }
                
                tcs.SetResult(true);
            },
            error =>
            {
                HandleLoginError(error);
                tcs.SetResult(false);
            });
        
        return await tcs.Task;
    }
    
    public async Task<bool> RegisterWithEmail(string email, string password, string username)
    {
        var tcs = new TaskCompletionSource<bool>();
        
        var request = new RegisterPlayFabUserRequest
        {
            Email = email,
            Password = password,
            Username = username,
            RequireBothUsernameAndEmail = true
        };
        
        PlayFabClientAPI.RegisterPlayFabUser(request,
            async result =>
            {
                Debug.Log("<color=lime>✓ Registration successful!</color>");
                Username = username;
                PlayFabId = result.PlayFabId;
                IsAuthenticated = true;
                
                PlayerPrefs.SetString(USERNAME_KEY, username);
                PlayerPrefs.Save();
                
                SaveLoginCredentials(email, password);
                
                await SetupNewAccount();
                
                InitializePowerUpManager();
                
                OnLoginSuccess?.Invoke();
                
                tcs.SetResult(true);
            },
            error =>
            {
                Debug.LogError($"Registration failed: {error.ErrorMessage}");
                OnLoginFailed?.Invoke(error.ErrorMessage);
                tcs.SetResult(false);
            });
        
        return await tcs.Task;
    }
    
    private void SaveLoginCredentials(string email, string password)
    {
        PlayerPrefs.SetString(SAVED_EMAIL_KEY, email);
        PlayerPrefs.SetString(SAVED_PASSWORD_KEY, password);
        PlayerPrefs.SetString(LOGIN_TYPE_KEY, "Email");
        PlayerPrefs.SetInt(REMEMBER_ME_KEY, 1);
        PlayerPrefs.Save();
        
        Debug.Log("<color=cyan>Login credentials saved for auto-login</color>");
    }
    
    private void ClearLoginCredentials()
    {
        PlayerPrefs.DeleteKey(SAVED_EMAIL_KEY);
        PlayerPrefs.DeleteKey(SAVED_PASSWORD_KEY);
        PlayerPrefs.DeleteKey(LOGIN_TYPE_KEY);
        PlayerPrefs.SetInt(REMEMBER_ME_KEY, 0);
        PlayerPrefs.Save();
        
        Debug.Log("<color=yellow>Login credentials cleared</color>");
    }
    
    private void HandleLoginSuccess(LoginResult result)
    {
        IsAuthenticated = true;
        PlayFabId = result.PlayFabId;
        
        if (result.InfoResultPayload.PlayerProfile != null)
        {
            Username = result.InfoResultPayload.PlayerProfile.DisplayName;
        }
        
        if (result.InfoResultPayload.UserData != null && 
            result.InfoResultPayload.UserData.ContainsKey("DisplayID"))
        {
            DisplayId = result.InfoResultPayload.UserData["DisplayID"].Value;
        }
        
        if (string.IsNullOrEmpty(Username))
        {
            Username = PlayerPrefs.GetString(USERNAME_KEY, "Player");
            UpdateDisplayName(Username);
        }
        
        if (string.IsNullOrEmpty(DisplayId))
        {
            GenerateDisplayId();
        }
        
        Debug.Log($"<color=lime>✓ Login successful! PlayFabID: {PlayFabId}, Username: {Username}</color>");
        
        ReconnectPhotonWithNewCredentials();
        
        UpdateOnlineStatus(true);
        StartOnlineStatusHeartbeat();
        
        InitializePowerUpManager();
        
        OnLoginSuccess?.Invoke();
    }
    
    private void ReconnectPhotonWithNewCredentials()
    {
        if (PhotonNetworkManager.Instance != null)
        {
            Debug.Log("<color=cyan>Reconnecting to Photon with new user credentials...</color>");
            
            if (Photon.Pun.PhotonNetwork.IsConnected)
            {
                PhotonNetworkManager.Instance.DisconnectAndCleanup();
                
                UnityEngine.WaitForSeconds wait = new UnityEngine.WaitForSeconds(1f);
                StartCoroutine(ReconnectAfterDelay());
            }
            else
            {
                PhotonNetworkManager.Instance.ConnectToPhoton();
            }
        }
    }
    
    private System.Collections.IEnumerator ReconnectAfterDelay()
    {
        yield return new UnityEngine.WaitForSeconds(1f);
        
        if (PhotonNetworkManager.Instance != null)
        {
            PhotonNetworkManager.Instance.ConnectToPhoton();
        }
    }
    
    private void HandleLoginError(PlayFabError error)
    {
        IsAuthenticated = false;
        Debug.LogError($"Login failed: {error.ErrorMessage}");
        OnLoginFailed?.Invoke(error.ErrorMessage);
    }
    
    private async Task SetupNewAccount()
    {
        GenerateDisplayId();
        UpdateDisplayName(Username);
        
        await Task.Delay(500);
        
        if (PlayFabDataManager.Instance != null)
        {
            await PlayFabDataManager.Instance.InitializePlayerData();
        }
    }
    
    private void UpdateDisplayName(string displayName)
    {
        var request = new UpdateUserTitleDisplayNameRequest
        {
            DisplayName = displayName
        };
        
        PlayFabClientAPI.UpdateUserTitleDisplayName(request,
            result =>
            {
                Username = displayName;
                Debug.Log($"<color=cyan>✓ Display name updated: {displayName}</color>");
            },
            error =>
            {
                Debug.LogWarning($"Failed to update display name: {error.ErrorMessage}");
            });
    }
    
    private string GetOrCreateDeviceId()
    {
        if (PlayerPrefs.HasKey(DEVICE_ID_KEY))
        {
            return PlayerPrefs.GetString(DEVICE_ID_KEY);
        }
        
        string deviceId = SystemInfo.deviceUniqueIdentifier;
        
        if (string.IsNullOrEmpty(deviceId))
        {
            deviceId = Guid.NewGuid().ToString();
        }
        
        PlayerPrefs.SetString(DEVICE_ID_KEY, deviceId);
        PlayerPrefs.Save();
        
        return deviceId;
    }
    
    private void GenerateDisplayId()
    {
        string randomId = UnityEngine.Random.Range(100000, 999999).ToString();
        DisplayId = randomId;
        
        var data = new Dictionary<string, string>
        {
            { "DisplayID", DisplayId }
        };
        
        var request = new UpdateUserDataRequest
        {
            Data = data
        };
        
        PlayFabClientAPI.UpdateUserData(request,
            result =>
            {
                Debug.Log($"<color=cyan>✓ Display ID generated: #{DisplayId}</color>");
            },
            error =>
            {
                Debug.LogWarning($"Failed to save Display ID: {error.ErrorMessage}");
            });
    }
    
    public void Logout()
    {
        StopOnlineStatusHeartbeat();
        UpdateOnlineStatus(false);
        
        IsAuthenticated = false;
        PlayFabId = null;
        Username = null;
        DisplayId = null;
        
        ClearLoginCredentials();
        
        PlayFabClientAPI.ForgetAllCredentials();
        
        ClearSessionData();
        
        DisconnectPhoton();
        
        Debug.Log("<color=yellow>Logged out and session cleared</color>");
    }
    
    private void ClearSessionData()
    {
        PlayerPrefs.DeleteKey("GameMode");
        PlayerPrefs.DeleteKey("Difficulty");
        PlayerPrefs.DeleteKey("PlayerCount");
        PlayerPrefs.DeleteKey("OpponentId");
        PlayerPrefs.DeleteKey("MatchId");
        
        string[] allKeys = new string[] 
        {
            "PendingInvite_",
            "Letter",
            "Categories",
            "GameDataReady"
        };
        
        foreach (string keyPrefix in allKeys)
        {
            int index = 0;
            while (PlayerPrefs.HasKey(keyPrefix + index))
            {
                PlayerPrefs.DeleteKey(keyPrefix + index);
                index++;
            }
        }
        
        PlayerPrefs.Save();
        Debug.Log("<color=cyan>✓ Session data cleared</color>");
    }
    
    private void DisconnectPhoton()
    {
        if (PhotonNetworkManager.Instance != null)
        {
            PhotonNetworkManager.Instance.DisconnectAndCleanup();
        }
    }
    
    private void OnDestroy()
    {
        StopOnlineStatusHeartbeat();
        
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void StartOnlineStatusHeartbeat()
    {
        CancelInvoke(nameof(PeriodicOnlineStatusUpdate));
        InvokeRepeating(nameof(PeriodicOnlineStatusUpdate), ONLINE_STATUS_UPDATE_INTERVAL, ONLINE_STATUS_UPDATE_INTERVAL);
        Debug.Log($"<color=cyan>✓ Online status heartbeat started (every {ONLINE_STATUS_UPDATE_INTERVAL}s)</color>");
    }

    private void StopOnlineStatusHeartbeat()
    {
        CancelInvoke(nameof(PeriodicOnlineStatusUpdate));
        Debug.Log("<color=yellow>⏸ Online status heartbeat stopped</color>");
    }

    private void PeriodicOnlineStatusUpdate()
    {
        if (IsAuthenticated)
        {
            UpdateOnlineStatus(true);
        }
    }

    public void UpdateOnlineStatus(bool isOnline = true)
    {
        if (!IsAuthenticated)
        {
            Debug.LogWarning("Cannot update online status: not authenticated");
            return;
        }
    
        long currentTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    
        var request = new UpdateUserDataRequest
        {
            Data = new Dictionary<string, string>
            {
                { "LastSeen", currentTime.ToString() },
                { "IsOnline", isOnline ? "true" : "false" }
            },
            Permission = UserDataPermission.Public
        };
    
        PlayFabClientAPI.UpdateUserData(request,
            result => Debug.Log($"<color=cyan>✓ Online status updated - {(isOnline ? "ONLINE" : "OFFLINE")} (LastSeen: {currentTime})</color>"),
            error => Debug.LogError($"Failed to update online status: {error.ErrorMessage}")
        );
    }

    private void OnApplicationQuit()
    {
        if (IsAuthenticated)
        {
            Debug.Log("<color=yellow>⚠ App closing - setting offline status...</color>");
            StopOnlineStatusHeartbeat();
            UpdateOnlineStatus(false);
        }
    }

    private void OnApplicationPause(bool isPaused)
    {
        if (!IsAuthenticated) return;
        
        if (isPaused)
        {
            Debug.Log("<color=yellow>⚠ App paused - setting offline status...</color>");
            StopOnlineStatusHeartbeat();
            UpdateOnlineStatus(false);
        }
        else
        {
            Debug.Log("<color=cyan>✓ App resumed - setting online status...</color>");
            UpdateOnlineStatus(true);
            StartOnlineStatusHeartbeat();
        }
    }

    private async void InitializePowerUpManager()
    {
        if (PowerUpManager.Instance != null)
        {
            Debug.Log("<color=cyan>Loading power-up inventory from PlayFab...</color>");
            await PowerUpManager.Instance.LoadInventoryFromPlayFab();
            Debug.Log("<color=lime>✓ Power-up inventory loaded</color>");
        }
        else
        {
            Debug.LogWarning("<color=yellow>PowerUpManager not found - power-ups will not be loaded</color>");
        }
    }

}
