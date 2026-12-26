using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class AnimatedCategoryRow : MonoBehaviour
{
    [Header("UI Elements")]
    public Image categoryIcon;
    public CanvasGroup iconCanvasGroup;
    
    [Header("Player 1 (Left)")]
    public TextMeshProUGUI player1AnswerText;
    public CanvasGroup player1AnswerGroup;
    public TextMeshProUGUI player1ScoreText;
    public CanvasGroup player1ScoreGroup;
    
    [Header("Player 2 (Right)")]
    public TextMeshProUGUI player2AnswerText;
    public CanvasGroup player2AnswerGroup;
    public TextMeshProUGUI player2ScoreText;
    public CanvasGroup player2ScoreGroup;
    
    private int player1Score;
    private int player2Score;

    public void Setup(Category category, Sprite icon, string player1Answer, int player1Score, string player2Answer, int player2Score)
    {
        this.player1Score = player1Score;
        this.player2Score = player2Score;
        
        if (categoryIcon != null && icon != null)
            categoryIcon.sprite = icon;
        
        if (player1AnswerText != null)
            player1AnswerText.text = string.IsNullOrEmpty(player1Answer) ? "-" : player1Answer;
        
        if (player2AnswerText != null)
            player2AnswerText.text = string.IsNullOrEmpty(player2Answer) ? "-" : player2Answer;
        
        if (player1ScoreText != null)
        {
            player1ScoreText.text = player1Score > 0 ? "+" + player1Score : "0";
            player1ScoreText.color = GetScoreColor(player1Score);
        }
        
        if (player2ScoreText != null)
        {
            player2ScoreText.text = player2Score > 0 ? "+" + player2Score : "0";
            player2ScoreText.color = GetScoreColor(player2Score);
        }
        
        if (iconCanvasGroup != null) iconCanvasGroup.alpha = 0f;
        if (player1AnswerGroup != null) player1AnswerGroup.alpha = 0f;
        if (player2AnswerGroup != null) player2AnswerGroup.alpha = 0f;
        if (player1ScoreGroup != null) player1ScoreGroup.alpha = 0f;
        if (player2ScoreGroup != null) player2ScoreGroup.alpha = 0f;
    }

    public IEnumerator AnimateReveal(float duration)
    {
        yield return StartCoroutine(FadeIn(iconCanvasGroup, duration * 0.5f));
        
        yield return new WaitForSeconds(0.1f);
        
        StartCoroutine(FadeIn(player1AnswerGroup, duration));
        yield return StartCoroutine(FadeIn(player2AnswerGroup, duration));
        
        yield return new WaitForSeconds(0.1f);
        
        StartCoroutine(FadeIn(player1ScoreGroup, duration * 0.5f));
        yield return StartCoroutine(FadeIn(player2ScoreGroup, duration * 0.5f));
    }

    private IEnumerator FadeIn(CanvasGroup group, float duration)
    {
        if (group == null) yield break;
        
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            group.alpha = elapsed / duration;
            yield return null;
        }
        
        group.alpha = 1f;
    }

    private Color GetScoreColor(int score)
    {
        if (score == 10) return new Color(0.3f, 0.8f, 0.3f);
        if (score == 5) return new Color(0.9f, 0.9f, 0.3f);
        return new Color(0.8f, 0.3f, 0.3f);
    }

    public Vector3 GetPlayer1ScorePosition()
    {
        return player1ScoreText != null ? player1ScoreText.transform.position : transform.position;
    }

    public Vector3 GetPlayer2ScorePosition()
    {
        return player2ScoreText != null ? player2ScoreText.transform.position : transform.position;
    }
}
