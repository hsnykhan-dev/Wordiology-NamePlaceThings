#if false

using UnityEngine;
using UnityEngine.SceneManagement;

public class WorldChallengeAutoStart : MonoBehaviour
{
    private void Start()
    {
        if (WorldChallengeManager.Instance != null)
        {
            WorldChallengeManager.Instance.OnSentChallengeAccepted += OnChallengeAccepted;
            Debug.Log("<color=cyan>✓ WorldChallengeAutoStart subscribed to challenge acceptance</color>");
        }
        else
        {
            Debug.LogWarning("<color=yellow>WorldChallengeManager not ready yet, will retry...</color>");
        }
    }

    private void OnChallengeAccepted(WorldChallenge challenge)
    {
        Debug.Log($"<color=lime>🎮 Your world challenge was accepted by someone! Starting match...</color>");
        Debug.Log($"<color=cyan>Challenge ID: {challenge.challengeId}, Match ID: {challenge.matchId}, Accepted By: {challenge.acceptedBy}</color>");

        if (string.IsNullOrEmpty(challenge.matchId))
        {
            Debug.LogError("<color=red>No matchId in challenge!</color>");
            return;
        }

        if (string.IsNullOrEmpty(challenge.acceptedBy))
        {
            Debug.LogError("<color=red>No acceptedBy in challenge!</color>");
            return;
        }

        PlayerPrefs.SetString("GameMode", "World");
        PlayerPrefs.SetString("Difficulty", challenge.difficulty);
        PlayerPrefs.SetInt("PlayerCount", challenge.playerCount);
        PlayerPrefs.SetString("MatchId", challenge.matchId);
        PlayerPrefs.SetString("OpponentId", challenge.acceptedBy);
        PlayerPrefs.Save();

        Debug.Log($"<color=lime>✓ Sender loading match: {challenge.matchId} against {challenge.acceptedBy}</color>");

        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.LoadScene("Loading Screen");
        }
        else
        {
            SceneManager.LoadScene("Loading Screen");
        }
    }

    private void OnDestroy()
    {
        if (WorldChallengeManager.Instance != null)
        {
            WorldChallengeManager.Instance.OnSentChallengeAccepted -= OnChallengeAccepted;
        }
    }
}
#endif
