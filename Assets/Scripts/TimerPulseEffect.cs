using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class TimerPulseEffect : MonoBehaviour
{
    [Header("Pulse Settings")]
    [SerializeField] private float pulseSpeed = 2f;
    [SerializeField] private float pulseIntensity = 0.3f;
    
    [Header("Color Thresholds")]
    [SerializeField] private Color greenColor = new Color(0.3f, 1f, 0.3f);
    [SerializeField] private Color blueColor = new Color(0.4f, 0.7f, 1f);
    [SerializeField] private Color redColor = new Color(1f, 0.3f, 0.3f);
    
    [SerializeField] private float greenThreshold = 40f;
    [SerializeField] private float redThreshold = 10f;
    
    private Image glowImage;
    private float baseAlpha = 0.5f;
    
    private void Awake()
    {
        glowImage = GetComponent<Image>();
    }
    
    public void UpdatePulse(float timeRemaining)
    {
        if (glowImage == null) return;
        
        Color targetColor = GetColorForTime(timeRemaining);
        
        float pulse = Mathf.PingPong(Time.time * pulseSpeed, 1f);
        float alpha = baseAlpha + (pulse * pulseIntensity);
        
        targetColor.a = alpha;
        glowImage.color = targetColor;
    }
    
    private Color GetColorForTime(float timeRemaining)
    {
        if (timeRemaining > greenThreshold)
        {
            return greenColor;
        }
        else if (timeRemaining > redThreshold)
        {
            return blueColor;
        }
        else
        {
            return redColor;
        }
    }
    
    public void ResetPulse()
    {
        if (glowImage != null)
        {
            Color color = greenColor;
            color.a = baseAlpha;
            glowImage.color = color;
        }
    }
}
