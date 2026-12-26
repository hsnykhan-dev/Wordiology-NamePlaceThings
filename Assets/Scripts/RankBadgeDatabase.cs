using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "RankBadgeDatabase", menuName = "Game/Rank Badge Database")]
public class RankBadgeDatabase : ScriptableObject
{
    [Header("Rookie Tier Badges")]
    public Sprite rookieBronze;
    public Sprite rookieSilver;
    public Sprite rookieGold;
    public Sprite rookieDiamond;
    
    [Header("Specialist Tier Badges")]
    public Sprite specialistBronze;
    public Sprite specialistSilver;
    public Sprite specialistGold;
    public Sprite specialistDiamond;
    
    [Header("Expert Tier Badges")]
    public Sprite expertBronze;
    public Sprite expertSilver;
    public Sprite expertGold;
    public Sprite expertDiamond;
    
    [Header("Master Tier Badges")]
    public Sprite masterBronze;
    public Sprite masterSilver;
    public Sprite masterGold;
    public Sprite masterDiamond;
    
    [Header("Champion Tier Badges")]
    public Sprite championBronze;
    public Sprite championSilver;
    public Sprite championGold;
    public Sprite championDiamond;
    
    [Header("Ace Tier Badges")]
    public Sprite aceBronze;
    public Sprite aceSilver;
    public Sprite aceGold;
    public Sprite aceDiamond;
    
    [Header("Grandmaster Tier Badges")]
    public Sprite grandmasterBronze;
    public Sprite grandmasterSilver;
    public Sprite grandmasterGold;
    public Sprite grandmasterDiamond;
    
    [Header("Legend Tier Badges")]
    public Sprite legendBronze;
    public Sprite legendSilver;
    public Sprite legendGold;
    public Sprite legendDiamond;
    
    [Header("Default Fallback Badge")]
    public Sprite defaultBadge;
    
    private Dictionary<string, Sprite> badgeCache;
    
    public Sprite GetBadgeForRank(TierType tier, RankType rank)
    {
        if (badgeCache == null)
        {
            InitializeCache();
        }
        
        string key = $"{tier}_{rank}";
        
        if (badgeCache.TryGetValue(key, out Sprite badge))
        {
            if (badge != null)
            {
                return badge;
            }
        }
        
        Debug.LogWarning($"<color=yellow>⚠️ No badge sprite found for {tier} {rank}, using default</color>");
        return defaultBadge;
    }
    
    public Sprite GetBadgeForRank(RankInfo rankInfo)
    {
        if (rankInfo == null)
        {
            Debug.LogWarning("<color=yellow>⚠️ RankInfo is null, using default badge</color>");
            return defaultBadge;
        }
        return GetBadgeForRank(rankInfo.tier, rankInfo.rank);
    }
    
    private void InitializeCache()
    {
        badgeCache = new Dictionary<string, Sprite>
        {
            { "Rookie_Bronze", rookieBronze },
            { "Rookie_Silver", rookieSilver },
            { "Rookie_Gold", rookieGold },
            { "Rookie_Diamond", rookieDiamond },
            
            { "Specialist_Bronze", specialistBronze },
            { "Specialist_Silver", specialistSilver },
            { "Specialist_Gold", specialistGold },
            { "Specialist_Diamond", specialistDiamond },
            
            { "Expert_Bronze", expertBronze },
            { "Expert_Silver", expertSilver },
            { "Expert_Gold", expertGold },
            { "Expert_Diamond", expertDiamond },
            
            { "Master_Bronze", masterBronze },
            { "Master_Silver", masterSilver },
            { "Master_Gold", masterGold },
            { "Master_Diamond", masterDiamond },
            
            { "Champion_Bronze", championBronze },
            { "Champion_Silver", championSilver },
            { "Champion_Gold", championGold },
            { "Champion_Diamond", championDiamond },
            
            { "Ace_Bronze", aceBronze },
            { "Ace_Silver", aceSilver },
            { "Ace_Gold", aceGold },
            { "Ace_Diamond", aceDiamond },
            
            { "Grandmaster_Bronze", grandmasterBronze },
            { "Grandmaster_Silver", grandmasterSilver },
            { "Grandmaster_Gold", grandmasterGold },
            { "Grandmaster_Diamond", grandmasterDiamond },
            
            { "Legend_Bronze", legendBronze },
            { "Legend_Silver", legendSilver },
            { "Legend_Gold", legendGold },
            { "Legend_Diamond", legendDiamond }
        };
    }
    
    private void OnEnable()
    {
        InitializeCache();
    }
    
    public bool ValidateDatabase()
    {
        InitializeCache();
        
        int missingCount = 0;
        foreach (var kvp in badgeCache)
        {
            if (kvp.Value == null)
            {
                Debug.LogWarning($"<color=yellow>Missing badge sprite: {kvp.Key}</color>");
                missingCount++;
            }
        }
        
        if (missingCount > 0)
        {
            Debug.LogWarning($"<color=yellow>⚠️ RankBadgeDatabase has {missingCount} missing badge sprites</color>");
            return false;
        }
        
        Debug.Log("<color=green>✓ RankBadgeDatabase validation passed - all badges assigned!</color>");
        return true;
    }
}
