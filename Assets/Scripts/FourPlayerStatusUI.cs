using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class FourPlayerStatusUI : MonoBehaviour
{
    public static FourPlayerStatusUI Instance { get; private set; }
    
    [Header("Player Circles")]
    [SerializeField] private List<Image> playerCircles = new List<Image>();
    [SerializeField] private List<Image> playerCircleGlows = new List<Image>();
    [SerializeField] private List<TextMeshProUGUI> playerNameTexts = new List<TextMeshProUGUI>();
    [SerializeField] private List<TextMeshProUGUI> playerStatusTexts = new List<TextMeshProUGUI>();
    [SerializeField] private List<Image> playerAvatars = new List<Image>();
    
    [Header("Colors")]
    [SerializeField] private Color activeColor = Color.green;
    [SerializeField] private Color inactiveColor = Color.gray;
    [SerializeField] private Color readyColor = Color.cyan;
    [SerializeField] private Color waitingColor = Color.yellow;
    
    [Header("Glow Settings")]
    [SerializeField] private float glowPulseSpeed = 1.5f;
    [SerializeField] private float glowIntensity = 0.2f;
    
    [Header("Layout")]
    [SerializeField] private GameObject twoPlayerLayout;
    [SerializeField] private GameObject fourPlayerLayout;
    
    private Dictionary<string, int> playerSlotMap = new Dictionary<string, int>();
    private List<PlayerSlotState> slotStates = new List<PlayerSlotState>();
    private float baseGlowAlpha = 0.7f;
    
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        Instance = this;
        
        InitializeSlots();
    }
    
    private void InitializeSlots()
    {
        slotStates.Clear();
        for (int i = 0; i < 4; i++)
        {
            slotStates.Add(new PlayerSlotState());
        }
    }
    
    public void SetupForPlayerCount(int playerCount)
    {
        if (playerCount == 2)
        {
            if (twoPlayerLayout != null) twoPlayerLayout.SetActive(true);
            if (fourPlayerLayout != null) fourPlayerLayout.SetActive(false);
            
            HideSlot(2);
            HideSlot(3);
            
            Debug.Log("<color=cyan>2-Player layout active</color>");
        }
        else if (playerCount == 4)
        {
            if (twoPlayerLayout != null) twoPlayerLayout.SetActive(false);
            if (fourPlayerLayout != null) fourPlayerLayout.SetActive(true);
            
            ShowSlot(2);
            ShowSlot(3);
            
            Debug.Log("<color=cyan>4-Player layout active</color>");
        }
    }
    
    public void AssignPlayer(string playerId, string username, int slotIndex, bool isLocalPlayer = false)
    {
        if (slotIndex < 0 || slotIndex >= 4)
        {
            Debug.LogWarning($"Invalid slot index: {slotIndex}");
            return;
        }
        
        playerSlotMap[playerId] = slotIndex;
        slotStates[slotIndex].playerId = playerId;
        slotStates[slotIndex].username = username;
        slotStates[slotIndex].isActive = true;
        slotStates[slotIndex].isLocalPlayer = isLocalPlayer;
        
        if (slotIndex < playerNameTexts.Count && playerNameTexts[slotIndex] != null)
        {
            playerNameTexts[slotIndex].text = username;
        }
        
        SetSlotStatus(slotIndex, isLocalPlayer ? "YOU" : "Waiting...");
        UpdateCircleGlow(slotIndex, waitingColor);
        
        Debug.Log($"<color=lime>Assigned {username} to slot {slotIndex}</color>");
    }
    
    public void SetPlayerReady(string playerId, bool ready)
    {
        if (!playerSlotMap.ContainsKey(playerId))
            return;
        
        int slotIndex = playerSlotMap[playerId];
        slotStates[slotIndex].isReady = ready;
        
        SetSlotStatus(slotIndex, ready ? "READY" : "Waiting...");
        UpdateCircleGlow(slotIndex, ready ? readyColor : waitingColor);
    }
    
    public void SetPlayerTyping(string playerId, bool isTyping)
{
    if (!playerSlotMap.ContainsKey(playerId)) return;
    
    int slotIndex = playerSlotMap[playerId];
    
    if (slotIndex >= 0 && slotIndex < slotStates.Count)
    {
        slotStates[slotIndex].isTyping = isTyping;
        
        // Update status text (skip slot 0 - local player)
        if (slotIndex > 0 && slotIndex - 1 < playerStatusTexts.Count && playerStatusTexts[slotIndex - 1] != null)
        {
            playerStatusTexts[slotIndex - 1].text = isTyping ? "Typing..." : "Waiting...";
            playerStatusTexts[slotIndex - 1].color = isTyping ? Color.yellow : waitingColor;
        }
        
        UpdateCircleGlow(slotIndex, isTyping ? Color.yellow : waitingColor);
    }
}

    
    public void SetPlayerSubmitted(string playerId)
{
    if (!playerSlotMap.ContainsKey(playerId)) return;
    
    int slotIndex = playerSlotMap[playerId];
    
    if (slotIndex >= 0 && slotIndex < slotStates.Count)
    {
        slotStates[slotIndex].hasSubmitted = true;
        slotStates[slotIndex].isTyping = false;
        
        // Update status text (skip slot 0 - local player)
        if (slotIndex > 0 && slotIndex - 1 < playerStatusTexts.Count && playerStatusTexts[slotIndex - 1] != null)
        {
            playerStatusTexts[slotIndex - 1].text = "Submitted";
            playerStatusTexts[slotIndex - 1].color = Color.green;
        }
        
        UpdateCircleGlow(slotIndex, Color.green);
    }
}

    
    public void ResetForNewRound()
    {
        for (int i = 0; i < slotStates.Count; i++)
        {
            if (slotStates[i].isActive)
            {
                slotStates[i].isReady = false;
                slotStates[i].isTyping = false;
                slotStates[i].hasSubmitted = false;
                
                if (slotStates[i].isLocalPlayer)
                {
                    SetSlotStatus(i, "YOU");
                }
                else
                {
                    SetSlotStatus(i, "Waiting...");
                }
                
                UpdateCircleGlow(i, waitingColor);
            }
        }
        
        Debug.Log("<color=yellow>Player status reset for new round</color>");
    }
    
    public void ClearAll()
    {
        playerSlotMap.Clear();
        
        for (int i = 0; i < 4; i++)
        {
            HideSlot(i);
            slotStates[i].Reset();
        }
    }
    
    public void SetSlotStatus(int slotIndex, string statusText)
{
    if (slotIndex < 0 || slotIndex >= slotStates.Count) return;
    
    // Only update UI, don't store in state (state doesn't have statusText property)
    // Update status text (skip slot 0 - local player)
    if (slotIndex > 0 && slotIndex - 1 < playerStatusTexts.Count && playerStatusTexts[slotIndex - 1] != null)
    {
        playerStatusTexts[slotIndex - 1].text = statusText;
    }
}


    
    private void UpdateCircleGlow(int slotIndex, Color glowColor)
    {
        if (slotIndex < playerCircleGlows.Count && playerCircleGlows[slotIndex] != null)
        {
            glowColor.a = baseGlowAlpha;
            playerCircleGlows[slotIndex].color = glowColor;
        }
        
        if (slotIndex < playerCircles.Count && playerCircles[slotIndex] != null)
        {
            playerCircles[slotIndex].color = glowColor;
        }
    }
    
    private void ShowSlot(int slotIndex)
    {
        if (slotIndex < playerCircles.Count && playerCircles[slotIndex] != null)
        {
            playerCircles[slotIndex].gameObject.SetActive(true);
        }
    }
    
    private void HideSlot(int slotIndex)
    {
        if (slotIndex < playerCircles.Count && playerCircles[slotIndex] != null)
        {
            playerCircles[slotIndex].gameObject.SetActive(false);
        }
    }
    
    private void Update()
    {
        AnimateGlows();
    }
    
    private void AnimateGlows()
    {
        float pulse = Mathf.PingPong(Time.time * glowPulseSpeed, 1f);
        float alphaOffset = pulse * glowIntensity;
        
        for (int i = 0; i < playerCircleGlows.Count; i++)
        {
            if (playerCircleGlows[i] != null && slotStates[i].isActive)
            {
                Color currentColor = playerCircleGlows[i].color;
                currentColor.a = baseGlowAlpha + alphaOffset;
                playerCircleGlows[i].color = currentColor;
            }
        }
    }
}

[System.Serializable]
public class PlayerSlotState
{
    public string playerId;
    public string username;
    public bool isActive;
    public bool isLocalPlayer;
    public bool isReady;
    public bool isTyping;
    public bool hasSubmitted;
    
    public void Reset()
    {
        playerId = null;
        username = null;
        isActive = false;
        isLocalPlayer = false;
        isReady = false;
        isTyping = false;
        hasSubmitted = false;
    }
}
