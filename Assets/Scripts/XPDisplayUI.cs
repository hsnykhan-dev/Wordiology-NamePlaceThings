using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class XPDisplayUI : MonoBehaviour
{
    [Header("UI References")]
    public TextMeshProUGUI rankText;
    public TextMeshProUGUI xpText;
    public Image progressBar;
    public CanvasGroup canvasGroup;
    
    [Header("Animation Settings")]
    public float animationDuration = 1f;
    public AnimationCurve animationCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    
    private RankInfo currentRank;
    private int displayedXP;
    
    private void Start()
    {
        if (XPManager.Instance != null)
        {
            XPManager.Instance.OnRankUpdated += UpdateDisplay;
            XPManager.Instance.OnXPGained += OnXPGained;
            
            UpdateDisplay(XPManager.Instance.GetCurrentRank());
        }
    }
    
    private void OnDestroy()
    {
        if (XPManager.Instance != null)
        {
            XPManager.Instance.OnRankUpdated -= UpdateDisplay;
            XPManager.Instance.OnXPGained -= OnXPGained;
        }
    }
    
    public void UpdateDisplay(RankInfo rankInfo)
    {
        currentRank = rankInfo;
        
        if (rankText != null)
        {
            rankText.text = rankInfo.GetFullRankName();
        }
        
        if (xpText != null)
        {
            xpText.text = $"{rankInfo.currentXP} XP";
        }
        
        if (progressBar != null)
        {
            progressBar.fillAmount = rankInfo.progress;
        }
    }
    
    private void OnXPGained(XPGainResult result)
    {
        StartCoroutine(AnimateXPGain(result));
    }
    
    private IEnumerator AnimateXPGain(XPGainResult result)
    {
        float elapsed = 0f;
        int startXP = result.oldXP;
        int endXP = result.newXP;
        float startProgress = result.oldRank.progress;
        float endProgress = result.newRank.progress;
        
        while (elapsed < animationDuration)
        {
            elapsed += Time.deltaTime;
            float t = animationCurve.Evaluate(elapsed / animationDuration);
            
            int currentDisplayXP = Mathf.RoundToInt(Mathf.Lerp(startXP, endXP, t));
            float currentProgress = Mathf.Lerp(startProgress, endProgress, t);
            
            if (xpText != null)
            {
                xpText.text = $"{currentDisplayXP} XP";
            }
            
            if (progressBar != null)
            {
                progressBar.fillAmount = currentProgress;
            }
            
            yield return null;
        }
        
        if (xpText != null)
        {
            xpText.text = $"{endXP} XP";
        }
        
        if (progressBar != null)
        {
            progressBar.fillAmount = endProgress;
        }
        
        if (result.isRankUp)
        {
            if (rankText != null)
            {
                rankText.text = result.newRank.GetFullRankName();
            }
            
            StartCoroutine(PlayRankUpEffect());
        }
    }
    
    private IEnumerator PlayRankUpEffect()
    {
        if (canvasGroup != null)
        {
            float duration = 0.5f;
            for (int i = 0; i < 3; i++)
            {
                float elapsed = 0f;
                while (elapsed < duration / 6f)
                {
                    elapsed += Time.deltaTime;
                    canvasGroup.alpha = Mathf.Lerp(1f, 1.5f, elapsed / (duration / 6f));
                    yield return null;
                }
                
                elapsed = 0f;
                while (elapsed < duration / 6f)
                {
                    elapsed += Time.deltaTime;
                    canvasGroup.alpha = Mathf.Lerp(1.5f, 1f, elapsed / (duration / 6f));
                    yield return null;
                }
            }
            
            canvasGroup.alpha = 1f;
        }
        
        Debug.Log("<color=lime>🎊 RANK UP! New rank achieved!</color>");
    }
    
    public void Show()
    {
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 1f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }
        else
        {
            gameObject.SetActive(true);
        }
    }
    
    public void Hide()
    {
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }
        else
        {
            gameObject.SetActive(false);
        }
    }
}
