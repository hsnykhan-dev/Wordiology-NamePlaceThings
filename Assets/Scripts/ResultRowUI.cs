using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ResultRowUI : MonoBehaviour
{
    [Header("UI Elements")]
    public Image categoryIcon;
    public TextMeshProUGUI yourAnswerText;
    public TextMeshProUGUI yourScoreText;
    public TextMeshProUGUI opponentScoreText;
    public TextMeshProUGUI opponentAnswerText;

    [Header("Score Colors")]
    public Color uniqueCorrectColor = new Color(0.2f, 0.8f, 0.2f);
    public Color sameCorrectColor = new Color(0.3f, 0.5f, 1f);
    public Color wrongColor = new Color(1f, 0.2f, 0.2f);

    public void Initialize(Category category, Sprite icon, string yourAnswer, int yourScore, string opponentAnswer, int opponentScore)
    {
        if (categoryIcon != null && icon != null)
        {
            categoryIcon.sprite = icon;
        }

        if (yourAnswerText != null)
        {
            yourAnswerText.text = string.IsNullOrEmpty(yourAnswer) ? "-" : yourAnswer;
        }

        if (opponentAnswerText != null)
        {
            opponentAnswerText.text = string.IsNullOrEmpty(opponentAnswer) ? "-" : opponentAnswer;
        }

        SetScoreText(yourScoreText, yourScore, yourAnswer, opponentAnswer);
        SetScoreText(opponentScoreText, opponentScore, opponentAnswer, yourAnswer);
    }

    private void SetScoreText(TextMeshProUGUI scoreText, int score, string answer, string otherAnswer)
    {
        if (scoreText == null) return;

        if (score == 0)
        {
            scoreText.text = "0";
            scoreText.color = wrongColor;
        }
        else if (score == 5)
        {
            scoreText.text = "+ 5";
            scoreText.color = sameCorrectColor;
        }
        else if (score == 10)
        {
            scoreText.text = "+ 10";
            scoreText.color = uniqueCorrectColor;
        }
        else
        {
            scoreText.text = $"+ {score}";
            scoreText.color = uniqueCorrectColor;
        }
    }
}
