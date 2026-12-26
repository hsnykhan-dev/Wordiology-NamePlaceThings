using UnityEngine;

[DefaultExecutionOrder(-1000)]
public class GameScreenManagerForceEnable : MonoBehaviour
{
    private void Awake()
    {
        Debug.Log($"<color=magenta>========== GameScreenManagerForceEnable Awake ==========</color>");
        Debug.Log($"<color=magenta>GameObject active BEFORE force enable: {gameObject.activeSelf}</color>");
        
        if (!gameObject.activeSelf)
        {
            Debug.LogWarning("<color=red>!!! GameObject was DISABLED in Awake! Forcing enable...</color>");
        }
        
        gameObject.SetActive(true);
        
        Debug.Log($"<color=lime>✓ GameObject active AFTER force enable: {gameObject.activeSelf}</color>");
    }

    private void OnEnable()
    {
        Debug.Log($"<color=lime>✓ GameScreenManagerForceEnable OnEnable called</color>");
    }

    private void Start()
    {
        Debug.Log($"<color=cyan>GameScreenManagerForceEnable Start - GameObject still active: {gameObject.activeSelf}</color>");
    }
}
