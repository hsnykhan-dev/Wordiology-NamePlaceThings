using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GameScreenController : MonoBehaviour
{
    [Header("Countdown")]
    public GameObject countdownContainer;
    public TextMeshProUGUI countdownText;
    
    [Header("Game Screen Elements")]
    public GameObject gameScreen;
    public RectTransform header;
    public RectTransform categoryScrollView;
    public RectTransform submitButton;
    
    [Header("Countdown Settings")]
    public float countdownNumberDuration = 0.8f;
    public float countdownScaleDuration = 0.3f;
    public float countdownTextScale = 1.8f;
    
    [Header("Element Animation Settings")]
    public float elementAnimationDuration = 0.5f;
    public float elementSlideDistance = 50f;
    public float delayBetweenElements = 0.1f;
    public float delayBeforeFirstElement = 0.3f;

    private bool isReady = false;
    private bool countdownComplete = false;

    private void Start()
    {
        StartCoroutine(InitializeGameScreen());
    }

    private IEnumerator InitializeGameScreen()
    {
        PrepareScene();

        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.SetOverlayAlpha(0.3f, true);
        }

        StartCoroutine(AnimateGameElementsDuringCountdown());

        yield return StartCoroutine(ShowCountdown());

        countdownComplete = true;

        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.FadeIn(0.3f, 0f, null);
        }

        yield return new WaitForSeconds(elementAnimationDuration);

        CompleteInitialization();
    }

    private void PrepareScene()
    {
        if (gameScreen != null)
        {
            gameScreen.SetActive(true);
        }

        if (countdownContainer != null)
        {
            countdownContainer.SetActive(false);
        }

        PrepareElementsForAnimation();
    }

    private IEnumerator ShowCountdown()
    {
        if (countdownContainer != null && countdownText != null)
        {
            countdownContainer.SetActive(true);
            
            yield return StartCoroutine(ShowCountdownNumber(3));
            yield return StartCoroutine(ShowCountdownNumber(2));
            yield return StartCoroutine(ShowCountdownNumber(1));
            
            countdownContainer.SetActive(false);
        }
        else
        {
            yield return new WaitForSeconds(2.4f);
        }
    }

    private IEnumerator ShowCountdownNumber(int number)
    {
        if (countdownText == null) yield break;

        countdownText.text = number.ToString();
        countdownText.transform.localScale = Vector3.zero;

        float elapsed = 0f;
        while (elapsed < countdownScaleDuration)
        {
            float scale = Mathf.Lerp(0f, countdownTextScale, Mathf.SmoothStep(0f, 1f, elapsed / countdownScaleDuration));
            countdownText.transform.localScale = Vector3.one * scale;
            elapsed += Time.deltaTime;
            yield return null;
        }

        countdownText.transform.localScale = Vector3.one * countdownTextScale;
        
        float holdDuration = countdownNumberDuration - countdownScaleDuration;
        yield return new WaitForSeconds(holdDuration);
    }

    private void PrepareElementsForAnimation()
    {
        RectTransform[] elements = new RectTransform[] { header, categoryScrollView, submitButton };
        
        foreach (RectTransform element in elements)
        {
            if (element != null)
            {
                CanvasGroup cg = element.GetComponent<CanvasGroup>();
                if (cg == null)
                {
                    cg = element.gameObject.AddComponent<CanvasGroup>();
                }
                cg.alpha = 0f;
                
                Vector2 originalPos = element.anchoredPosition;
                element.anchoredPosition = new Vector2(originalPos.x, originalPos.y - elementSlideDistance);
            }
        }
    }

    private IEnumerator AnimateGameElementsDuringCountdown()
    {
        yield return new WaitForSeconds(delayBeforeFirstElement);

        RectTransform[] elements = new RectTransform[] { header, categoryScrollView, submitButton };
        
        for (int i = 0; i < elements.Length; i++)
        {
            if (elements[i] != null)
            {
                StartCoroutine(SlideAndFadeElement(elements[i]));
                yield return new WaitForSeconds(delayBetweenElements);
            }
        }
    }

    private IEnumerator SlideAndFadeElement(RectTransform element)
    {
        CanvasGroup cg = element.GetComponent<CanvasGroup>();
        Vector2 startPos = element.anchoredPosition;
        Vector2 endPos = new Vector2(startPos.x, startPos.y + elementSlideDistance);
        
        float elapsed = 0f;
        
        while (elapsed < elementAnimationDuration)
        {
            float t = Mathf.SmoothStep(0f, 1f, elapsed / elementAnimationDuration);
            
            if (cg != null)
            {
                cg.alpha = t;
            }
            
            element.anchoredPosition = Vector2.Lerp(startPos, endPos, t);
            
            elapsed += Time.deltaTime;
            yield return null;
        }
        
        if (cg != null)
        {
            cg.alpha = 1f;
        }
        element.anchoredPosition = endPos;
    }

    private void CompleteInitialization()
    {
        isReady = true;
        
        RoundManager roundManager = GetComponent<RoundManager>();
        if (roundManager != null)
        {
            roundManager.EnableGameInput();
        }
    }

    public bool IsReady()
    {
        return isReady;
    }

    public bool IsCountdownComplete()
    {
        return countdownComplete;
    }
}
