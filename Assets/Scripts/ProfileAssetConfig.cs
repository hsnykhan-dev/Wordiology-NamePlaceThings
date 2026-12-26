using UnityEngine;

[CreateAssetMenu(fileName = "ProfileAssetConfig", menuName = "Game/Profile Asset Config")]
public class ProfileAssetConfig : ScriptableObject
{
    [System.Serializable]
    public class AvatarData
    {
        public int id;
        public Sprite sprite;
        public string name;
    }

    [System.Serializable]
    public class BadgeData
    {
        public int id;
        public Sprite sprite;
        public string name;
    }

    [System.Serializable]
    public class CountryData
    {
        public string countryCode;
        public Sprite flagSprite;
        public string countryName;
    }

    [Header("Avatars")]
    public AvatarData[] avatars;

    [Header("Badges")]
    public BadgeData[] badges;

    [Header("Countries")]
    public CountryData[] countries;

    public Sprite GetAvatarSprite(int avatarID)
    {
        foreach (var avatar in avatars)
        {
            if (avatar.id == avatarID)
                return avatar.sprite;
        }
        return avatars.Length > 0 ? avatars[0].sprite : null;
    }

    public Sprite GetBadgeSprite(int badgeID)
    {
        foreach (var badge in badges)
        {
            if (badge.id == badgeID)
                return badge.sprite;
        }
        return badges.Length > 0 ? badges[0].sprite : null;
    }

    public Sprite GetCountryFlag(string countryCode)
    {
        foreach (var country in countries)
        {
            if (country.countryCode == countryCode)
                return country.flagSprite;
        }
        return countries.Length > 0 ? countries[0].flagSprite : null;
    }
}
