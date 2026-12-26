using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

public enum Difficulty
{
    Easy,
    Medium,
    Hard
}

public static class DifficultySettings
{
    private const int RoundCardCount = 6;
    private static Difficulty selectedDifficulty = Difficulty.Easy;
    private static List<Category> activeCategories = new List<Category>();

    private static readonly Dictionary<Category, Category[]> CategoryFamilies = new Dictionary<Category, Category[]>
    {
        { Category.Person, new[] { Category.CommonName, Category.Authors, Category.HistoricalFigures, Category.Actors } },
        { Category.Place, new[] { Category.Countries, Category.Cities, Category.Landmarks } },
        { Category.Things, new[] { Category.HouseholdItems, Category.Electronics, Category.Tools } },
        { Category.Food, new[] { Category.Fruits, Category.Vegetables, Category.CuisineDishes, Category.SweetBakery } },
        { Category.AnimalBirds, new[] { Category.Birds, Category.Mammals, Category.Reptiles, Category.SeaCreatures } },
        { Category.Entertainment, new[] { Category.Movies, Category.TVShows } },
        { Category.Sports, new[] { Category.IndoorSports, Category.OutdoorSports, Category.VideoGames } },
        { Category.Brands, new[] { Category.ClothingBrand, Category.WatchesBrand, Category.PerfumeBrand, Category.AutomobileBrand, Category.ElectronicsBrand } }
    };

    private static readonly Dictionary<Category, Category> ParentCategories = CategoryFamilies
        .SelectMany(family => family.Value.Select(category => (Category: category, Parent: family.Key)))
        .ToDictionary(entry => entry.Category, entry => entry.Parent);

    private static readonly Dictionary<Category, string> CategoryDisplayNames = new Dictionary<Category, string>
    {
        { Category.Person, "Name" },
        { Category.AnimalBirds, "Animal/Birds" },
        { Category.CommonName, "Common Name" },
        { Category.HistoricalFigures, "Historical Figures" },
        { Category.Countries, "Country" },
        { Category.Cities, "City" },
        { Category.Landmarks, "Landmark" },
        { Category.CuisineDishes, "Cuisine" },
        { Category.SweetBakery, "Bakery" },
        { Category.SeaCreatures, "Sea Creatures" },
        { Category.Movies, "Movie" },
        { Category.TVShows, "TV Shows" },
        { Category.ClothingBrand, "Clothing" },
        { Category.ShoesBrand, "Shoes" },
        { Category.WatchesBrand, "Watches" },
        { Category.AutomobileBrand, "Automobile" },
        { Category.PerfumeBrand, "Perfumes" },
        { Category.ElectronicsBrand, "Electronics Brands" },
        { Category.IndoorSports, "Indoor" },
        { Category.OutdoorSports, "Outdoor" },
        { Category.VideoGames, "Video Games" },
        { Category.HouseholdItems, "Household" }
    };

    private static readonly Dictionary<Difficulty, Color> DifficultyColors = new Dictionary<Difficulty, Color>
    {
        { Difficulty.Easy, new Color(0.757f, 0.816f, 0.710f) },
        { Difficulty.Medium, new Color(0.761f, 0.651f, 0.549f) },
        { Difficulty.Hard, new Color(0.710f, 0.514f, 0.549f) }
    };

    public static void SetDifficulty(Difficulty difficulty) => selectedDifficulty = difficulty;

    public static void SetCategories(List<Category> categories) => activeCategories = new List<Category>(categories);

    public static Color GetCurrentDifficultyColor() =>
        DifficultyColors.TryGetValue(selectedDifficulty, out Color color) ? color : Color.white;

    public static Difficulty GetCurrentDifficulty() => selectedDifficulty;

    public static string GetDifficultyName() => selectedDifficulty.ToString();

    public static List<Category> GetCurrentCategories() => new List<Category>(activeCategories);

    public static (List<Category> Categories, char Letter) CreateRound(Difficulty difficulty, string excludedLetters = "")
    {
        int subCount = difficulty == Difficulty.Hard ? RoundCardCount : difficulty == Difficulty.Medium ? 3 : 0;
        WordDatabase database = WordDatabase.Instance;
        var playable = new List<(char Letter, List<Category> Main, List<Category> Sub)>();
        foreach (char letter in AlphabetManager.Letters)
        {
            if (excludedLetters.IndexOf(letter) >= 0) continue;

            var mains = CategoryFamilies.Keys.Where(category => database.HasWordStartingWith(category, letter)).ToList();
            var subs = ParentCategories.Keys.Where(category => database.HasWordStartingWith(category, letter)).ToList();
            // With six mains available, a mixed round can reserve the parents of all three subcategories.
            if (mains.Count >= (subCount == RoundCardCount ? 0 : RoundCardCount) && subs.Count >= subCount)
                playable.Add((letter, mains, subs));
        }

        if (playable.Count == 0)
            throw new InvalidOperationException($"The word database has no playable six-card {difficulty} round with a fresh letter.");

        var round = playable[Random.Range(0, playable.Count)];
        var cards = round.Sub.OrderBy(_ => Random.value).Take(subCount).ToList();
        var subParents = cards.Select(GetMainCategory).ToHashSet();
        cards.AddRange(round.Main.Where(category => !subParents.Contains(category))
            .OrderBy(_ => Random.value).Take(RoundCardCount - subCount));

        return (cards.OrderBy(_ => Random.value).ToList(), round.Letter);
    }

    public static string GetCategoryDisplayName(Category category) =>
        CategoryDisplayNames.TryGetValue(category, out string name) ? name : category.ToString();

    public static Category GetMainCategory(Category category)
    {
        if (ParentCategories.TryGetValue(category, out Category parent)) return parent;
        if (category == Category.ShoesBrand) return Category.Brands;
        if (category == Category.Insects) return Category.AnimalBirds;
        return category;
    }

    public static bool IsMainCategory(Category category) => CategoryFamilies.ContainsKey(category);

    public static IEnumerable<Category> GetSubCategories(Category mainCategory) =>
        CategoryFamilies.TryGetValue(mainCategory, out var categories) ? categories : Array.Empty<Category>();
}
