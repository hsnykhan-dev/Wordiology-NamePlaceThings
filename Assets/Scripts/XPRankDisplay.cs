using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class XPRankDisplay : MonoBehaviour
{
    [Header("UI References")]
    public TextMeshProUGUI rankText;
    public TextMeshProUGUI xpText;
    public Image progressBarFill;
    public Image rankBadgeImage;
    public CanvasGroup canvasGroup;
    
    [Header("Animation Settings")]
    public float numberAnimationDuration = 1f;
    public float progressBarAnimationDuration = 1f;
    
    [Header("Optional Celebration")]
    public GameObject rankUpEffect;
    public AudioClip rankUpSound;
    
    private RankInfo currentRank;
    private int displayedXP;
    private bool isAnimating;
    private RankBadgeDatabase badgeDatabase;
    
    private void Start()
    {
        badgeDatabase = Resources.Load<RankBadgeDatabase>("RankBadgeDatabase");
        if (badgeDatabase == null)
        {
            Debug.LogWarning("<color=yellow>⚠️ RankBadgeDatabase not found in Resources folder</color>");
        }
        
        if (XPManager.Instance != null)
        {
            XPManager.Instance.OnXPGained += OnXPGained;
            XPManager.Instance.OnRankUpdated += OnRankUpdated;
            
            RefreshDisplay();
        }
        else
        {
            Debug.LogWarning("<color=yellow>⚠️ XPManager not found</color>");
        }
    }
    
    private void OnDestroy()
    {
        if (XPManager.Instance != null)
        {
            XPManager.Instance.OnXPGained -= OnXPGained;
            XPManager.Instance.OnRankUpdated -= OnRankUpdated;
        }
    }
    
    public void RefreshDisplay()
    {
        if (XPManager.Instance == null) return;
        
        currentRank = XPManager.Instance.GetCurrentRank();
        displayedXP = XPManager.Instance.GetCurrentXP();
        
        UpdateUI(false);
    }
    
    private void UpdateUI(bool animate)
    {
        if (currentRank == null) return;
        
        if (rankText != null)
        {
            rankText.text = currentRank.GetFullRankName();
        }
        
        if (xpText != null)
        {
            xpText.text = $"{displayedXP} XP";
        }
        
        if (rankBadgeImage != null && badgeDatabase != null)
        {
            Sprite badgeSprite = badgeDatabase.GetBadgeForRank(currentRank);
            if (badgeSprite != null)
            {
                rankBadgeImage.sprite = badgeSprite;
            }
        }
        
        if (progressBarFill != null)
        {
            if (animate && !isAnimating)
            {
                StartCoroutine(AnimateProgressBar(currentRank.progress));
            }
            else
            {
                progressBarFill.fillAmount = currentRank.progress;
            }
        }
    }
    
    private void OnXPGained(XPGainResult result)
    {
        if (isAnimating) return;
        
        StartCoroutine(AnimateXPGain(result));
    }
    
    private void OnRankUpdated(RankInfo newRank)
    {
        currentRank = newRank;
    }
    
    private IEnumerator AnimateXPGain(XPGainResult result)
    {
        isAnimating = true;
        
        float elapsed = 0f;
        int startXP = result.oldXP;
        int endXP = result.newXP;
        
        while (elapsed < numberAnimationDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / numberAnimationDuration;
            
            displayedXP = Mathf.RoundToInt(Mathf.Lerp(startXP, endXP, t));
            
            if (xpText != null)
            {
                xpText.text = $"{displayedXP} XP";
            }
            
            yield return null;
        }
        
        displayedXP = endXP;
        if (xpText != null)
        {
            xpText.text = $"{displayedXP} XP";
        }
        
        if (result.isRankUp)
        {
            yield return StartCoroutine(AnimateProgressBar(0f));
            yield return new WaitForSeconds(0.2f);
            
            if (rankText != null)
            {
                rankText.text = result.newRank.GetFullRankName();
            }
            
            if (rankUpEffect != null)
            {
                rankUpEffect.SetActive(true);
                yield return new WaitForSeconds(1f);
                rankUpEffect.SetActive(false);
            }
            
            if (rankUpSound != null && AudioSource.FindAnyObjectByType<AudioSource>() != null)
            {
                AudioSource.FindAnyObjectByType<AudioSource>().PlayOneShot(rankUpSound);
            }
            
            Debug.Log($"<color=lime>🎉 RANK UP! {result.newRank.GetFullRankName()}</color>");
        }
        
        yield return StartCoroutine(AnimateProgressBar(result.newRank.progress));
        
        isAnimating = false;
    }
    
    private IEnumerator AnimateProgressBar(float targetFill)
    {
        if (progressBarFill == null) yield break;
        
        float startFill = progressBarFill.fillAmount;
        float elapsed = 0f;
        
        while (elapsed < progressBarAnimationDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / progressBarAnimationDuration;
            
            progressBarFill.fillAmount = Mathf.Lerp(startFill, targetFill, t);
            
            yield return null;
        }
        
        progressBarFill.fillAmount = targetFill;
    }
    
    public void ShowXPGainPopup(int earnedXP, bool isFirstWin, int streakBonus)
    {
        string message = $"+{earnedXP} XP";
        
        if (isFirstWin)
        {
            message += " (First Win!)";
        }
        
        if (streakBonus > 0)
        {
            message += $" +{streakBonus} Streak";
        }
        
        Debug.Log($"<color=lime>💎 {message}</color>");
    }
}
