using System;

public enum PowerUpType
{
    DoubleScore,
    TimeFreeze,
    AutoFill
}

[Serializable]
public class PowerUpUsageTracker
{
    public int doubleScoreUsed;
    public int timeFreezeUsed;
    public int autoFillUsed;

    public const int DOUBLE_SCORE_LIMIT = 1;
    public const int TIME_FREEZE_LIMIT = 2;
    public const int AUTO_FILL_LIMIT = 2;

    public PowerUpUsageTracker()
    {
        doubleScoreUsed = 0;
        timeFreezeUsed = 0;
        autoFillUsed = 0;
    }

    public bool CanUse(PowerUpType type)
    {
        switch (type)
        {
            case PowerUpType.DoubleScore:
                return doubleScoreUsed < DOUBLE_SCORE_LIMIT;
            case PowerUpType.TimeFreeze:
                return timeFreezeUsed < TIME_FREEZE_LIMIT;
            case PowerUpType.AutoFill:
                return autoFillUsed < AUTO_FILL_LIMIT;
            default:
                return false;
        }
    }

    public void MarkUsed(PowerUpType type)
    {
        switch (type)
        {
            case PowerUpType.DoubleScore:
                doubleScoreUsed++;
                break;
            case PowerUpType.TimeFreeze:
                timeFreezeUsed++;
                break;
            case PowerUpType.AutoFill:
                autoFillUsed++;
                break;
        }
    }

    public int GetUsedCount(PowerUpType type)
    {
        switch (type)
        {
            case PowerUpType.DoubleScore:
                return doubleScoreUsed;
            case PowerUpType.TimeFreeze:
                return timeFreezeUsed;
            case PowerUpType.AutoFill:
                return autoFillUsed;
            default:
                return 0;
        }
    }

    public int GetLimit(PowerUpType type)
    {
        switch (type)
        {
            case PowerUpType.DoubleScore:
                return DOUBLE_SCORE_LIMIT;
            case PowerUpType.TimeFreeze:
                return TIME_FREEZE_LIMIT;
            case PowerUpType.AutoFill:
                return AUTO_FILL_LIMIT;
            default:
                return 0;
        }
    }

    public void Reset()
    {
        doubleScoreUsed = 0;
        timeFreezeUsed = 0;
        autoFillUsed = 0;
    }
}
