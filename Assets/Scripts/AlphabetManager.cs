using UnityEngine;
using System.Collections.Generic;

public class AlphabetManager : MonoBehaviour
{
    private static AlphabetManager instance;
    public static AlphabetManager Instance => instance;

    private char selectedLetter;
    private static char staticSelectedLetter = 'A';

    private const string ALPHABET = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        selectedLetter = staticSelectedLetter;
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    public static char SelectRandomLetter()
    {
        int randomIndex = Random.Range(0, ALPHABET.Length);
        staticSelectedLetter = ALPHABET[randomIndex];
        Debug.Log($"<color=yellow>Random letter selected: {staticSelectedLetter}</color>");
        return staticSelectedLetter;
    }

    public static char SelectPlayableLetter(IReadOnlyList<Category> categories, string excluded = "")
    {
        var letters = new List<char>();
        WordDatabase words = WordDatabase.Instance;
        foreach (char letter in ALPHABET)
        {
            if (excluded.IndexOf(letter) >= 0) continue;
            bool playable = true;
            foreach (Category category in categories)
            {
                if (words == null || words.HasWordStartingWith(category, letter)) continue;
                playable = false;
                break;
            }
            if (playable) letters.Add(letter);
        }

        if (letters.Count == 0)
        {
            foreach (char letter in ALPHABET)
                if (excluded.IndexOf(letter) < 0) letters.Add(letter);
        }
        staticSelectedLetter = letters[Random.Range(0, letters.Count)];
        return staticSelectedLetter;
    }

    public static void SetSelectedLetter(char letter)
    {
        staticSelectedLetter = char.ToUpper(letter);
        Debug.Log($"<color=lime>✓ Letter set to: {staticSelectedLetter}</color>");
    }

    public static char GetSelectedLetter()
    {
        return staticSelectedLetter;
    }

    public static bool StartsWithSelectedLetter(string answer)
    {
        if (string.IsNullOrWhiteSpace(answer))
            return false;

        char firstChar = char.ToUpper(answer.Trim()[0]);
        return firstChar == staticSelectedLetter;
    }
}
