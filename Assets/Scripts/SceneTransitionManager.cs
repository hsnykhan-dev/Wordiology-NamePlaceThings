using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance { get; private set; }

    [Header("Transition Overlay")]
    public Image transitionOverlay;
    public CanvasGroup transitionCanvasGroup;

    [Header("Settings")]
    public float fadeOutDuration = 0.5f;
    public float fadeInDuration = 0.5f;
    public Color overlayColor = Color.black;

    private bool isTransitioning = false;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            SetupTransitionOverlay();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void SetupTransitionOverlay()
    {
        if (transitionOverlay != null)
        {
            transitionOverlay.color = overlayColor;
            transitionOverlay.raycastTarget = true;
            Canvas canvas = transitionOverlay.GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                canvas.sortingOrder = 999;
            }
        }

        if (transitionCanvasGroup == null && transitionOverlay != null)
        {
            transitionCanvasGroup = transitionOverlay.gameObject.AddComponent<CanvasGroup>();
        }

        if (transitionCanvasGroup != null)
        {
            transitionCanvasGroup.alpha = 0f;
            transitionCanvasGroup.blocksRaycasts = false;
        }
    }

    public void LoadScene(string sceneName, Action onFadeOutComplete = null, Action onSceneLoaded = null)
    {
        if (!isTransitioning)
        {
            StartCoroutine(TransitionToScene(sceneName, onFadeOutComplete, onSceneLoaded));
        }
    }

    public void FadeOut(float duration = -1f, Action onComplete = null)
    {
        float fadeDuration = duration > 0 ? duration : fadeOutDuration;
        StartCoroutine(FadeCoroutine(0f, 1f, fadeDuration, true, onComplete));
    }

    public void FadeIn(float duration = -1f, float targetAlpha = 0f, Action onComplete = null)
    {
        float fadeDuration = duration > 0 ? duration : fadeInDuration;
        StartCoroutine(FadeCoroutine(transitionCanvasGroup.alpha, targetAlpha, fadeDuration, false, onComplete));
    }

    private IEnumerator TransitionToScene(string sceneName, Action onFadeOutComplete, Action onSceneLoaded)
    {
        isTransitioning = true;

        // Only fade out if the overlay is properly set up
        if (transitionCanvasGroup != null)
            yield return StartCoroutine(FadeCoroutine(0f, 1f, fadeOutDuration, true, null));

        onFadeOutComplete?.Invoke();

        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
        asyncLoad.allowSceneActivation = true;

        while (!asyncLoad.isDone)
        {
            yield return null;
        }

        yield return new WaitForSeconds(0.1f);

        onSceneLoaded?.Invoke();

        // Only fade in if the overlay is properly set up
        if (transitionCanvasGroup != null)
            yield return StartCoroutine(FadeCoroutine(1f, 0f, fadeInDuration, false, null));

        isTransitioning = false;
    }

    private IEnumerator FadeCoroutine(float startAlpha, float targetAlpha, float duration, bool blockRaycasts, Action onComplete)
    {
        if (transitionCanvasGroup == null) yield break;

        transitionCanvasGroup.blocksRaycasts = blockRaycasts;
        
        float elapsed = 0f;
        while (elapsed < duration)
        {
            transitionCanvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / duration);
            elapsed += Time.deltaTime;
            yield return null;
        }

        transitionCanvasGroup.alpha = targetAlpha;

        if (targetAlpha <= 0f)
        {
            transitionCanvasGroup.blocksRaycasts = false;
        }

        onComplete?.Invoke();
    }

    public bool IsTransitioning()
    {
        return isTransitioning;
    }

    public void SetOverlayAlpha(float alpha, bool blockRaycasts = true)
    {
        if (transitionCanvasGroup != null)
        {
            transitionCanvasGroup.alpha = alpha;
            transitionCanvasGroup.blocksRaycasts = blockRaycasts;
        }
    }
}
