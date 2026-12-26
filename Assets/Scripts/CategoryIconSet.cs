using UnityEngine;
using System;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "CategoryIconSet", menuName = "Game/Category Icon Set")]
public class CategoryIconSet : ScriptableObject
{
    [Serializable]
    public class CategoryIconPair
    {
        public Category category;
        public Sprite icon;
    }
    
    [SerializeField] private List<CategoryIconPair> iconMappings = new List<CategoryIconPair>();
    
    public Sprite GetIconForCategory(Category category)
    {
        CategoryIconPair mapping = iconMappings.Find(m => m.category == category);
        return mapping != null ? mapping.icon : null;
    }
}
