using UnityEngine;
using System.Collections;

public class NotificationButtonAnimator : MonoBehaviour
{
    [Header("Animation Settings")]
    [SerializeField] private AnimationType animationType = AnimationType.Shake;
    [SerializeField] private float animationSpeed = 1f;
    [SerializeField] private float shakeIntensity = 10f;
    [SerializeField] private float rotationAngle = 15f;
    
    [Header("Animation Interval")]
    [SerializeField] private float animationDuration = 0.5f;
    [SerializeField] private float pauseDuration = 2f;
    
    private bool isAnimating = false;
    private Coroutine animationCoroutine;
    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private RectTransform rectTransform;
    
    public enum AnimationType
    {
        Shake,
        Rotate,
        Bounce
    }
    
    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        
        if (rectTransform != null)
        {
            originalPosition = rectTransform.localPosition;
            originalRotation = rectTransform.localRotation;
        }
    }
    
    public void StartNotificationAnimation()
    {
        if (isAnimating) return;
        
        isAnimating = true;
        
        if (animationCoroutine != null)
        {
            StopCoroutine(animationCoroutine);
        }
        
        animationCoroutine = StartCoroutine(AnimationLoop());
    }
    
    public void StopNotificationAnimation()
    {
        isAnimating = false;
        
        if (animationCoroutine != null)
        {
            StopCoroutine(animationCoroutine);
            animationCoroutine = null;
        }
        
        ResetTransform();
    }
    
    private IEnumerator AnimationLoop()
    {
        while (isAnimating)
        {
            switch (animationType)
            {
                case AnimationType.Shake:
                    yield return StartCoroutine(ShakeAnimation());
                    break;
                    
                case AnimationType.Rotate:
                    yield return StartCoroutine(RotateAnimation());
                    break;
                    
                case AnimationType.Bounce:
                    yield return StartCoroutine(BounceAnimation());
                    break;
            }
            
            ResetTransform();
            
            yield return new WaitForSeconds(pauseDuration);
        }
    }
    
    private IEnumerator ShakeAnimation()
    {
        float elapsed = 0f;
        
        while (elapsed < animationDuration)
        {
            float offsetX = Random.Range(-shakeIntensity, shakeIntensity);
            float offsetY = Random.Range(-shakeIntensity, shakeIntensity);
            
            if (rectTransform != null)
            {
                rectTransform.localPosition = originalPosition + new Vector3(offsetX, offsetY, 0);
            }
            
            elapsed += Time.deltaTime;
            yield return null;
        }
    }
    
    private IEnumerator RotateAnimation()
    {
        float elapsed = 0f;
        
        while (elapsed < animationDuration)
        {
            float t = elapsed / animationDuration;
            float angle = Mathf.Sin(t * Mathf.PI * 4 * animationSpeed) * rotationAngle;
            
            if (rectTransform != null)
            {
                rectTransform.localRotation = originalRotation * Quaternion.Euler(0, 0, angle);
            }
            
            elapsed += Time.deltaTime;
            yield return null;
        }
    }
    
    private IEnumerator BounceAnimation()
    {
        float elapsed = 0f;
        
        while (elapsed < animationDuration)
        {
            float t = elapsed / animationDuration;
            float bounce = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2 * animationSpeed)) * shakeIntensity;
            
            if (rectTransform != null)
            {
                rectTransform.localPosition = originalPosition + new Vector3(0, bounce, 0);
            }
            
            elapsed += Time.deltaTime;
            yield return null;
        }
    }
    
    private void ResetTransform()
    {
        if (rectTransform != null)
        {
            rectTransform.localPosition = originalPosition;
            rectTransform.localRotation = originalRotation;
        }
    }
    
    private void OnDisable()
    {
        StopNotificationAnimation();
    }
}
