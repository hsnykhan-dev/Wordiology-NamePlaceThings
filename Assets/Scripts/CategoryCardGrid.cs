using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;

public class CategoryCardGrid : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CategoryCard categoryCardPrefab;
    [SerializeField] private Transform row1Container;
    [SerializeField] private Transform row2Container;
    
    [Header("Settings")]
    [SerializeField] private float cardWidth = 266f;
    [SerializeField] private float cardHeight = 267f;
    
    private List<CategoryCard> categoryCards = new List<CategoryCard>();
    private CategoryCard currentlySelectedCard;
    
    public event Action<CategoryCard> OnCategorySelected;
    public event Action<Category, string> OnAnswerSubmitted;
    
    public int SubmittedCount => categoryCards.Count(card => card.HasAnswer);
    public CategoryCard CurrentlySelectedCard => currentlySelectedCard;
    
    public void Initialize(List<Category> categories)
    {
        ClearCards();
        
        int totalCategories = categories.Count;
        int cardsPerRow = Mathf.CeilToInt(totalCategories / 2f);
        
        Debug.Log($"<color=cyan>Generating {totalCategories} category cards ({cardsPerRow} per row)</color>");
        
        for (int i = 0; i < categories.Count; i++)
        {
            Category category = categories[i];
            Transform targetRow = (i < cardsPerRow) ? row1Container : row2Container;
            
            CreateCategoryCard(category, targetRow);
        }
    }
    
    private void CreateCategoryCard(Category category, Transform parent)
    {
        if (categoryCardPrefab == null || parent == null)
        {
            Debug.LogError("<color=red>CategoryCard prefab or parent is null!</color>");
            return;
        }
        
        CategoryCard card = Instantiate(categoryCardPrefab, parent);
        
        Sprite icon = CategoryIconMapper.Instance != null 
            ? CategoryIconMapper.Instance.GetGameScreenIcon(category) 
            : null;
        
        string categoryName = DifficultySettings.GetCategoryDisplayName(category);
        
        card.Initialize(category, icon, categoryName);
        card.OnCardClicked += HandleCardClicked;
        
        RectTransform cardRect = card.GetComponent<RectTransform>();
        if (cardRect != null)
        {
            cardRect.sizeDelta = new Vector2(cardWidth, cardHeight);
        }
        
        UnityEngine.UI.LayoutElement layoutElement = card.GetComponent<UnityEngine.UI.LayoutElement>();
        if (layoutElement == null)
        {
            layoutElement = card.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
        }
        layoutElement.preferredWidth = cardWidth;
        layoutElement.preferredHeight = cardHeight;
        layoutElement.minWidth = cardWidth;
        layoutElement.minHeight = cardHeight;
        
        categoryCards.Add(card);
        
        Debug.Log($"<color=lime>✓ Created card for {category} with icon: {icon != null}</color>");
    }
    
    private void HandleCardClicked(CategoryCard clickedCard)
    {
        if (currentlySelectedCard != null)
        {
            currentlySelectedCard.SetSelected(false);
        }
        
        currentlySelectedCard = clickedCard;
        clickedCard.SetSelected(true);
        
        OnCategorySelected?.Invoke(clickedCard);
    }
    
    public void SubmitAnswerForCurrentCategory(string answer)
    {
        if (currentlySelectedCard == null || string.IsNullOrWhiteSpace(answer))
        {
            return;
        }
        
        currentlySelectedCard.SubmitAnswer(answer);
        OnAnswerSubmitted?.Invoke(currentlySelectedCard.Category, answer);
        
        currentlySelectedCard = null;
    }

    public void SubmitAnswerForCategory(Category category, string answer)
    {
        if (string.IsNullOrWhiteSpace(answer))
        {
            return;
        }

        CategoryCard targetCard = categoryCards.Find(card => card.Category == category);
        
        if (targetCard != null)
        {
            targetCard.SubmitAnswer(answer);
            OnAnswerSubmitted?.Invoke(category, answer);
        }
        else
        {
            Debug.LogWarning($"<color=yellow>Could not find card for category: {category}</color>");
        }
    }
    
    public Dictionary<Category, string> GetAllAnswers()
    {
        Dictionary<Category, string> answers = new Dictionary<Category, string>();
        
        foreach (CategoryCard card in categoryCards)
        {
            if (card.HasAnswer)
            {
                answers[card.Category] = card.SubmittedAnswer;
            }
        }
        
        return answers;
    }
    
    public void ClearAllAnswers()
    {
        foreach (CategoryCard card in categoryCards)
        {
            card.ClearAnswer();
        }
        
        currentlySelectedCard = null;
    }
    
    private void ClearCards()
    {
        foreach (CategoryCard card in categoryCards)
        {
            if (card != null)
            {
                card.OnCardClicked -= HandleCardClicked;
                Destroy(card.gameObject);
            }
        }
        
        categoryCards.Clear();
        currentlySelectedCard = null;
    }
    
    private void OnDestroy()
    {
        ClearCards();
    }
}
