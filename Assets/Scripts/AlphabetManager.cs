using UnityEngine;

public class AlphabetManager : MonoBehaviour
{
    private static AlphabetManager instance;
    public static AlphabetManager Instance => instance;

    private char selectedLetter;
    private static char staticSelectedLetter = 'A';

    internal const string Letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";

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

    public static void SetSelectedLetter(char letter)
    {
        staticSelectedLetter = char.ToUpperInvariant(letter);
        Debug.Log($"<color=lime>✓ Letter set to: {staticSelectedLetter}</color>");
    }

    public static char GetSelectedLetter()
    {
        return staticSelectedLetter;
    }

    public static bool StartsWithSelectedLetter(string answer)
    {
        return AnswerIndex.StartsWith(answer, staticSelectedLetter);
    }
}
