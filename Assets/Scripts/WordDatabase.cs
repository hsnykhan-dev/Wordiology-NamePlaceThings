using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class WordDatabase : MonoBehaviour
{
    private static WordDatabase instance;
    public static WordDatabase Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindFirstObjectByType<WordDatabase>();
                
                if (instance == null)
                {
                    GameObject prefab = Resources.Load<GameObject>("WordDatabase");
                    if (prefab != null)
                    {
                        GameObject wordDbObj = Instantiate(prefab);
                        instance = wordDbObj.GetComponent<WordDatabase>();
                        Debug.Log("<color=lime>✓ WordDatabase instantiated from prefab with all references</color>");
                    }
                    else
                    {
                        Debug.LogError("<color=red>WordDatabase prefab not found in Resources folder!</color>");
                        GameObject wordDbObj = new GameObject("WordDatabase");
                        instance = wordDbObj.AddComponent<WordDatabase>();
                        Debug.LogWarning("<color=yellow>Created empty WordDatabase - you need to assign database references!</color>");
                    }
                }
            }
            return instance;
        }
    }

    [Header("Person")]
    public TextAsset anyNameDatabase;
    public TextAsset historicalFiguresDatabase;
    public TextAsset authorsDatabase;
    public TextAsset actorsActressesDatabase;
    public TextAsset politiciansDatabase;
    public TextAsset athletesDatabase;

    [Header("Place Sub-Categories")]
    public TextAsset countriesDatabase;
    public TextAsset citiesDatabase;
    public TextAsset landmarksDatabase;

    [Header("Food Sub-Categories")]
    public TextAsset vegetablesDatabase;
    public TextAsset fruitsDatabase;
    public TextAsset cuisineDishesDatabase;
    public TextAsset sweetBakeryDatabase;

    [Header("Animal & Birds Sub-Categories")]
    public TextAsset mammalsDatabase;
    public TextAsset birdsDatabase;
    public TextAsset insectsDatabase;
    public TextAsset reptilesDatabase;
    public TextAsset seaCreaturesDatabase;

    [Header("Entertainment Sub-Categories")]
    public TextAsset entertainmentDatabase;
    public TextAsset moviesDatabase;
    public TextAsset tvShowsDatabase;

    [Header("Brands Sub-Categories")]
    public TextAsset clothingBrandDatabase;
    public TextAsset shoesBrandDatabase;
    public TextAsset watchesBrandDatabase;
    public TextAsset electronicsBrandDatabase;
    public TextAsset automobileBrandDatabase;
    public TextAsset perfumeBrandDatabase;

    [Header("Sports Sub-Categories")]
    public TextAsset indoorSportsDatabase;
    public TextAsset outdoorSportsDatabase;
    public TextAsset videoGamesDatabase;

    [Header("Things Sub-Categories")]
    public TextAsset householdDatabase;
    public TextAsset electronicsDatabase;
    public TextAsset toolsDatabase;

    private Dictionary<Category, HashSet<string>> wordDictionaries;
    private Dictionary<Category, HashSet<char>> startingLetters;
    private const int LEVENSHTEIN_THRESHOLD = 2;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
            LoadDatabases();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void LoadDatabases()
    {
        wordDictionaries = new Dictionary<Category, HashSet<string>>();

        wordDictionaries[Category.CommonName] = LoadWordsFromFile(anyNameDatabase);
        wordDictionaries[Category.Authors] = LoadWordsFromFile(authorsDatabase);
        wordDictionaries[Category.HistoricalFigures] = LoadWordsFromFile(historicalFiguresDatabase);
        wordDictionaries[Category.Actors] = LoadWordsFromFile(actorsActressesDatabase);

        wordDictionaries[Category.Countries] = LoadWordsFromFile(countriesDatabase);
        wordDictionaries[Category.Cities] = LoadWordsFromFile(citiesDatabase);
        wordDictionaries[Category.Landmarks] = LoadWordsFromFile(landmarksDatabase);

        wordDictionaries[Category.Vegetables] = LoadWordsFromFile(vegetablesDatabase);
        wordDictionaries[Category.Fruits] = LoadWordsFromFile(fruitsDatabase);
        wordDictionaries[Category.CuisineDishes] = LoadWordsFromFile(cuisineDishesDatabase);
        wordDictionaries[Category.SweetBakery] = LoadWordsFromFile(sweetBakeryDatabase);

        wordDictionaries[Category.Mammals] = LoadWordsFromFile(mammalsDatabase);
        wordDictionaries[Category.Birds] = LoadWordsFromFile(birdsDatabase);
        wordDictionaries[Category.Insects] = LoadWordsFromFile(insectsDatabase);
        wordDictionaries[Category.Reptiles] = LoadWordsFromFile(reptilesDatabase);
        wordDictionaries[Category.SeaCreatures] = LoadWordsFromFile(seaCreaturesDatabase);

        wordDictionaries[Category.Movies] = LoadWordsFromFile(moviesDatabase != null ? moviesDatabase : entertainmentDatabase);
        wordDictionaries[Category.TVShows] = LoadWordsFromFile(tvShowsDatabase);

        wordDictionaries[Category.ClothingBrand] = LoadWordsFromFile(clothingBrandDatabase);
        wordDictionaries[Category.ShoesBrand] = LoadWordsFromFile(shoesBrandDatabase);
        wordDictionaries[Category.WatchesBrand] = LoadWordsFromFile(watchesBrandDatabase);
        wordDictionaries[Category.ElectronicsBrand] = LoadWordsFromFile(electronicsBrandDatabase);
        wordDictionaries[Category.AutomobileBrand] = LoadWordsFromFile(automobileBrandDatabase);
        wordDictionaries[Category.PerfumeBrand] = LoadWordsFromFile(perfumeBrandDatabase);

        wordDictionaries[Category.IndoorSports] = LoadWordsFromFile(indoorSportsDatabase);
        wordDictionaries[Category.OutdoorSports] = LoadWordsFromFile(outdoorSportsDatabase);
        wordDictionaries[Category.VideoGames] = LoadWordsFromFile(videoGamesDatabase);

        wordDictionaries[Category.HouseholdItems] = LoadWordsFromFile(householdDatabase);
        wordDictionaries[Category.Electronics] = LoadWordsFromFile(electronicsDatabase);
        wordDictionaries[Category.Tools] = LoadWordsFromFile(toolsDatabase);

        foreach (Category category in System.Enum.GetValues(typeof(Category)).Cast<Category>().Where(DifficultySettings.IsMainCategory))
        {
            var words = new HashSet<string>();
            foreach (Category subCategory in DifficultySettings.GetSubCategories(category))
                words.UnionWith(wordDictionaries[subCategory]);
            wordDictionaries[category] = words;
        }

        wordDictionaries[Category.Person].UnionWith(LoadWordsFromFile(politiciansDatabase));
        wordDictionaries[Category.Person].UnionWith(LoadWordsFromFile(athletesDatabase));
        wordDictionaries[Category.AnimalBirds].UnionWith(wordDictionaries[Category.Insects]);
        wordDictionaries[Category.Brands].UnionWith(wordDictionaries[Category.ShoesBrand]);
        wordDictionaries[Category.Entertainment].UnionWith(LoadWordsFromFile(entertainmentDatabase));

        startingLetters = wordDictionaries.ToDictionary(
            entry => entry.Key,
            entry => entry.Value.Select(word => char.ToUpperInvariant(word[0])).ToHashSet());
        LogDatabaseStats();
    }


    private void LogDatabaseStats()
    {
        Debug.Log("<color=cyan>=== Word Database Loaded ===</color>");
        
        Debug.Log("<color=yellow>--- Main Categories ---</color>");
        Debug.Log($"Person: {GetWordCount(Category.Person)} words");
        Debug.Log($"Place: {GetWordCount(Category.Place)} words");
        Debug.Log($"Food: {GetWordCount(Category.Food)} words");
        Debug.Log($"AnimalBirds: {GetWordCount(Category.AnimalBirds)} words");
        Debug.Log($"Entertainment: {GetWordCount(Category.Entertainment)} words");
        Debug.Log($"Brands: {GetWordCount(Category.Brands)} words");
        Debug.Log($"Sports: {GetWordCount(Category.Sports)} words");
        Debug.Log($"Things: {GetWordCount(Category.Things)} words");
        
        Debug.Log("<color=yellow>--- Sub-Categories ---</color>");
        foreach (var kvp in wordDictionaries)
        {
            if (!DifficultySettings.IsMainCategory(kvp.Key))
            {
                Debug.Log($"{kvp.Key}: {kvp.Value.Count} words");
            }
        }
    }

    private int GetWordCount(Category category)
    {
        return wordDictionaries.ContainsKey(category) ? wordDictionaries[category].Count : 0;
    }

    private HashSet<string> LoadWordsFromFile(TextAsset textAsset)
    {
        HashSet<string> words = new HashSet<string>();

        if (textAsset == null)
        {
            return words;
        }

        string[] lines = textAsset.text.Split('\n');
        foreach (string line in lines)
        {
            string word = line.Trim().ToLowerInvariant();
            int annotation = word.IndexOf(" (also ", System.StringComparison.Ordinal);
            if (annotation >= 0) word = word.Substring(0, annotation);
            if (!string.IsNullOrEmpty(word))
            {
                words.Add(word);
            }
        }

        return words;
    }

    public bool HasWordStartingWith(Category category, char letter)
    {
        return startingLetters.TryGetValue(category, out var letters) && letters.Contains(letter);
    }

    public bool IsValidWord(Category category, string word)
    {
        if (string.IsNullOrEmpty(word)) return false;
        if (!wordDictionaries.ContainsKey(category)) return false;

        string normalizedWord = word.Trim().ToLowerInvariant();
        return wordDictionaries[category].Contains(normalizedWord);
    }

    public bool HasSpellingMistake(Category category, string word, out string correctedWord)
    {
        correctedWord = null;
        if (string.IsNullOrEmpty(word)) return false;
        if (!wordDictionaries.ContainsKey(category)) return false;

        string normalizedWord = word.Trim().ToLowerInvariant();

        if (wordDictionaries[category].Contains(normalizedWord))
        {
            return false;
        }

        foreach (string validWord in wordDictionaries[category])
        {
            int distance = LevenshteinDistance(normalizedWord, validWord);
            if (distance <= LEVENSHTEIN_THRESHOLD)
            {
                correctedWord = validWord;
                return true;
            }
        }

        return false;
    }

    public string GetRandomWordStartingWith(Category category, char letter, List<string> excludeWords = null)
    {
        if (!wordDictionaries.ContainsKey(category))
        {
            Debug.LogWarning($"No words found for category: {category}");
            return null;
        }

        List<string> matchingWords = new List<string>();
        char upperLetter = char.ToUpper(letter);

        foreach (string word in wordDictionaries[category])
        {
            if (!string.IsNullOrEmpty(word) && char.ToUpper(word[0]) == upperLetter)
            {
                if (excludeWords == null || !excludeWords.Contains(word.Trim().ToLower()))
                {
                    matchingWords.Add(word);
                }
            }
        }

        if (matchingWords.Count == 0)
        {
            Debug.LogWarning($"No words starting with '{letter}' found for category: {category} (after exclusions)");
            return null;
        }

        return matchingWords[Random.Range(0, matchingWords.Count)];
    }

    public string GetRandomWord(Category category)
    {
        if (category != Category.Person && DifficultySettings.IsMainCategory(category))
        {
            var availableSubCategories = DifficultySettings.GetSubCategories(category)
                .Where(subCategory => wordDictionaries[subCategory].Count > 0).ToList();
            if (availableSubCategories.Count > 0)
                category = availableSubCategories[Random.Range(0, availableSubCategories.Count)];
        }

        if (!wordDictionaries.ContainsKey(category)) return null;
        if (wordDictionaries[category].Count == 0) return null;
        return wordDictionaries[category].ElementAt(Random.Range(0, wordDictionaries[category].Count));
    }

    private int LevenshteinDistance(string s, string t)
    {
        int n = s.Length;
        int m = t.Length;
        int[,] d = new int[n + 1, m + 1];

        if (n == 0) return m;
        if (m == 0) return n;

        for (int i = 0; i <= n; i++) d[i, 0] = i;
        for (int j = 0; j <= m; j++) d[0, j] = j;

        for (int i = 1; i <= n; i++)
        {
            for (int j = 1; j <= m; j++)
            {
                int cost = (t[j - 1] == s[i - 1]) ? 0 : 1;
                d[i, j] = Mathf.Min(
                    Mathf.Min(d[i - 1, j] + 1, d[i, j - 1] + 1),
                    d[i - 1, j - 1] + cost);
            }
        }

        return d[n, m];
    }
}
