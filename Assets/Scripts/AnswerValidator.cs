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
        var database = WordDatabase.Instance;
        foreach (var categoryAnswers in roundData.allAnswers)
        {
            var category = categoryAnswers.Key;
            var answerGroups = new Dictionary<string, List<PlayerAnswer>>();
            foreach (var answer in categoryAnswers.Value)
            {
                if (!AlphabetManager.StartsWithSelectedLetter(answer.answer) ||
                    !database.TryResolveAnswer(category, answer.answer, out string answerId))
                {
                    answer.answerType = AnswerType.Invalid;
                    answer.score = INVALID_ANSWER_SCORE;
                    continue;
                }

                if (!answerGroups.TryGetValue(answerId, out var matches))
                {
                    matches = new List<PlayerAnswer>();
                    answerGroups.Add(answerId, matches);
                }
                matches.Add(answer);
            }

            foreach (var matches in answerGroups.Values)
            {
                bool shared = matches.Count > 1;
                foreach (var answer in matches)
                {
                    answer.score = shared ? SAME_ANSWER_SCORE : DIFFERENT_ANSWER_SCORE;
                    answer.answerType = shared ? AnswerType.Shared : AnswerType.Unique;
                }
            }
        }

        CalculateRoundScores(roundData);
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
