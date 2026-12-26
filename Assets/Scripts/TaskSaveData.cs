using System;
using System.Collections.Generic;

/// <summary>Runtime progress state for a single task.</summary>
[Serializable]
public class TaskProgressData
{
    public string taskId;
    public int    currentProgress;
    public bool   isClaimed;

    /// <summary>Returns true when progress meets or exceeds the target.</summary>
    public bool IsComplete(int targetCount) => currentProgress >= targetCount;

    /// <summary>Returns true when the task is done but the reward has not been collected yet.</summary>
    public bool IsClaimable(int targetCount) => IsComplete(targetCount) && !isClaimed;
}

/// <summary>Full daily-task state stored in PlayFab UserData as JSON.</summary>
[Serializable]
public class DailyTasksSaveData
{
    /// <summary>UTC Unix timestamp (seconds) of the last daily reset.</summary>
    public long lastResetUtcSeconds;

    public List<TaskProgressData> progressList = new List<TaskProgressData>();
}
