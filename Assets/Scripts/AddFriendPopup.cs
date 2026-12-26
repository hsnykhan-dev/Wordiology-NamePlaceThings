using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class AddFriendPopup : MonoBehaviour
{
    [Header("UI Elements")]
    [SerializeField] private GameObject popupPanel;
    [SerializeField] private TMP_InputField displayIdInputField;
    [SerializeField] private Button searchButton;
    [SerializeField] private Button closeButton;
    
    [Header("Search Result")]
    [SerializeField] private GameObject searchResultPanel;
    [SerializeField] private Image resultAvatarImage;
    [SerializeField] private TextMeshProUGUI resultUsernameText;
    [SerializeField] private TextMeshProUGUI resultRankText;
    [SerializeField] private Button sendRequestButton;
    [SerializeField] private TextMeshProUGUI sendRequestButtonText;
    
    [Header("Status")]
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private GameObject loadingIndicator;
    
    [Header("Button Colors")]
    [SerializeField] private Color normalButtonColor = new Color(1f, 0.8f, 0.4f);
    [SerializeField] private Color requestSentColor = new Color(0.5f, 0.5f, 0.5f);
    
    private PublicPlayerProfile searchedProfile;
    private bool requestSent = false;
    private bool isInitialized = false;
    
    private void Awake()
    {
        InitializePopup();
    }
    
    private void OnEnable()
    {
        if (!isInitialized)
        {
            InitializePopup();
        }
        
        if (searchResultPanel != null)
            searchResultPanel.SetActive(false);
            
        if (statusText != null)
            statusText.text = "";
    }
    
    private void InitializePopup()
    {
        if (isInitialized) return;
        
        SetupButtons();
        isInitialized = true;
        
        Debug.Log("<color=cyan>✓ AddFriendPopup initialized</color>");
    }
    
    private void SetupButtons()
    {
        if (searchButton != null)
        {
            searchButton.onClick.RemoveAllListeners();
            searchButton.onClick.AddListener(OnSearchButtonClicked);
            Debug.Log("<color=yellow>✓ Search button listener added</color>");
        }
        else
        {
            Debug.LogError("<color=red>❌ Search button is not assigned!</color>");
        }
        
        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(ClosePopup);
        }
        
        if (sendRequestButton != null)
        {
            sendRequestButton.onClick.RemoveAllListeners();
            sendRequestButton.onClick.AddListener(OnSendRequestClicked);
        }
    }
    
    public void OnSearchButtonClicked()
    {
        Debug.Log("<color=lime>🔍 SEARCH BUTTON CLICKED!</color>");
        SearchUser();
    }
    
    public void OnSendRequestClicked()
    {
        Debug.Log("<color=lime>📨 SEND REQUEST BUTTON CLICKED!</color>");
        SendFriendRequest();
    }
    
    private async void SearchUser()
    {
        Debug.Log("<color=yellow>🔍 Starting search...</color>");
        
        if (displayIdInputField == null || string.IsNullOrEmpty(displayIdInputField.text))
        {
            ShowStatus("Please enter a username or Display ID");
            Debug.LogWarning("Input field is empty");
            return;
        }
        
        string searchInput = displayIdInputField.text.Trim();
        Debug.Log($"<color=cyan>Searching for: {searchInput}</color>");
        
        ShowLoading(true, "Searching...");
        
        if (searchResultPanel != null)
            searchResultPanel.SetActive(false);
        
        requestSent = false;
        
        try
        {
            if (PlayFabFriendsManager.Instance == null)
            {
                ShowStatus("Friend system not initialized");
                Debug.LogError("<color=red>❌ PlayFabFriendsManager.Instance is null!</color>");
                return;
            }
            
            string currentPlayFabId = PlayFabAuthManager.Instance?.PlayFabId;
            
            if (searchInput.Length == 6 && int.TryParse(searchInput, out _))
            {
                Debug.Log($"<color=cyan>Searching by Display ID: {searchInput}</color>");
                searchedProfile = await PlayFabFriendsManager.Instance.SearchPlayerByDisplayId(searchInput);
            }
            else
            {
                Debug.Log($"<color=cyan>Searching by username: {searchInput}</color>");
                searchedProfile = await PlayFabFriendsManager.Instance.SearchPlayerByUsername(searchInput);
            }
            
            if (searchedProfile != null)
            {
                if (searchedProfile.playFabId == currentPlayFabId)
                {
                    ShowLoading(false, "You cannot add yourself!");
                    return;
                }
                
                Debug.Log($"<color=lime>✓ Found player: {searchedProfile.username} ({searchedProfile.playFabId})</color>");
                ShowSearchResult(searchedProfile);
                ShowLoading(false);
            }
            else
            {
                Debug.LogWarning($"User not found: {searchInput}");
                ShowLoading(false, "User not found");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"<color=red>❌ Error searching user: {e.Message}\n{e.StackTrace}</color>");
            ShowLoading(false, "Search failed");
        }
    }
    
    private void ShowSearchResult(PublicPlayerProfile profile)
    {
        if (searchResultPanel != null)
            searchResultPanel.SetActive(true);
        
        if (resultUsernameText != null)
            resultUsernameText.text = profile.username;
        
        if (resultRankText != null)
            resultRankText.text = profile.rank;
        
        ResetSendButton();
    }
    
    private async void SendFriendRequest()
    {
        if (searchedProfile == null || requestSent) return;
        
        ShowLoading(true, "Sending friend request...");
        
        try
        {
            if (PlayFabFriendsManager.Instance == null)
            {
                ShowStatus("Friend system not initialized");
                return;
            }
            
            bool success = await PlayFabFriendsManager.Instance.SendFriendRequest(searchedProfile.playFabId, searchedProfile.username);
            
            if (success)
            {
                ShowLoading(false, "Friend request sent!");
                Debug.Log($"<color=lime>✓ Friend request sent to {searchedProfile.username}</color>");
                
                SetButtonToRequestSent();
                requestSent = true;
            }
            else
            {
                ShowLoading(false, "Failed to send request");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Error sending friend request: {e.Message}");
            ShowLoading(false, "Failed to send request");
        }
    }
    
    private void ResetSendButton()
    {
        if (sendRequestButton != null)
        {
            sendRequestButton.interactable = true;
            
            Image buttonImage = sendRequestButton.GetComponent<Image>();
            if (buttonImage != null)
            {
                buttonImage.color = normalButtonColor;
            }
        }
        
        if (sendRequestButtonText != null)
        {
            sendRequestButtonText.text = "ADD FRIEND";
        }
        
        requestSent = false;
    }
    
    private void SetButtonToRequestSent()
    {
        if (sendRequestButton != null)
        {
            sendRequestButton.interactable = false;
            
            Image buttonImage = sendRequestButton.GetComponent<Image>();
            if (buttonImage != null)
            {
                buttonImage.color = requestSentColor;
            }
        }
        
        if (sendRequestButtonText != null)
        {
            sendRequestButtonText.text = "REQUEST SENT";
        }
    }
    
    public void OpenPopup()
    {
        if (popupPanel != null)
            popupPanel.SetActive(true);
        else
            gameObject.SetActive(true);
        
        if (statusText != null)
            statusText.text = "";
        
        if (searchResultPanel != null)
            searchResultPanel.SetActive(false);
    }
    
    public void ClosePopup()
    {
        if (popupPanel != null)
            popupPanel.SetActive(false);
        else
            gameObject.SetActive(false);
        
        if (displayIdInputField != null)
            displayIdInputField.text = "";
        
        searchedProfile = null;
        requestSent = false;
        
        if (searchResultPanel != null)
            searchResultPanel.SetActive(false);
        
        if (statusText != null)
            statusText.text = "";
    }
    
    private void ShowLoading(bool show, string message = "")
    {
        if (loadingIndicator != null)
            loadingIndicator.SetActive(show);
        
        ShowStatus(message);
    }
    
    private void ShowStatus(string message)
    {
        if (statusText != null)
            statusText.text = message;
        
        Debug.Log($"<color=yellow>Status: {message}</color>");
    }
}
