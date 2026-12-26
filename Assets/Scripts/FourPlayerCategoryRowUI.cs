using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections.Generic;

public class FourPlayerCategoryRowUI : MonoBehaviour
{
    [Header("Category Info")]
    [SerializeField] private Image categoryIcon;
    
    [Header("Player 1 Data")]
    [SerializeField] private TextMeshProUGUI player1AnswerText;
    [SerializeField] private TextMeshProUGUI player1ScoreText;
    
    [Header("Player 2 Data")]
    [SerializeField] private TextMeshProUGUI player2AnswerText;
    [SerializeField] private TextMeshProUGUI player2ScoreText;
    
    [Header("Player 3 Data")]
    [SerializeField] private TextMeshProUGUI player3AnswerText;
    [SerializeField] private TextMeshProUGUI player3ScoreText;
    
    [Header("Player 4 Data")]
    [SerializeField] private TextMeshProUGUI player4AnswerText;
    [SerializeField] private TextMeshProUGUI player4ScoreText;
    
    public void Setup(string category, List<PlayerMatchScore> playerScores)
    {
        SetCategoryIcon(category);
        
        for (int i = 0; i < playerScores.Count && i < 4; i++)
        {
            PlayerMatchScore playerScore = playerScores[i];
            
            string answer = "";
            int score = 0;
            
            if (playerScore.categoryAnswers.ContainsKey(category))
            {
                answer = playerScore.categoryAnswers[category];
            }
            
            if (playerScore.categoryScores.ContainsKey(category))
            {
                score = playerScore.categoryScores[category];
            }
            
            if (string.IsNullOrWhiteSpace(answer))
            {
                answer = "-";
            }
            
            SetPlayerData(i, answer, score);
        }
    }
    
    private void SetPlayerData(int playerIndex, string answer, int score)
    {
        TextMeshProUGUI answerText = null;
        TextMeshProUGUI scoreText = null;
        
        switch (playerIndex)
        {
            case 0:
                answerText = player1AnswerText;
                scoreText = player1ScoreText;
                break;
            case 1:
                answerText = player2AnswerText;
                scoreText = player2ScoreText;
                break;
            case 2:
                answerText = player3AnswerText;
                scoreText = player3ScoreText;
                break;
            case 3:
                answerText = player4AnswerText;
                scoreText = player4ScoreText;
                break;
        }
        
        if (answerText != null)
        {
            answerText.text = answer;
        }
        
        if (scoreText != null)
        {
            scoreText.text = score.ToString();
            
            if (score == 10)
            {
                scoreText.color = Color.green;
            }
            else if (score == 5)
            {
                scoreText.color = Color.yellow;
            }
            else
            {
                scoreText.color = Color.red;
            }
        }
    }
    
    private void SetCategoryIcon(string category)
    {
        if (categoryIcon == null)
            return;
        
        if (CategoryIconMapper.Instance == null)
            return;
        
        Category categoryEnum;
        if (System.Enum.TryParse(category, out categoryEnum))
        {
            Sprite icon = CategoryIconMapper.Instance.GetGameScreenIcon(categoryEnum);
            if (icon != null)
            {
                categoryIcon.sprite = icon;
            }
        }
    }
}
