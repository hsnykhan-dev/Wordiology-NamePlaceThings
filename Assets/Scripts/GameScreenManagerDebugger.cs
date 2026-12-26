using UnityEngine;

public class GameScreenManagerDebugger : MonoBehaviour
{
    private void Awake()
    {
        Debug.Log($"<color=yellow>========== GameScreenManagerDebugger Awake ==========</color>");
        Debug.Log($"<color=yellow>GameObject active: {gameObject.activeSelf}</color>");
        Debug.Log($"<color=yellow>GameObject activeInHierarchy: {gameObject.activeInHierarchy}</color>");
        Debug.Log($"<color=yellow>Scene: {gameObject.scene.name}</color>");
        
        Debug.Log($"<color=yellow>Components on this GameObject:</color>");
        foreach (Component comp in GetComponents<Component>())
        {
            Debug.Log($"  - {comp.GetType().Name}");
        }
    }

    private void OnEnable()
    {
        Debug.Log($"<color=lime>✓ GameScreenManager OnEnable - GameObject is now active</color>");
        Debug.LogWarning($"Stack trace:\n{System.Environment.StackTrace}");
    }

    private void OnDisable()
    {
        Debug.LogError($"<color=red>✗ GameScreenManager OnDisable - GameObject was DISABLED!</color>");
        Debug.LogError($"Stack trace:\n{System.Environment.StackTrace}");
    }

    private void Start()
    {
        Debug.Log($"<color=cyan>GameScreenManagerDebugger Start called</color>");
        Debug.Log($"<color=cyan>GameObject still active: {gameObject.activeSelf}</color>");
    }

    private void OnDestroy()
    {
        Debug.LogWarning($"<color=orange>GameScreenManager being destroyed!</color>");
        Debug.LogWarning($"Stack trace:\n{System.Environment.StackTrace}");
    }
}
