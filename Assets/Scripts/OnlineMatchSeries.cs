using System;
using System.Linq;
using Photon.Pun;
using Photon.Realtime;
using Hashtable = ExitGames.Client.Photon.Hashtable;

internal static class OnlineMatchSeries
{
    public const string FormatKey = "BestOfThree";
    public const string RoundKey = "SeriesRound";
    public const string LettersKey = "SeriesLetters";
    public const string FirstActorKey = "SeriesFirstActor";
    public const string ReadyKey = "SeriesReady";
    private const string ScoresKey = "SeriesScores";
    private const int MaxRounds = 3;
    private const int WinsToClinch = 2;

    public static bool IsActive => PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom.MaxPlayers == 2 &&
        PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(FormatKey, out object format) && format is true;

    public static int RoundNumber => IsActive &&
        PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(RoundKey, out object round) && round is int number
        ? number : 1;

    public static string Letters => IsActive &&
        PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(LettersKey, out object letters) && letters is string history
        ? history : string.Empty;

    public static bool LocalPlayerIsFirst => IsActive &&
        PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(FirstActorKey, out object actor) &&
        actor is int actorNumber && PhotonNetwork.LocalPlayer.ActorNumber == actorNumber;

    public static Standings Scoreboard
    {
        get
        {
            if (!IsActive || !PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(ScoresKey, out object value) ||
                !(value is int[] scores)) return default;

            return new Standings(scores);
        }
    }

    public static void PublishResult(int round, int localScore, int opponentScore)
    {
        if (!IsActive || !PhotonNetwork.IsMasterClient || PhotonNetwork.CurrentRoom.PlayerCount != 2 ||
            round != RoundNumber || Scoreboard.CompletedRounds != round - 1) return;

        Player opponent = PhotonNetwork.PlayerListOthers[0];
        if (opponent.IsInactive) return;

        bool localFirst = LocalPlayerIsFirst;
        int[] scores = Scoreboard.Scores.Concat(localFirst
            ? new[] { localScore, opponentScore }
            : new[] { opponentScore, localScore }).ToArray();
        PhotonNetwork.CurrentRoom.SetCustomProperties(new Hashtable { { ScoresKey, scores } },
            new Hashtable { { RoundKey, round } });
    }

    public static void ReadyForNextRound(int round)
    {
        if (!IsActive || round != RoundNumber || Scoreboard.CompletedRounds != round || Scoreboard.IsFinal) return;

        PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { { ReadyKey, ReadyToken(round) } });
    }

    public static bool CanAdvance()
    {
        if (!PhotonNetwork.IsMasterClient || !IsActive || PhotonNetwork.CurrentRoom.PlayerCount != 2 ||
            Scoreboard.CompletedRounds != RoundNumber || Scoreboard.IsFinal) return false;

        string token = ReadyToken(RoundNumber);
        return PhotonNetwork.PlayerList.All(player => !player.IsInactive &&
            player.CustomProperties.TryGetValue(ReadyKey, out object ready) && ready is string value && value == token);
    }

    private static string ReadyToken(int round) => PhotonNetwork.CurrentRoom.Name + ":" + round;

    public readonly struct Standings
    {
        private readonly int[] scores;
        public int[] Scores => scores ?? Array.Empty<int>();
        public int CompletedRounds => Scores.Length / 2;

        public int FirstWins { get; }
        public int SecondWins { get; }
        public bool IsFinal => FirstWins >= WinsToClinch || SecondWins >= WinsToClinch || CompletedRounds >= MaxRounds;

        public Standings(int[] scores)
        {
            this.scores = scores;
            FirstWins = 0;
            SecondWins = 0;
            for (int index = 0; index + 1 < scores.Length; index += 2)
            {
                if (scores[index] > scores[index + 1]) FirstWins++;
                if (scores[index + 1] > scores[index]) SecondWins++;
            }
        }
    }
}
