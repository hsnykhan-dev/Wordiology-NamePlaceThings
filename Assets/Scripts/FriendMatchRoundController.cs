using UnityEngine;
using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using System;

public class FriendMatchRoundController : MonoBehaviour
{
    private RoundManager roundManager;
    private bool localPlayerFinished = false;
    private bool opponentFinished = false;
    private bool roundEnded = false;

    private void Awake()
    {
        roundManager = GetComponent<RoundManager>();
    }

    private void Start()
    {
        if (PlayerPrefs.GetString("GameMode", "AI") != "Friend") return;

        if (PhotonMatchManager.Instance != null)
        {
            PhotonMatchManager.Instance.OnOpponentAnswerUpdated += OnOpponentAnswerUpdated;
            PhotonMatchManager.Instance.OnOpponentFinished += OnOpponentFinished;
            opponentFinished = PhotonMatchManager.HaveOpponentsFinished();
        }
    }

    private void OnOpponentAnswerUpdated(string category, string answer)
    {
        Debug.Log($"<color=cyan>🔄 Opponent typed: {category} = '{answer}'</color>");
    }

    private void OnOpponentFinished()
    {
        if (roundEnded) return;

        Debug.Log("<color=yellow>⚡ Opponent finished!</color>");
        opponentFinished = true;

        if (localPlayerFinished) TriggerMultiplayerRoundEnd();
    }

    public void OnLocalPlayerFinished()
    {
        if (roundEnded) return;

        Debug.Log("<color=cyan>🎮 Local player finished!</color>");
        localPlayerFinished = true;

        if (opponentFinished)
        {
            TriggerMultiplayerRoundEnd();
        }
        else
        {
            Debug.Log("<color=cyan>⏳ Waiting for opponent to finish...</color>");
        }
    }

    private void TriggerMultiplayerRoundEnd()
    {
        if (roundEnded) return;
        roundEnded = true;

        Debug.Log("<color=lime>✓✓✓ Both players finished! Building RoundData...</color>");

        RoundData currentRound = roundManager.GetCurrentRoundData();
        if (currentRound == null)
        {
            Debug.LogError("<color=red>RoundData is null!</color>");
            return;
        }

        AddOpponentAnswersToRoundData(currentRound);
        AddDoubleScoreStatusToRoundData(currentRound);

        Debug.Log("<color=lime>🏁 Round complete! Showing results...</color>");
        roundManager.TriggerMultiplayerRoundEnd();
    }

    private void AddOpponentAnswersToRoundData(RoundData roundData)
    {
        if (PhotonMatchManager.Instance == null)
        {
            Debug.LogError("<color=red>PhotonMatchManager is null!</color>");
            return;
        }

        var opponentAnswers = PhotonMatchManager.Instance.GetOpponentAnswers();
        
        if (opponentAnswers.Count == 0)
        {
            Debug.LogWarning("<color=yellow>⚠ No opponent answers found</color>");
            return;
        }

        string opponentName = GetOpponentName();

        foreach (var kvp in opponentAnswers)
        {
            if (System.Enum.TryParse<Category>(kvp.Key, true, out Category category))
            {
                PlayerAnswer answer = new PlayerAnswer(opponentName, category, kvp.Value);
                roundData.AddAnswer(answer);
                Debug.Log($"<color=cyan>Added opponent answer: {category} = '{kvp.Value}' (player: {opponentName})</color>");
            }
        }

        Debug.Log($"<color=lime>✓ Added {opponentAnswers.Count} opponent answers to RoundData</color>");
    }
    
    private void AddDoubleScoreStatusToRoundData(RoundData roundData)
    {
        if (PowerUpManager.Instance != null && PowerUpManager.Instance.isDoubleScoreActive)
        {
            string localPlayerName = GetLocalPlayerName();
            roundData.MarkPlayerUsedDoubleScore(localPlayerName);
        }
        
        if (PhotonMatchManager.Instance != null)
        {
            Player opponent = PhotonMatchManager.Instance.GetOpponentPlayer();
            if (opponent != null && opponent.CustomProperties.ContainsKey("doubleScore"))
            {
                bool opponentUsedDoubleScore = (bool)opponent.CustomProperties["doubleScore"];
                if (opponentUsedDoubleScore)
                {
                    string opponentName = GetOpponentName();
                    roundData.MarkPlayerUsedDoubleScore(opponentName);
                }
            }
        }
    }
    
    private string GetLocalPlayerName()
    {
        if (PlayFabAuthManager.Instance != null && PlayFabAuthManager.Instance.IsAuthenticated)
        {
            return PlayFabAuthManager.Instance.Username ?? "Player";
        }
        else if (Photon.Pun.PhotonNetwork.IsConnected)
        {
            return Photon.Pun.PhotonNetwork.LocalPlayer.NickName;
        }
        return "Player";
    }

    private string GetOpponentName()
    {
        if (PhotonMatchManager.Instance == null) return "Opponent";

        Player opponent = PhotonMatchManager.Instance.GetOpponentPlayer();
        if (opponent == null) return "Opponent";

        string opponentId = opponent.UserId;
        
        if (!string.IsNullOrEmpty(opponentId) && opponentId.StartsWith("PF_"))
        {
            opponentId = opponentId.Substring(3);
        }

        if (!string.IsNullOrEmpty(opponentId) && PlayFabFriendsManager.Instance != null)
        {
            var friendsList = PlayFabFriendsManager.Instance.GetFriendsList();
            var opponentFriend = friendsList.Find(f => f.playFabId == opponentId);

            if (opponentFriend != null)
            {
                Debug.Log($"<color=lime>✓ Opponent name: {opponentFriend.username}</color>");
                return opponentFriend.username;
            }
        }

        if (!string.IsNullOrEmpty(opponent.NickName))
        {
            return opponent.NickName;
        }

        return "Opponent";
    }

    private void OnDestroy()
    {
        if (PhotonMatchManager.Instance != null)
        {
            PhotonMatchManager.Instance.OnOpponentAnswerUpdated -= OnOpponentAnswerUpdated;
            PhotonMatchManager.Instance.OnOpponentFinished -= OnOpponentFinished;
        }
    }
}
