using UnityEngine;

[System.Serializable]
public class PlayerProfile
{
    public string username;
    public int avatarID;
    public int badgeID;
    public string countryCode;
    public int rank;
    public int level;
    public int currentXP;
    public int xpForNextLevel;

    private const string PROFILE_KEY = "PlayerProfile";
    private const string USERNAME_KEY = "PlayerName";
    private const string DEFAULT_USERNAME = "Player";

    public PlayerProfile()
    {
        username = DEFAULT_USERNAME;
        avatarID = 0;
        badgeID = 0;
        countryCode = "US";
        rank = 0;
        level = 1;
        currentXP = 0;
        xpForNextLevel = 100;
    }

    public static PlayerProfile Load()
    {
        if (PlayerPrefs.HasKey(PROFILE_KEY))
        {
            string json = PlayerPrefs.GetString(PROFILE_KEY);
            return JsonUtility.FromJson<PlayerProfile>(json);
        }
        else if (PlayerPrefs.HasKey(USERNAME_KEY))
        {
            PlayerProfile profile = new PlayerProfile();
            profile.username = PlayerPrefs.GetString(USERNAME_KEY, DEFAULT_USERNAME);
            return profile;
        }
        else
        {
            return new PlayerProfile();
        }
    }

    public void Save()
    {
        string json = JsonUtility.ToJson(this);
        PlayerPrefs.SetString(PROFILE_KEY, json);
        PlayerPrefs.SetString(USERNAME_KEY, username);
        PlayerPrefs.Save();
        
        Debug.Log($"<color=lime>✓ Profile saved: {username} | Avatar: {avatarID} | Badge: {badgeID} | Country: {countryCode}</color>");
    }

    public static string GetUsername()
    {
        if (PlayerPrefs.HasKey(USERNAME_KEY))
        {
            return PlayerPrefs.GetString(USERNAME_KEY, DEFAULT_USERNAME);
        }
        return DEFAULT_USERNAME;
    }

    public void AddXP(int amount)
    {
        currentXP += amount;
        
        while (currentXP >= xpForNextLevel)
        {
            LevelUp();
        }
        
        Save();
    }

    private void LevelUp()
    {
        level++;
        currentXP -= xpForNextLevel;
        xpForNextLevel = Mathf.RoundToInt(xpForNextLevel * 1.5f);
        
        Debug.Log($"<color=yellow>Level Up! Now level {level}</color>");
    }

    public float GetXPProgress()
    {
        return (float)currentXP / xpForNextLevel;
    }
}
