using UnityEngine;

[DefaultExecutionOrder(-2000)]
public class KeepGameObjectActive : MonoBehaviour
{
    private void Awake()
    {
        Debug.Log($"<color=magenta>KeepGameObjectActive: GameObject active = {gameObject.activeSelf}</color>");
        
        if (!gameObject.activeSelf)
        {
            Debug.LogError("<color=red>!!! GameObject was disabled! Force enabling...</color>");
            gameObject.SetActive(true);
        }
    }

    private void OnEnable()
    {
        Debug.Log("<color=lime>KeepGameObjectActive: OnEnable</color>");
    }

    private void LateUpdate()
    {
        // Aggressively check every frame
        if (!gameObject.activeSelf)
        {
            Debug.LogError($"<color=red>!!! GameObject was disabled at frame {Time.frameCount}! Re-enabling...</color>");
            gameObject.SetActive(true);
        }
    }

        private void OnDisable()
    {
        if (Application.isPlaying && Time.frameCount > 1)
        {
            Debug.LogWarning($"<color=orange>GameObject {gameObject.name} was disabled during gameplay at frame {Time.frameCount}</color>");
        }
    }

}
