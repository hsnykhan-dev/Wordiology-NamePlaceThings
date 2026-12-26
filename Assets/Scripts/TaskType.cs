/// <summary>Defines the category of action a task tracks.</summary>
public enum TaskType
{
    DailyLogin,
    WinMatches,
    UsePowerUps,
    PlayAIMatches,
    PlayMultiplayerMatches,
    WinHardMatches,
    SpendCoins
}

/// <summary>Defines what reward is granted when a task is claimed.</summary>
public enum TaskRewardType
{
    Coins,
    Energy,
    DoubleScore,
    TimeFreeze,
    AutoFill
}
