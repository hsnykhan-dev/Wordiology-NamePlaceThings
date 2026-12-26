public static class PhotonRoomPropertyKeys
{
    public const string PLAYER_COUNT = "PlayerCount";
    public const string MAX_PLAYERS = "MaxPlayers";
    public const string DIFFICULTY = "Difficulty";
    public const string MATCH_ID = "MatchId";
    public const string HOST_ID = "HostId";
    public const string IS_FRIEND_MATCH = "IsFriendMatch";
    public const string MATCH_STATUS = "MatchStatus";
    
    // 4-Player specific
    public const string PLAYER_SLOTS = "PlayerSlots";
    public const string LOBBY_STATUS = "LobbyStatus";
    public const string READY_PLAYERS = "ReadyPlayers";
}

public static class LobbyStatus
{
    public const string WAITING = "Waiting";
    public const string READY = "Ready";
    public const string STARTING = "Starting";
}
