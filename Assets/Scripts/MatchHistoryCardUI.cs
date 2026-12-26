using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class MatchHistoryCardUI : MonoBehaviour
{
    [Header("Player Section (Left)")]
    [SerializeField] private Image playerAvatarImage;
    [SerializeField] private TextMeshProUGUI playerNameText;
    [SerializeField] private TextMeshProUGUI resultText;
    
    [Header("Center Section")]
    [SerializeField] private TextMeshProUGUI xpText;
    [SerializeField] private TextMeshProUGUI matchDetailsText;
    
    [Header("Opponent Section (Right)")]
    [SerializeField] private Transform opponentsContainer;
    [SerializeField] private GameObject opponentItemPrefab;
    
    [Header("Colors")]
    [SerializeField] private Color winColor = new Color(0.4f, 0.8f, 0.4f);
    [SerializeField] private Color loseColor = new Color(0.8f, 0.4f, 0.4f);
    [SerializeField] private Color drawColor = new Color(0.8f, 0.8f, 0.4f);
    
    private List<GameObject> spawnedOpponents = new List<GameObject>();
    
    /// <summary>Populates the card with the given match history entry data.</summary>
    public void Setup(MatchHistoryEntry entry)
    {
        if (playerNameText != null)
            playerNameText.text = "You";

        LoadPlayerAvatar();
        SetupResult(entry.result);
        
        if (xpText != null)
            xpText.text = $"+{entry.totalXP} XP";
        
        if (matchDetailsText != null)
        {
            string mode = entry.isAIMatch ? "AI" : $"{entry.playerCount} player";
            string difficulty = GetDifficultyText(entry.difficulty);
            matchDetailsText.text = $"{mode} - {difficulty}";
        }
        
        SetupOpponents(entry);
    }

    /// <summary>Loads the local player's current avatar directly via AvatarManager.</summary>
    private void LoadPlayerAvatar()
    {
        if (playerAvatarImage == null) return;

        if (AvatarManager.Instance != null)
        {
            string avatarName = AvatarManager.Instance.GetCurrentAvatarName();
            Sprite sprite = AvatarManager.Instance.LoadAvatarSprite(avatarName);
            if (sprite != null)
            {
                playerAvatarImage.sprite = sprite;
                playerAvatarImage.preserveAspect = true;
            }
        }
    }
    
    private void SetupResult(MatchResult result)
    {
        if (resultText == null) return;
        
        switch (result)
        {
            case MatchResult.Win:
                resultText.text = "WIN";
                resultText.color = winColor;
                break;
            case MatchResult.Lose:
                resultText.text = "LOSE";
                resultText.color = loseColor;
                break;
            case MatchResult.Draw:
                resultText.text = "DRAW";
                resultText.color = drawColor;
                break;
        }
    }
    
    private void SetupOpponents(MatchHistoryEntry entry)
    {
        ClearOpponents();
        
        if (opponentsContainer == null || opponentItemPrefab == null) return;
        if (entry.opponents == null || entry.opponents.Count == 0) return;
        
        foreach (var opponent in entry.opponents)
        {
            GameObject opponentObj = Instantiate(opponentItemPrefab, opponentsContainer);
            MatchHistoryOpponentUI opponentUI = opponentObj.GetComponent<MatchHistoryOpponentUI>();
            if (opponentUI != null)
                opponentUI.Setup(opponent);
            
            spawnedOpponents.Add(opponentObj);
        }
    }
    
    private void ClearOpponents()
    {
        foreach (var opponent in spawnedOpponents)
        {
            if (opponent != null)
                Destroy(opponent);
        }
        spawnedOpponents.Clear();
    }
    
    private string GetDifficultyText(GameDifficulty difficulty)
    {
        return difficulty switch
        {
            GameDifficulty.Easy   => "Easy",
            GameDifficulty.Medium => "Medium",
            GameDifficulty.Hard   => "Hard",
            _                     => "Unknown"
        };
    }
    
    private void OnDestroy()
    {
        ClearOpponents();
    }
}
