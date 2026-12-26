using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class AnswerValidator : MonoBehaviour
{
    private const int DIFFERENT_ANSWER_SCORE = 10;
    private const int SAME_ANSWER_SCORE = 5;
    private const int INVALID_ANSWER_SCORE = 0;

    private Dictionary<Category, HashSet<string>> globalUsedAnswers;

    private void Awake()
    {
        globalUsedAnswers = new Dictionary<Category, HashSet<string>>();
        foreach (Category category in System.Enum.GetValues(typeof(Category)))
        {
            globalUsedAnswers[category] = new HashSet<string>();
        }
        Debug.Log("<color=cyan>AnswerValidator initialized with new scoring system.</color>");
    }

    public void ResetGame()
    {
        foreach (var category in globalUsedAnswers.Keys.ToList())
        {
            globalUsedAnswers[category].Clear();
        }
        Debug.Log("<color=lime>===== NEW GAME STARTED - All answer history cleared =====</color>");
    }

    public void ValidateAndScoreAnswers(RoundData roundData)
{
    Debug.Log($"<color=cyan>========== VALIDATING ANSWERS (Letter: {AlphabetManager.GetSelectedLetter()}) ==========</color>");

    foreach (Category category in System.Enum.GetValues(typeof(Category)))
    {
        if (!roundData.allAnswers.ContainsKey(category))
            continue;

        List<PlayerAnswer> categoryAnswers = roundData.allAnswers[category];

        Debug.Log($"<color=yellow>----- Category: {category} -----</color>");

        Dictionary<string, List<PlayerAnswer>> answerGroups = new Dictionary<string, List<PlayerAnswer>>();

        foreach (PlayerAnswer answer in categoryAnswers)
        {
            if (string.IsNullOrWhiteSpace(answer.answer))
            {
                answer.answerType = AnswerType.Invalid;
                answer.score = INVALID_ANSWER_SCORE;
                Debug.Log($"[{answer.playerName}] Empty answer → Invalid ({INVALID_ANSWER_SCORE} points)");
                continue;
            }

            string normalizedAnswer = answer.answer.Trim().ToLower();
            Debug.Log($"[{answer.playerName}] Raw: '{answer.answer}' | Normalized: '{normalizedAnswer}'");

            // NEW: Check if answer starts with selected letter
            if (!AlphabetManager.StartsWithSelectedLetter(answer.answer))
            {
                answer.answerType = AnswerType.Invalid;
                answer.score = INVALID_ANSWER_SCORE;
                Debug.Log($"<color=red>[{answer.playerName}] '{answer.answer}' → {INVALID_ANSWER_SCORE} points (WRONG STARTING LETTER)</color>");
                continue;
            }

            if (!answerGroups.ContainsKey(normalizedAnswer))
            {
                answerGroups[normalizedAnswer] = new List<PlayerAnswer>();
            }
            answerGroups[normalizedAnswer].Add(answer);
        }

        foreach (var group in answerGroups)
        {
            string normalizedAnswer = group.Key;
            List<PlayerAnswer> answersWithSameName = group.Value;
            bool isSameAsOpponent = answersWithSameName.Count > 1;

            Debug.Log($"\nProcessing answer: '{normalizedAnswer}' (submitted by {answersWithSameName.Count} player(s))");

            bool inDatabase = WordDatabase.Instance.IsValidWord(category, normalizedAnswer);
            Debug.Log($"Database check for '{normalizedAnswer}' → {(inDatabase ? "FOUND" : "NOT FOUND")}");

            foreach (PlayerAnswer answer in answersWithSameName)
            {
                int score;

                if (!inDatabase)
                {
                    score = INVALID_ANSWER_SCORE;
                    answer.answerType = AnswerType.Invalid;
                    Debug.Log($"<color=red>[{answer.playerName}] '{normalizedAnswer}' → {score} points (NOT IN DATABASE)</color>");
                }
                else if (isSameAsOpponent)
                {
                    score = SAME_ANSWER_SCORE;
                    answer.answerType = AnswerType.Shared;
                    Debug.Log($"<color=yellow>[{answer.playerName}] '{normalizedAnswer}' → {score} points (SAME AS OPPONENT)</color>");
                }
                else
                {
                    score = DIFFERENT_ANSWER_SCORE;
                    answer.answerType = AnswerType.Unique;
                    Debug.Log($"<color=lime>[{answer.playerName}] '{normalizedAnswer}' → {score} points (DIFFERENT FROM OPPONENT)</color>");
                }

                answer.score = score;
            }
        }
    }

    CalculateRoundScores(roundData);
    
    Debug.Log($"<color=cyan>========== FINAL SCORES ==========</color>");
    foreach (var kvp in roundData.playerScores)
    {
        Debug.Log($"<color=lime>{kvp.Key}: {kvp.Value} points</color>");
    }
}


    private void CalculateRoundScores(RoundData roundData)
    {
        roundData.playerScores.Clear();

        foreach (var categoryAnswers in roundData.allAnswers.Values)
        {
            foreach (PlayerAnswer answer in categoryAnswers)
            {
                if (!roundData.playerScores.ContainsKey(answer.playerName))
                {
                    roundData.playerScores[answer.playerName] = 0;
                }

                roundData.playerScores[answer.playerName] += answer.score;
            }
        }
    }
}
