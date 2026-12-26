using UnityEngine;

/// <summary>
/// ScriptableObject that describes a single mission task.
/// Create one asset per task via Assets > Create > Tasks > Task Definition.
/// All reward values are configured here in the Inspector.
/// </summary>
[CreateAssetMenu(fileName = "TaskDefinition", menuName = "Tasks/Task Definition")]
public class TaskDefinition : ScriptableObject
{
    [Header("Task Info")]
    [Tooltip("Unique identifier used as the PlayFab storage key. Never change after release.")]
    public string taskId;

    [Tooltip("Human-readable label shown on the task card.")]
    public string displayName;

    public TaskType taskType;

    [Tooltip("How many actions are required to complete this task.")]
    public int targetCount = 1;

    [Header("Reward")]
    public TaskRewardType rewardType;

    [Tooltip("How many units of the reward are granted on claim.")]
    public int rewardAmount = 50;

    [Tooltip("Icon displayed next to the reward amount on the card.")]
    public Sprite rewardIcon;
}
