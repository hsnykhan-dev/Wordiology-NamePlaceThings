using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ResultScreenXPDisplay : MonoBehaviour
{
    [Header("Title Area (Trophy + Win Text)")]
    public GameObject titleArea;
    public CanvasGroup titleCanvasGroup;
    
    [Header("Rank Display Area")]
    public GameObject rankDisplayArea;
    public CanvasGroup rankDisplayCanvasGroup;
    public Image rankBadgeIcon;
    public TextMeshProUGUI tierRankNameText;
    public Image progressBarFill;
    public TextMeshProUGUI currentTargetXPText;
    
    [Header("XP Earned Display (Horizontal)")]
    public GameObject xpEarnedArea;
    public CanvasGroup xpEarnedCanvasGroup;
    public TextMeshProUGUI baseXPText;
    public TextMeshProUGUI bonusXPText;
    
    [Header("Stats Area")]
    public GameObject statsArea;
    public CanvasGroup statsCanvasGroup;
    
    [Header("Buttons Area")]
    public GameObject buttonsArea;
    public CanvasGroup buttonsCanvasGroup;
    
    [Header("Rank Up Effect")]
    public ParticleSystem rankUpParticles;
    public Image badgeGlowEffect;
    
    [Header("Animation Settings")]
    public float titleDisplayDuration = 0.8f;
    public float rankAreaFadeInDuration = 0.5f;
    public float baseXPAnimationDuration = 1.2f;
    public float bonusXPAnimationDuration = 0.8f;
    public float progressBarFillDuration = 1f;
    public float rankUpAnimationDuration = 1.5f;
    public float statsFadeInDuration = 0.5f;
    public float buttonsFadeInDuration = 0.5f;
    
    [Header("Optional - RankBadgeDatabase Reference")]
    public RankBadgeDatabase badgeDatabase;
    
    private bool hasSubscribed = false;
    private Coroutine currentSequence;
    
    private void OnEnable()
    {
        TrySubscribe();
        
        if (XPManager.Instance != null && XPManager.Instance.LastXPResult != null)
        {
            Debug.Log("<color=yellow>⚡ Overlay enabled late - replaying last XP result</color>");
            OnXPGained(XPManager.Instance.LastXPResult);
        }
    }
    
    private void OnDisable()
    {
        if (hasSubscribed && XPManager.Instance != null)
        {
            XPManager.Instance.OnXPGained -= OnXPGained;
            hasSubscribed = false;
        }
        
        if (currentSequence != null)
        {
            StopCoroutine(currentSequence);
        }
    }
    
    private void Start()
    {
        InitializeUI();
        TrySubscribe();
        LoadBadgeDatabase();
    }
    
    private void TrySubscribe()
    {
        if (!hasSubscribed && XPManager.Instance != null)
        {
            XPManager.Instance.OnXPGained += OnXPGained;
            hasSubscribed = true;
            Debug.Log("<color=cyan>✓ ResultScreenXPDisplay subscribed to XPManager events</color>");
        }
        else if (!hasSubscribed && XPManager.Instance == null)
        {
            Debug.LogWarning("<color=yellow>⚠️ ResultScreenXPDisplay: XPManager not available yet, will retry...</color>");
            StartCoroutine(RetrySubscribe());
        }
    }
    
    private IEnumerator RetrySubscribe()
    {
        int attempts = 0;
        while (!hasSubscribed && attempts < 10)
        {
            yield return new WaitForSeconds(0.1f);
            if (XPManager.Instance != null)
            {
                XPManager.Instance.OnXPGained += OnXPGained;
                hasSubscribed = true;
                Debug.Log("<color=cyan>✓ ResultScreenXPDisplay subscribed to XPManager events (retry successful)</color>");
                yield break;
            }
            attempts++;
        }
        
        if (!hasSubscribed)
        {
            Debug.LogError("<color=red>❌ ResultScreenXPDisplay: Failed to subscribe to XPManager after retries!</color>");
        }
    }
    
    private void LoadBadgeDatabase()
    {
        if (badgeDatabase == null)
        {
            badgeDatabase = Resources.Load<RankBadgeDatabase>("RankBadgeDatabase");
            if (badgeDatabase == null)
            {
                Debug.LogWarning("<color=yellow>⚠️ RankBadgeDatabase not found in Resources folder</color>");
            }
        }
    }
    
    private void InitializeUI()
    {
        SetCanvasGroupAlpha(titleCanvasGroup, 1f);
        SetCanvasGroupAlpha(rankDisplayCanvasGroup, 0f);
        SetCanvasGroupAlpha(xpEarnedCanvasGroup, 0f);
        SetCanvasGroupAlpha(statsCanvasGroup, 0f);
        SetCanvasGroupAlpha(buttonsCanvasGroup, 0f);
        
        if (rankDisplayArea != null) rankDisplayArea.SetActive(false);
        if (xpEarnedArea != null) xpEarnedArea.SetActive(false);
        if (statsArea != null) statsArea.SetActive(false);
        if (buttonsArea != null) buttonsArea.SetActive(false);
        
        if (baseXPText != null) baseXPText.text = "";
        if (bonusXPText != null) bonusXPText.text = "";
        if (progressBarFill != null) progressBarFill.fillAmount = 0f;
        if (currentTargetXPText != null) currentTargetXPText.text = "";
        if (tierRankNameText != null) tierRankNameText.text = "";
        
        if (badgeGlowEffect != null) badgeGlowEffect.color = new Color(1f, 1f, 1f, 0f);
    }
    
    private void SetCanvasGroupAlpha(CanvasGroup group, float alpha)
    {
        if (group != null)
        {
            group.alpha = alpha;
        }
    }
    
    private void OnXPGained(XPGainResult result)
    {
        Debug.Log($"<color=lime>📊 ResultScreenXPDisplay received XP event: +{result.earnedXP} XP</color>");
        
        if (currentSequence != null)
        {
            StopCoroutine(currentSequence);
        }
        
        currentSequence = StartCoroutine(ShowCompleteXPSequence(result));
    }
    
    private IEnumerator ShowCompleteXPSequence(XPGainResult result)
    {
        Debug.Log("<color=cyan>🎬 Starting Complete XP Animation Sequence</color>");
        
        yield return new WaitForSeconds(titleDisplayDuration);
        
        yield return StartCoroutine(Step1_ShowRankArea(result));
        
        yield return StartCoroutine(Step2_AnimateBaseXP(result));
        
        if (HasBonusXP(result))
        {
            yield return StartCoroutine(Step3_AnimateBonusXP(result));
        }
        
        if (result.isRankUp)
        {
            yield return StartCoroutine(Step4_RankUpAnimation(result));
        }
        
        yield return StartCoroutine(Step5_ShowStats());
        
        yield return StartCoroutine(Step6_ShowButtons());
        
        Debug.Log("<color=lime>✅ Complete XP Animation Sequence Finished</color>");
    }
    
    private IEnumerator Step1_ShowRankArea(XPGainResult result)
    {
        Debug.Log("<color=cyan>📍 Step 1: Showing Rank Area</color>");
        
        if (rankDisplayArea != null) rankDisplayArea.SetActive(true);
        if (xpEarnedArea != null) xpEarnedArea.SetActive(true);
        
        UpdateRankDisplay(result.oldRank);
        
        if (progressBarFill != null)
        {
            progressBarFill.fillAmount = result.oldRank.progress;
        }
        
        if (rankDisplayCanvasGroup != null)
        {
            yield return StartCoroutine(FadeIn(rankDisplayCanvasGroup, rankAreaFadeInDuration));
        }
        else
        {
            yield return new WaitForSeconds(rankAreaFadeInDuration);
        }
    }
    
    private IEnumerator Step2_AnimateBaseXP(XPGainResult result)
    {
        Debug.Log("<color=cyan>💰 Step 2: Animating Base XP</color>");
        
        int baseXP = CalculateBaseXP(result);
        
        if (xpEarnedCanvasGroup != null)
        {
            yield return StartCoroutine(FadeIn(xpEarnedCanvasGroup, 0.3f));
        }
        
        float elapsed = 0f;
        int startXP = result.oldRank.currentXP;
        int targetXP = Mathf.Min(result.oldRank.currentXP + baseXP, result.oldRank.maxXP);
        float startProgress = result.oldRank.progress;
        float targetProgress = (float)(targetXP - result.oldRank.minXP) / (result.oldRank.maxXP - result.oldRank.minXP);
        
        while (elapsed < baseXPAnimationDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / baseXPAnimationDuration;
            
            int displayedXP = Mathf.RoundToInt(Mathf.Lerp(0, baseXP, t));
            if (baseXPText != null)
            {
                baseXPText.text = $"+{displayedXP} XP";
            }
            
            int currentXP = Mathf.RoundToInt(Mathf.Lerp(startXP, targetXP, t));
            float currentProgress = Mathf.Lerp(startProgress, targetProgress, t);
            
            if (progressBarFill != null)
            {
                progressBarFill.fillAmount = currentProgress;
            }
            
            if (currentTargetXPText != null)
            {
                currentTargetXPText.text = $"{currentXP}/{result.oldRank.maxXP} XP";
            }
            
            yield return null;
        }
        
        if (baseXPText != null)
        {
            baseXPText.text = $"+{baseXP} XP";
        }
        
        yield return new WaitForSeconds(0.3f);
    }
    
    private IEnumerator Step3_AnimateBonusXP(XPGainResult result)
    {
        Debug.Log("<color=cyan>🎁 Step 3: Animating Bonus XP</color>");
        
        int bonusXP = result.winStreakBonus;
        if (result.isFirstWin) bonusXP += 50;
        
        if (bonusXP <= 0) yield break;
        
        float elapsed = 0f;
        int currentXPBeforeBonus = result.oldRank.currentXP + CalculateBaseXP(result);
        int targetXP = Mathf.Min(currentXPBeforeBonus + bonusXP, result.oldRank.maxXP);
        
        float startProgress = progressBarFill != null ? progressBarFill.fillAmount : 0f;
        float targetProgress = (float)(targetXP - result.oldRank.minXP) / (result.oldRank.maxXP - result.oldRank.minXP);
        
        while (elapsed < bonusXPAnimationDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / bonusXPAnimationDuration;
            
            int displayedBonus = Mathf.RoundToInt(Mathf.Lerp(0, bonusXP, t));
            if (bonusXPText != null)
            {
                string bonusLabel = result.isFirstWin ? " Bonus (First Win!)" : " Bonus";
                if (result.winStreakBonus > 0)
                {
                    bonusLabel += $" (Streak x{result.currentWinStreak})";
                }
                bonusXPText.text = $"+{displayedBonus}{bonusLabel}";
            }
            
            int currentXP = Mathf.RoundToInt(Mathf.Lerp(currentXPBeforeBonus, targetXP, t));
            float currentProgress = Mathf.Lerp(startProgress, targetProgress, t);
            
            if (progressBarFill != null)
            {
                progressBarFill.fillAmount = currentProgress;
            }
            
            if (currentTargetXPText != null)
            {
                currentTargetXPText.text = $"{currentXP}/{result.oldRank.maxXP} XP";
            }
            
            yield return null;
        }
        
        if (bonusXPText != null)
        {
            string bonusLabel = result.isFirstWin ? " Bonus (First Win!)" : " Bonus";
            if (result.winStreakBonus > 0)
            {
                bonusLabel += $" (Streak x{result.currentWinStreak})";
            }
            bonusXPText.text = $"+{bonusXP}{bonusLabel}";
        }
        
        yield return new WaitForSeconds(0.3f);
    }
    
    private IEnumerator Step4_RankUpAnimation(XPGainResult result)
    {
        Debug.Log("<color=cyan>🎉 Step 4: Rank Up Animation!</color>");
        
        if (rankUpParticles != null)
        {
            rankUpParticles.Play();
        }
        
        if (badgeGlowEffect != null)
        {
            StartCoroutine(PulseBadgeGlow());
        }
        
        if (rankBadgeIcon != null)
        {
            yield return StartCoroutine(ScaleBadge(rankBadgeIcon.transform, 1.3f, 0.3f));
            yield return StartCoroutine(ScaleBadge(rankBadgeIcon.transform, 1f, 0.2f));
        }
        
        UpdateRankDisplay(result.newRank);
        
        if (progressBarFill != null)
        {
            progressBarFill.fillAmount = 0f;
            yield return StartCoroutine(AnimateProgressBarFill(0f, result.newRank.progress, progressBarFillDuration));
        }
        
        if (currentTargetXPText != null)
        {
            currentTargetXPText.text = $"{result.newRank.currentXP}/{result.newRank.maxXP} XP";
        }
        
        yield return new WaitForSeconds(0.5f);
    }
    
    private IEnumerator Step5_ShowStats()
    {
        Debug.Log("<color=cyan>📊 Step 5: Showing Stats</color>");
        
        if (statsArea != null) statsArea.SetActive(true);
        
        if (statsCanvasGroup != null)
        {
            yield return StartCoroutine(FadeIn(statsCanvasGroup, statsFadeInDuration));
        }
        else
        {
            yield return new WaitForSeconds(statsFadeInDuration);
        }
    }
    
    private IEnumerator Step6_ShowButtons()
    {
        Debug.Log("<color=cyan>🎮 Step 6: Showing Buttons</color>");
        
        if (buttonsArea != null) buttonsArea.SetActive(true);
        
        if (buttonsCanvasGroup != null)
        {
            yield return StartCoroutine(FadeIn(buttonsCanvasGroup, buttonsFadeInDuration));
        }
        else
        {
            yield return new WaitForSeconds(buttonsFadeInDuration);
        }
    }
    
    private IEnumerator ScaleBadge(Transform target, float targetScale, float duration)
    {
        if (target == null) yield break;
        
        Vector3 startScale = target.localScale;
        Vector3 endScale = Vector3.one * targetScale;
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            float easeT = Mathf.Sin(t * Mathf.PI * 0.5f);
            
            target.localScale = Vector3.Lerp(startScale, endScale, easeT);
            
            yield return null;
        }
        
        target.localScale = endScale;
    }
    
    private void UpdateRankDisplay(RankInfo rank)
    {
        if (tierRankNameText != null)
        {
            tierRankNameText.text = $"{rank.tier.ToString().ToUpper()} - {rank.rank.ToString().ToUpper()}";
        }
        
        if (currentTargetXPText != null)
        {
            currentTargetXPText.text = $"{rank.currentXP}/{rank.maxXP} XP";
        }
        
        if (rankBadgeIcon != null && badgeDatabase != null)
        {
            Sprite badgeSprite = badgeDatabase.GetBadgeForRank(rank.tier, rank.rank);
            if (badgeSprite != null)
            {
                rankBadgeIcon.sprite = badgeSprite;
            }
        }
    }
    
    private IEnumerator AnimateProgressBarFill(float from, float to, float duration)
    {
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            
            if (progressBarFill != null)
            {
                progressBarFill.fillAmount = Mathf.Lerp(from, to, t);
            }
            
            yield return null;
        }
        
        if (progressBarFill != null)
        {
            progressBarFill.fillAmount = to;
        }
    }
    
    private int CalculateBaseXP(XPGainResult result)
    {
        int baseXP = result.earnedXP - result.winStreakBonus;
        return Mathf.Max(0, baseXP);
    }
    
    private bool HasBonusXP(XPGainResult result)
    {
        return result.isFirstWin || result.winStreakBonus > 0;
    }
    
    private IEnumerator PulseBadgeGlow()
    {
        if (badgeGlowEffect == null) yield break;
        
        float duration = rankUpAnimationDuration;
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float alpha = 0.5f + Mathf.Sin(elapsed * 8f) * 0.5f;
            badgeGlowEffect.color = new Color(1f, 0.8f, 0.2f, alpha);
            
            yield return null;
        }
        
        badgeGlowEffect.color = new Color(1f, 1f, 1f, 0f);
    }
    
    private IEnumerator FadeIn(CanvasGroup group, float duration)
    {
        if (group == null) yield break;
        
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            group.alpha = elapsed / duration;
            yield return null;
        }
        
        group.alpha = 1f;
    }
    
    private IEnumerator FadeOut(CanvasGroup group, float duration)
    {
        if (group == null) yield break;
        
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            group.alpha = 1f - (elapsed / duration);
            yield return null;
        }
        
        group.alpha = 0f;
    }
}
