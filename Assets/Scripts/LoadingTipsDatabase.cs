using System.Collections.Generic;
using UnityEngine;

public class LoadingTipsDatabase : MonoBehaviour
{
    private static LoadingTipsDatabase instance;
    public static LoadingTipsDatabase Instance => instance;

    private readonly List<string> randomMessages = new List<string>
    {
        "Synchronizing with your overconfidence",
        "Calibrating your creativity",
        "Loading brilliant ideas",
        "Preparing the challenge",
        "Shuffling the possibilities",
        "Warming up the competition",
        "Getting ready for battle",
        "Preparing your opponent",
        "Loading the fun",
        "Initializing the game"
    };

    private readonly List<string> gameTips = new List<string>
    {
        "Tip: Unique Answers Earn More Points",
        "Tip: Think fast but stay creative",
        "Tip: Different answers = Higher scores",
        "Tip: The AI is competitive, be clever",
        "Tip: Every category counts",
        "Tip: Speed matters, but so does accuracy",
        "Tip: Obscure answers can win the game",
        "Tip: Watch the timer carefully",
        "Tip: The AI learns from patterns",
        "Tip: First letter must match"
    };

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    public string GetRandomMessage()
    {
        return randomMessages[Random.Range(0, randomMessages.Count)];
    }

    public string GetRandomTip()
    {
        return gameTips[Random.Range(0, gameTips.Count)];
    }
}
