using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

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

    [Serializable]
    private sealed class Catalog
    {
        public int version;
        public CatalogAnswer[] entries;
    }

    [Serializable]
    private sealed class CatalogAnswer
    {
        public string id;
        public string category;
        public string name;
        public string[] aliases;
    }

    private readonly Dictionary<Category, AnswerIndex> answers = new Dictionary<Category, AnswerIndex>();
    private const int LevenshteinThreshold = 2;
    internal string CatalogVersion { get; private set; }

    private void Awake()
    {
        if (instance != null)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        LoadDatabases();
    }

    private void LoadDatabases()
    {
        foreach (Category category in Enum.GetValues(typeof(Category)))
            answers.Add(category, new AnswerIndex());

        LoadWords(Category.CommonName, anyNameDatabase);
        LoadWords(Category.Authors, authorsDatabase);
        LoadWords(Category.HistoricalFigures, historicalFiguresDatabase);
        LoadWords(Category.Actors, actorsActressesDatabase);
        LoadWords(Category.Person, politiciansDatabase);
        LoadWords(Category.Person, athletesDatabase);

        LoadWords(Category.Countries, countriesDatabase);
        LoadWords(Category.Cities, citiesDatabase);
        LoadWords(Category.Landmarks, landmarksDatabase);

        LoadWords(Category.Vegetables, vegetablesDatabase);
        LoadWords(Category.Fruits, fruitsDatabase);
        LoadWords(Category.CuisineDishes, cuisineDishesDatabase);
        LoadWords(Category.SweetBakery, sweetBakeryDatabase);

        LoadWords(Category.Mammals, mammalsDatabase);
        LoadWords(Category.Birds, birdsDatabase);
        LoadWords(Category.Insects, insectsDatabase);
        LoadWords(Category.Reptiles, reptilesDatabase);
        LoadWords(Category.SeaCreatures, seaCreaturesDatabase);

        LoadWords(Category.Entertainment, entertainmentDatabase);
        LoadWords(Category.Movies, moviesDatabase != null ? moviesDatabase : entertainmentDatabase);
        LoadWords(Category.TVShows, tvShowsDatabase);

        LoadWords(Category.ClothingBrand, clothingBrandDatabase);
        LoadWords(Category.ShoesBrand, shoesBrandDatabase);
        LoadWords(Category.WatchesBrand, watchesBrandDatabase);
        LoadWords(Category.ElectronicsBrand, electronicsBrandDatabase);
        LoadWords(Category.AutomobileBrand, automobileBrandDatabase);
        LoadWords(Category.PerfumeBrand, perfumeBrandDatabase);

        LoadWords(Category.IndoorSports, indoorSportsDatabase);
        LoadWords(Category.OutdoorSports, outdoorSportsDatabase);
        LoadWords(Category.VideoGames, videoGamesDatabase);

        LoadWords(Category.HouseholdItems, householdDatabase);
        LoadWords(Category.Electronics, electronicsDatabase);
        LoadWords(Category.Tools, toolsDatabase);

        int geoNamesVersion = LoadCatalog("GeoNamesPlaces");
        int vocabularyVersion = LoadCatalog("CategoryVocabulary");
        int wikidataVersion = LoadCatalog("WikidataCategories");
        int reviewedVersion = LoadCatalog("AnswerCatalog", reviewed: true);
        CatalogVersion = $"2.{geoNamesVersion}.{vocabularyVersion}.{wikidataVersion}.{reviewedVersion}";
        foreach (Category category in answers.Keys)
        {
            foreach (Category subCategory in DifficultySettings.GetSubCategories(category))
                answers[category].Merge(answers[subCategory]);
        }
        answers[Category.AnimalBirds].Merge(answers[Category.Insects]);
        answers[Category.Brands].Merge(answers[Category.ShoesBrand]);

        foreach (var index in answers.Values)
            index.BuildLookups();
    }

    private void LoadWords(Category category, TextAsset source)
    {
        if (source == null) return;

        foreach (string line in source.text.Split('\n'))
        {
            string name = line.Trim().TrimStart('\ufeff');
            int annotation = name.IndexOf(" (also ", StringComparison.OrdinalIgnoreCase);
            if (annotation >= 0) name = name.Substring(0, annotation);

            // Legacy location files include the country or territory owner alongside the answer.
            if (category == Category.Landmarks)
            {
                int separator = name.LastIndexOf(" – ", StringComparison.Ordinal);
                if (separator < 0) separator = name.LastIndexOf(" — ", StringComparison.Ordinal);
                if (separator >= 0) name = name.Substring(0, separator);
            }
            else if (category == Category.Countries && name.EndsWith(")", StringComparison.Ordinal))
            {
                int owner = name.LastIndexOf(" (", StringComparison.Ordinal);
                if (owner >= 0) name = name.Substring(0, owner);
            }

            string normalized = AnswerIndex.Normalize(name);
            if (normalized.Length > 0)
                answers[category].Add(name, "listed:" + normalized, AnswerIndex.ListedName);
        }
    }

    private int LoadCatalog(string assetName, bool reviewed = false)
    {
        var asset = Resources.Load<TextAsset>("WordDatabase/" + assetName);
        if (asset == null)
        {
            Debug.LogWarning($"Answer catalog {assetName} is missing.");
            return 0;
        }

        Catalog catalog = JsonUtility.FromJson<Catalog>(asset.text);
        if (catalog?.entries == null || catalog.version <= 0)
        {
            Debug.LogError($"Answer catalog {assetName} has no entries or version.");
            return 0;
        }

        foreach (var entry in catalog.entries)
        {
            if (!Enum.TryParse(entry.category, out Category category) ||
                !answers.TryGetValue(category, out var index) ||
                string.IsNullOrWhiteSpace(entry.id) || string.IsNullOrWhiteSpace(entry.name))
            {
                Debug.LogError($"Invalid entry in answer catalog {assetName}: {entry.name}");
                continue;
            }

            index.Add(entry.name, entry.id, reviewed ? AnswerIndex.ReviewedName : AnswerIndex.SourcedName);
            foreach (string alias in entry.aliases ?? Array.Empty<string>())
                index.Add(alias, entry.id, reviewed ? AnswerIndex.ReviewedAlias : AnswerIndex.SourcedAlias);
        }
        return catalog.version;
    }

    public bool HasWordStartingWith(Category category, char letter) =>
        answers.TryGetValue(category, out var index) && index.ForLetter(letter).Count > 0;

    public bool TryResolveAnswer(Category category, string answer, out string answerId)
    {
        answerId = null;
        return answers.TryGetValue(category, out var index) && index.TryResolve(answer, out answerId);
    }

    public bool IsValidWord(Category category, string word) => TryResolveAnswer(category, word, out _);

    public bool HasSpellingMistake(Category category, string word, out string correctedWord)
    {
        correctedWord = null;
        string normalized = AnswerIndex.Normalize(word);
        if (normalized.Length == 0 || !answers.TryGetValue(category, out var index) || index.TryResolve(word, out _))
            return false;

        foreach (var entry in index.Entries)
        {
            string candidate = AnswerIndex.Normalize(entry.Spelling);
            if (Math.Abs(normalized.Length - candidate.Length) <= LevenshteinThreshold &&
                LevenshteinDistance(normalized, candidate) <= LevenshteinThreshold)
            {
                correctedWord = entry.Spelling;
                return true;
            }
        }
        return false;
    }

    public string GetRandomWordStartingWith(Category category, char letter, List<string> excludeWords = null)
    {
        if (!answers.TryGetValue(category, out var index)) return null;

        IReadOnlyList<AnswerIndex.Entry> candidates = index.ForLetter(letter);
        if (excludeWords != null && excludeWords.Count > 0)
        {
            var excludedIds = new HashSet<string>();
            foreach (string word in excludeWords)
            {
                if (index.TryResolve(word, out string id)) excludedIds.Add(id);
            }
            candidates = candidates.Where(entry => !excludedIds.Contains(entry.Id)).ToArray();
        }

        return candidates.Count > 0 ? candidates[Random.Range(0, candidates.Count)].Spelling : null;
    }

    public string GetRandomWord(Category category)
    {
        if (category != Category.Person && DifficultySettings.IsMainCategory(category))
        {
            var subCategories = DifficultySettings.GetSubCategories(category)
                .Where(subCategory => answers[subCategory].Entries.Any()).ToList();
            if (subCategories.Count > 0)
                category = subCategories[Random.Range(0, subCategories.Count)];
        }

        if (!answers.TryGetValue(category, out var index)) return null;

        var entries = index.Entries.ToArray();
        return entries.Length > 0 ? entries[Random.Range(0, entries.Length)].Spelling : null;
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
