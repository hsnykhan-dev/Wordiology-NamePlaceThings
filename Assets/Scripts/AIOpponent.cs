using System.Collections.Generic;
using UnityEngine;

public enum AIDifficulty
{
    Easy,
    Medium,
    Hard
}

public class AIOpponent : MonoBehaviour
{
    public string aiPlayerName = "AI Bot";
    public AIDifficulty difficulty = AIDifficulty.Medium;

    private const float EASY_ANSWER_CHANCE = 0.6f;
    private const float MEDIUM_ANSWER_CHANCE = 0.75f;
    private const float HARD_ANSWER_CHANCE = 0.90f;

    public List<PlayerAnswer> GenerateAnswers(List<Category> activeCategories, Dictionary<Category, List<PlayerAnswer>> allAnswers = null)
{
    List<PlayerAnswer> answers = new List<PlayerAnswer>();
    float baseAnswerChance = GetAnswerChance();
    char selectedLetter = AlphabetManager.GetSelectedLetter();

    Debug.Log($"<color=cyan>🤖 AI generating answers starting with '{selectedLetter}' (Difficulty: {difficulty})</color>");

    List<string> existingWords = new List<string>();
    if (allAnswers != null)
    {
        foreach (var categoryAnswers in allAnswers.Values)
        {
            foreach (var answer in categoryAnswers)
            {
                if (!string.IsNullOrWhiteSpace(answer.answer))
                {
                    existingWords.Add(answer.answer.Trim().ToLower());
                }
            }
        }
        Debug.Log($"<color=cyan>🤖 AI excluding {existingWords.Count} existing words from players</color>");
    }

    foreach (Category category in activeCategories)
    {
        float randomVariation = Random.Range(-0.1f, 0.1f);
        float answerChance = Mathf.Clamp01(baseAnswerChance + randomVariation);
        
        if (Random.value <= answerChance)
        {
            string word = WordDatabase.Instance.GetRandomWordStartingWith(category, selectedLetter, existingWords);
            if (word != null)
            {
                answers.Add(new PlayerAnswer(aiPlayerName, category, word));
                existingWords.Add(word.ToLower());
                Debug.Log($"<color=lime>🤖 AI answer for {category}: {word}</color>");
            }
            else
            {
                Debug.LogWarning($"<color=yellow>🤖 AI couldn't find unique word for {category} starting with '{selectedLetter}'</color>");
            }
        }
        else
        {
            Debug.Log($"<color=yellow>🤖 AI skipped {category} (human-like behavior)</color>");
        }
    }

    Debug.Log($"<color=cyan>🤖 AI completed {answers.Count}/{activeCategories.Count} categories</color>");
    return answers;
}


    private float GetAnswerChance()
    {
        return difficulty switch
        {
            AIDifficulty.Easy => EASY_ANSWER_CHANCE,
            AIDifficulty.Medium => MEDIUM_ANSWER_CHANCE,
            AIDifficulty.Hard => HARD_ANSWER_CHANCE,
            _ => MEDIUM_ANSWER_CHANCE
        };
    }
}
