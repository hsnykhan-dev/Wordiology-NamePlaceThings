using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum Difficulty
{
    Easy,
    Medium,
    Hard
}

public static class DifficultySettings
{
    private static Difficulty selectedDifficulty = Difficulty.Easy;
    private static List<Category> activeCategories = new List<Category>();

    private static readonly List<Category> easyModeCategories = new List<Category>
    {
        Category.Person,
        Category.Place,
        Category.Food,
        Category.AnimalBirds,
        Category.Brands,
        Category.Things
    };

    private static readonly Dictionary<Category, Category> subCategoryToMainCategory = new Dictionary<Category, Category>
    {
        { Category.Countries, Category.Place },
        { Category.Cities, Category.Place },
        { Category.Landmarks, Category.Place },
        
        { Category.Vegetables, Category.Food },
        { Category.Fruits, Category.Food },
        { Category.CuisineDishes, Category.Food },
        { Category.SweetBakery, Category.Food },
        
        { Category.Mammals, Category.AnimalBirds },
        { Category.Birds, Category.AnimalBirds },
        { Category.Insects, Category.AnimalBirds },
        { Category.SeaCreatures, Category.AnimalBirds },
        
        { Category.Movies, Category.Entertainment },
        { Category.TVShows, Category.Entertainment },
        
        { Category.ClothingBrand, Category.Brands },
        { Category.ShoesBrand, Category.Brands },
        { Category.AutomobileBrand, Category.Brands },
        { Category.PerfumeBrand, Category.Brands },
        
        { Category.IndoorSports, Category.Sports },
        { Category.OutdoorSports, Category.Sports },
        { Category.VideoGames, Category.Sports },
        
        { Category.HouseholdItems, Category.Things },
        { Category.Electronics, Category.Things },
        { Category.Tools, Category.Things }
    };

    private static readonly Dictionary<Category, string> categoryDisplayNames = new Dictionary<Category, string>
    {
        { Category.Person, "Person" },
        { Category.Place, "Place" },
        { Category.Food, "Food" },
        { Category.AnimalBirds, "Animal & Birds" },
        { Category.Entertainment, "Entertainment" },
        { Category.Brands, "Brands" },
        { Category.Sports, "Sports" },
        { Category.Things, "Things" },
        
        { Category.Countries, "Country" },
        { Category.Cities, "City" },
        { Category.Landmarks, "Landmark" },
        
        { Category.Vegetables, "Vegetable" },
        { Category.Fruits, "Fruits" },
        { Category.CuisineDishes, "Cuisine Dishes" },
        { Category.SweetBakery, "Sweet & Bakery" },
        
        { Category.Mammals, "Mammals" },
        { Category.Birds, "Birds" },
        { Category.Insects, "Insects" },
        { Category.SeaCreatures, "Sea Creature" },
        
        { Category.Movies, "Movies" },
        { Category.TVShows, "TV Show" },
        
        { Category.ClothingBrand, "Clothing" },
        { Category.ShoesBrand, "Shoes" },
        { Category.AutomobileBrand, "Automobile" },
        { Category.PerfumeBrand, "Perfume" },
        
        { Category.IndoorSports, "Indoor" },
        { Category.OutdoorSports, "Outdoor" },
        { Category.VideoGames, "Video Game" },
        
        { Category.HouseholdItems, "Household" },
        { Category.Electronics, "Electronics" },
        { Category.Tools, "Tools" }
    };

    private static readonly Dictionary<Difficulty, Color> difficultyColors = new Dictionary<Difficulty, Color>
    {
        { Difficulty.Easy, new Color(0.757f, 0.816f, 0.710f) },
        { Difficulty.Medium, new Color(0.761f, 0.651f, 0.549f) },
        { Difficulty.Hard, new Color(0.710f, 0.514f, 0.549f) }
    };

    public static void SetDifficulty(Difficulty difficulty)
    {
        selectedDifficulty = difficulty;
        Debug.Log($"<color=cyan>Difficulty set to: {difficulty}</color>");
    }

    public static void SetCategories(List<Category> categories)
    {
        activeCategories = new List<Category>(categories);
        Debug.Log($"<color=lime>Active categories set: {activeCategories.Count}</color>");
    }

    public static Color GetCurrentDifficultyColor()
    {
        return difficultyColors.ContainsKey(selectedDifficulty) 
            ? difficultyColors[selectedDifficulty] 
            : Color.white;
    }

    public static Difficulty GetCurrentDifficulty()
    {
        return selectedDifficulty;
    }

    public static string GetDifficultyName()
    {
        return selectedDifficulty.ToString();
    }

    public static List<Category> GetCurrentCategories()
    {
        if (activeCategories == null || activeCategories.Count == 0)
        {
            Debug.LogWarning("No active categories set!");
            return new List<Category>();
        }
        return new List<Category>(activeCategories);
    }

    public static List<Category> GetEasyModeCategories()
    {
        return new List<Category>(easyModeCategories);
    }

    public static List<Category> GetRoundCategories(Difficulty difficulty)
    {
        var categories = GetEasyModeCategories();
        if (difficulty == Difficulty.Easy) return categories;

        int placeIndex = categories.IndexOf(Category.Place);
        categories[placeIndex] = difficulty == Difficulty.Hard ? Category.Cities : Category.Countries;
        if (difficulty == Difficulty.Hard) categories.Insert(placeIndex + 1, Category.Landmarks);
        categories.Add(Category.Sports);
        return categories;
    }

    public static string GetCategoryDisplayName(Category category)
    {
        return categoryDisplayNames.ContainsKey(category) ? categoryDisplayNames[category] : category.ToString();
    }

    public static Category GetMainCategory(Category subCategory)
    {
        return subCategoryToMainCategory.ContainsKey(subCategory) ? subCategoryToMainCategory[subCategory] : subCategory;
    }

    public static bool IsMainCategory(Category category)
    {
        return category == Category.Person ||
               category == Category.Place ||
               category == Category.Food ||
               category == Category.AnimalBirds ||
               category == Category.Entertainment ||
               category == Category.Brands ||
               category == Category.Sports ||
               category == Category.Things;
    }

    public static List<Category> GetSubCategories(Category mainCategory)
    {
        List<Category> subCategories = new List<Category>();
        
        foreach (var kvp in subCategoryToMainCategory)
        {
            if (kvp.Value == mainCategory)
            {
                subCategories.Add(kvp.Key);
            }
        }
        
        return subCategories;
    }

    public static List<Category> GetRandomSubCategoriesExcluding(List<Category> excludedMainCategories, int count)
    {
        List<Category> availableSubCategories = new List<Category>();
        
        foreach (var kvp in subCategoryToMainCategory)
        {
            if (!excludedMainCategories.Contains(kvp.Value))
            {
                availableSubCategories.Add(kvp.Key);
            }
        }
        
        return availableSubCategories
            .OrderBy(x => Random.value)
            .Take(count)
            .ToList();
    }
}
