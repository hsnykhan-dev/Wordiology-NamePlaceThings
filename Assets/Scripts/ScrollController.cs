using UnityEngine;
using UnityEngine.UI;

public class ScrollController : MonoBehaviour
{
    [Header("References")]
    public ScrollRect scrollRect;
    public Button scrollDownButton;
    public Button scrollUpButton;
    
    [Header("Settings")]
    public float scrollAmount = 0.3f;
    public float scrollSpeed = 5f;
    public float visibilityThreshold = 0.05f;

    private float targetScrollPosition;
    private bool isScrolling;
    private RectTransform contentRect;
    private RectTransform viewportRect;

    private void Start()
    {
        if (scrollDownButton != null)
        {
            scrollDownButton.onClick.AddListener(ScrollDown);
        }

        if (scrollUpButton != null)
        {
            scrollUpButton.onClick.AddListener(ScrollUp);
        }
        
        if (scrollRect != null)
        {
            contentRect = scrollRect.content;
            viewportRect = scrollRect.viewport;
        }
        
        targetScrollPosition = 1f;
        
        UpdateScrollButtonVisibility();
    }

    private void Update()
    {
        if (isScrolling && scrollRect != null)
        {
            scrollRect.verticalNormalizedPosition = Mathf.Lerp(
                scrollRect.verticalNormalizedPosition,
                targetScrollPosition,
                Time.deltaTime * scrollSpeed
            );

            if (Mathf.Abs(scrollRect.verticalNormalizedPosition - targetScrollPosition) < 0.01f)
            {
                scrollRect.verticalNormalizedPosition = targetScrollPosition;
                isScrolling = false;
            }
        }

        UpdateScrollButtonVisibility();
    }

    public void ScrollDown()
    {
        targetScrollPosition = Mathf.Max(0f, scrollRect.verticalNormalizedPosition - scrollAmount);
        isScrolling = true;
    }

    public void ScrollUp()
    {
        targetScrollPosition = Mathf.Min(1f, scrollRect.verticalNormalizedPosition + scrollAmount);
        isScrolling = true;
    }

    private void UpdateScrollButtonVisibility()
    {
        if (scrollRect == null) return;

        bool isScrollable = IsContentScrollable();

        if (!isScrollable)
        {
            if (scrollDownButton != null)
            {
                scrollDownButton.gameObject.SetActive(false);
            }

            if (scrollUpButton != null)
            {
                scrollUpButton.gameObject.SetActive(false);
            }
            return;
        }

        float scrollPosition = scrollRect.verticalNormalizedPosition;
        
        if (scrollDownButton != null)
        {
            scrollDownButton.gameObject.SetActive(scrollPosition > visibilityThreshold);
        }

        if (scrollUpButton != null)
        {
            scrollUpButton.gameObject.SetActive(scrollPosition < (1f - visibilityThreshold));
        }
    }

    private bool IsContentScrollable()
    {
        if (contentRect == null || viewportRect == null)
            return false;

        float contentHeight = contentRect.rect.height;
        float viewportHeight = viewportRect.rect.height;

        return contentHeight > viewportHeight + 1f;
    }

    public void ForceUpdateVisibility()
    {
        UpdateScrollButtonVisibility();
    }
}
