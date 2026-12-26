using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class XPRewardDisplay : MonoBehaviour
{
    [Header("UI References")]
    public GameObject rewardPanel;
    public CanvasGroup panelCanvasGroup;
    public TextMeshProUGUI earnedXPText;
    public TextMeshProUGUI totalXPText;
    public TextMeshProUGUI rankText;
    public Image progressBar;
    public GameObject rankUpIndicator;
    public TextMeshProUGUI bonusText;
    
    [Header("Animation Settings")]
    public float delayBeforeShow = 1.5f;
    public float fadeDuration = 0.5f;
    public float numberCountDuration = 1f;
    public float progressFillDuration = 1f;
    
    private void Start()
    {
        if (XPManager.Instance != null)
        {
            XPManager.Instance.OnXPGained += OnXPGained;
        }
        
        if (rewardPanel != null)
        {
            rewardPanel.SetActive(false);
        }
        
        if (rankUpIndicator != null)
        {
            rankUpIndicator.SetActive(false);
        }
    }
    
    private void OnDestroy()
    {
        if (XPManager.Instance != null)
        {
            XPManager.Instance.OnXPGained -= OnXPGained;
        }
    }
    
    private void OnXPGained(XPGainResult result)
    {
        StartCoroutine(ShowXPReward(result));
    }
    
    private IEnumerator ShowXPReward(XPGainResult result)
    {
        yield return new WaitForSeconds(delayBeforeShow);
        
        if (rewardPanel != null)
        {
            rewardPanel.SetActive(true);
        }
        
        if (panelCanvasGroup != null)
        {
            panelCanvasGroup.alpha = 0f;
            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                panelCanvasGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / fadeDuration);
                yield return null;
            }
            panelCanvasGroup.alpha = 1f;
        }
        
        yield return StartCoroutine(AnimateXPNumber(result));
        
        yield return StartCoroutine(AnimateProgressBar(result));
        
        if (result.isRankUp && rankUpIndicator != null)
        {
            rankUpIndicator.SetActive(true);
            yield return StartCoroutine(AnimateRankUp());
        }
    }
    
    private IEnumerator AnimateXPNumber(XPGainResult result)
    {
        string bonusInfo = "";
        if (result.isFirstWin)
        {
            bonusInfo += "\n<color=yellow>+50 First Win Bonus</color>";
        }
        if (result.winStreakBonus > 0)
        {
            bonusInfo += $"\n<color=orange>+{result.winStreakBonus} Win Streak ({result.currentWinStreak})</color>";
        }
        
        if (bonusText != null && !string.IsNullOrEmpty(bonusInfo))
        {
            bonusText.text = bonusInfo;
        }
        
        float elapsed = 0f;
        int displayXP = 0;
        
        while (elapsed < numberCountDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / numberCountDuration;
            displayXP = Mathf.RoundToInt(Mathf.Lerp(0, result.earnedXP, t));
            
            if (earnedXPText != null)
            {
                earnedXPText.text = $"+{displayXP} XP";
            }
            
            yield return null;
        }
        
        if (earnedXPText != null)
        {
            earnedXPText.text = $"+{result.earnedXP} XP";
        }
        
        if (totalXPText != null)
        {
            totalXPText.text = $"Total: {result.newXP} XP";
        }
    }
    
    private IEnumerator AnimateProgressBar(XPGainResult result)
    {
        if (rankText != null)
        {
            rankText.text = result.oldRank.GetFullRankName();
        }
        
        if (progressBar != null)
        {
            float startFill = result.oldRank.progress;
            float endFill = result.isRankUp ? 1f : result.newRank.progress;
            
            float elapsed = 0f;
            while (elapsed < progressFillDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / progressFillDuration;
                progressBar.fillAmount = Mathf.Lerp(startFill, endFill, t);
                yield return null;
            }
            
            progressBar.fillAmount = endFill;
            
            if (result.isRankUp)
            {
                yield return new WaitForSeconds(0.3f);
                progressBar.fillAmount = 0f;
                
                if (rankText != null)
                {
                    rankText.text = result.newRank.GetFullRankName();
                }
                
                elapsed = 0f;
                while (elapsed < progressFillDuration * 0.5f)
                {
                    elapsed += Time.deltaTime;
                    float t = elapsed / (progressFillDuration * 0.5f);
                    progressBar.fillAmount = Mathf.Lerp(0f, result.newRank.progress, t);
                    yield return null;
                }
                
                progressBar.fillAmount = result.newRank.progress;
            }
        }
    }
    
    private IEnumerator AnimateRankUp()
    {
        if (rankUpIndicator == null) yield break;
        
        Transform indicatorTransform = rankUpIndicator.transform;
        Vector3 originalScale = indicatorTransform.localScale;
        indicatorTransform.localScale = Vector3.zero;
        
        float duration = 0.5f;
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            float scale = Mathf.Lerp(0f, 1.2f, t);
            indicatorTransform.localScale = originalScale * scale;
            yield return null;
        }
        
        elapsed = 0f;
        while (elapsed < 0.2f)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / 0.2f;
            float scale = Mathf.Lerp(1.2f, 1f, t);
            indicatorTransform.localScale = originalScale * scale;
            yield return null;
        }
        
        indicatorTransform.localScale = originalScale;
        
        Debug.Log("<color=lime>🎉 RANK UP ANIMATION COMPLETE!</color>");
    }
}
