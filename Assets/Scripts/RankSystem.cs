using System;
using UnityEngine;

[Serializable]
public enum TierType
{
    Rookie,
    Specialist,
    Expert,
    Master,
    Champion,
    Ace,
    Grandmaster,
    Legend
}

[Serializable]
public enum RankType
{
    Bronze,
    Silver,
    Gold,
    Diamond
}

[Serializable]
public enum MatchResult
{
    Win,
    Draw,
    Lose
}

[Serializable]
public class RankInfo
{
    public TierType tier;
    public RankType rank;
    public int currentXP;
    public int minXP;
    public int maxXP;
    public float progress;
    
    public string GetFullRankName()
    {
        return $"{tier} {rank}";
    }
    
    public string GetTierName()
    {
        return tier.ToString();
    }
    
    public string GetRankName()
    {
        return rank.ToString();
    }
    
    public int GetXPToNextRank()
    {
        return maxXP - currentXP + 1;
    }
}

[Serializable]
public class RankDefinition
{
    public TierType tier;
    public RankType rank;
    public int minXP;
    public int maxXP;
    
    public RankDefinition(TierType tier, RankType rank, int minXP, int maxXP)
    {
        this.tier = tier;
        this.rank = rank;
        this.minXP = minXP;
        this.maxXP = maxXP;
    }
}

public static class RankSystem
{
    private static readonly RankDefinition[] RANK_TIERS = new RankDefinition[]
    {
        new RankDefinition(TierType.Rookie, RankType.Bronze, 0, 99),
        new RankDefinition(TierType.Rookie, RankType.Silver, 100, 199),
        new RankDefinition(TierType.Rookie, RankType.Gold, 200, 299),
        new RankDefinition(TierType.Rookie, RankType.Diamond, 300, 399),
        
        new RankDefinition(TierType.Specialist, RankType.Bronze, 400, 549),
        new RankDefinition(TierType.Specialist, RankType.Silver, 550, 699),
        new RankDefinition(TierType.Specialist, RankType.Gold, 700, 849),
        new RankDefinition(TierType.Specialist, RankType.Diamond, 850, 999),
        
        new RankDefinition(TierType.Expert, RankType.Bronze, 1000, 1199),
        new RankDefinition(TierType.Expert, RankType.Silver, 1200, 1399),
        new RankDefinition(TierType.Expert, RankType.Gold, 1400, 1599),
        new RankDefinition(TierType.Expert, RankType.Diamond, 1600, 1799),
        
        new RankDefinition(TierType.Master, RankType.Bronze, 1800, 2049),
        new RankDefinition(TierType.Master, RankType.Silver, 2050, 2299),
        new RankDefinition(TierType.Master, RankType.Gold, 2300, 2549),
        new RankDefinition(TierType.Master, RankType.Diamond, 2550, 2799),
        
        new RankDefinition(TierType.Champion, RankType.Bronze, 2800, 3099),
        new RankDefinition(TierType.Champion, RankType.Silver, 3100, 3399),
        new RankDefinition(TierType.Champion, RankType.Gold, 3400, 3699),
        new RankDefinition(TierType.Champion, RankType.Diamond, 3700, 3999),
        
        new RankDefinition(TierType.Ace, RankType.Bronze, 4000, 4349),
        new RankDefinition(TierType.Ace, RankType.Silver, 4350, 4699),
        new RankDefinition(TierType.Ace, RankType.Gold, 4700, 5049),
        new RankDefinition(TierType.Ace, RankType.Diamond, 5050, 5399),
        
        new RankDefinition(TierType.Grandmaster, RankType.Bronze, 5400, 5799),
        new RankDefinition(TierType.Grandmaster, RankType.Silver, 5800, 6199),
        new RankDefinition(TierType.Grandmaster, RankType.Gold, 6200, 6599),
        new RankDefinition(TierType.Grandmaster, RankType.Diamond, 6600, 6999),
        
        new RankDefinition(TierType.Legend, RankType.Bronze, 7000, 7499),
        new RankDefinition(TierType.Legend, RankType.Silver, 7500, 7999),
        new RankDefinition(TierType.Legend, RankType.Gold, 8000, 8499),
        new RankDefinition(TierType.Legend, RankType.Diamond, 8500, 8999)
    };
    
    public static RankInfo GetRankFromXP(int totalXP)
    {
        if (totalXP > 8999)
        {
            totalXP = 8999;
        }
        
        if (totalXP < 0)
        {
            totalXP = 0;
        }
        
        foreach (var rankDef in RANK_TIERS)
        {
            if (totalXP >= rankDef.minXP && totalXP <= rankDef.maxXP)
            {
                int xpInRank = totalXP - rankDef.minXP;
                int xpRangeSize = rankDef.maxXP - rankDef.minXP + 1;
                float progress = (float)xpInRank / xpRangeSize;
                
                return new RankInfo
                {
                    tier = rankDef.tier,
                    rank = rankDef.rank,
                    currentXP = totalXP,
                    minXP = rankDef.minXP,
                    maxXP = rankDef.maxXP,
                    progress = Mathf.Clamp01(progress)
                };
            }
        }
        
        return new RankInfo
        {
            tier = TierType.Rookie,
            rank = RankType.Bronze,
            currentXP = 0,
            minXP = 0,
            maxXP = 99,
            progress = 0f
        };
    }
    
    public static bool IsRankUp(int oldXP, int newXP)
    {
        RankInfo oldRank = GetRankFromXP(oldXP);
        RankInfo newRank = GetRankFromXP(newXP);
        
        return oldRank.tier != newRank.tier || oldRank.rank != newRank.rank;
    }
    
    public static bool IsTierUp(int oldXP, int newXP)
    {
        RankInfo oldRank = GetRankFromXP(oldXP);
        RankInfo newRank = GetRankFromXP(newXP);
        
        return oldRank.tier != newRank.tier;
    }
}
