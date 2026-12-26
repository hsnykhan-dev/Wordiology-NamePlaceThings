#if false

using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class GameInviteAutoStart : MonoBehaviour
{
    private void Start()
    {
        if (GameInviteManager.Instance != null)
        {
            GameInviteManager.Instance.OnSentInviteAccepted += OnMyInviteAccepted;
        }
    }

    private void OnDestroy()
    {
        if (GameInviteManager.Instance != null)
        {
            GameInviteManager.Instance.OnSentInviteAccepted -= OnMyInviteAccepted;
        }
    }

    private async void OnMyInviteAccepted(GameInvite invite)
    {
        Debug.Log($"<color=lime>🎮 {invite.receiverUsername} accepted your invite! Loading match...</color>");

        if (PlayFabAuthManager.Instance != null && PlayFabAuthManager.Instance.IsAuthenticated)
        {
            string myId = PlayFabAuthManager.Instance.PlayFabId;

            string matchId = invite.matchId;

            if (string.IsNullOrEmpty(matchId))
            {
                Debug.LogError("<color=red>No matchId in invite!</color>");
                return;
            }

            PlayerPrefs.SetString("GameMode", "Friend");
            PlayerPrefs.SetString("Difficulty", invite.difficulty);
            PlayerPrefs.SetInt("PlayerCount", invite.playerCount);
            PlayerPrefs.SetString("OpponentId", invite.receiverId);
            PlayerPrefs.SetString("MatchId", matchId);
            PlayerPrefs.Save();

            Debug.Log($"<color=lime>✓ Player 1 loading match: {matchId}</color>");

            if (SceneTransitionManager.Instance != null)
            {
                SceneTransitionManager.Instance.LoadScene("Loading Screen");
            }
            else
            {
                SceneManager.LoadScene("Loading Screen");
            }
        }
    }
}
#endif

