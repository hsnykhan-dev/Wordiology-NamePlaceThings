using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections;

public class CategoryCard : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Image outlineImage;
    [SerializeField] private Image iconImage;
    [SerializeField] private TextMeshProUGUI categoryNameText;
    
    [Header("Visual Settings")]
    [SerializeField] private Color defaultColor = Color.white;
    [SerializeField] private Color submittedColor = new Color(1f, 1f, 1f, 0.2f);
    [SerializeField, Range(0f, 0.2f)] private float answerPop = 0.12f;
    
    public enum CardState { Default, Selected, Submitted }
    
    private CardState currentState = CardState.Default;
    private Category category;
    private string submittedAnswer = "";
    private string originalCategoryName = "";
    
    public event Action<CategoryCard> OnCardClicked;
    
    public Category Category => category;
    public CardState State => currentState;
    public string SubmittedAnswer => submittedAnswer;
    public bool HasAnswer => !string.IsNullOrEmpty(submittedAnswer);
    
    private Button button;
    private Coroutine answerAnimation;
    private Vector3 iconRestScale;
    
    private void Awake()
    {
        button = GetComponent<Button>();
        if (iconImage != null) iconRestScale = iconImage.rectTransform.localScale;
        if (button != null)
        {
            button.onClick.AddListener(HandleClick);
        }
    }
    
    public void Initialize(Category category, Sprite icon, string categoryName)
    {
        this.category = category;
        this.originalCategoryName = categoryName;
        
        if (iconImage != null && icon != null)
        {
            iconImage.sprite = icon;
        }
        
        if (categoryNameText != null)
        {
            categoryNameText.text = categoryName;
        }
        
        SetState(CardState.Default);
    }
    
    public void SetState(CardState newState)
    {
        currentState = newState;
        UpdateVisuals();
    }
    
    public void SetSelected(bool selected)
    {
        if (currentState == CardState.Submitted)
        {
            return;
        }
        
        SetState(selected ? CardState.Selected : CardState.Default);
    }
    
    public void SubmitAnswer(string answer)
    {
        submittedAnswer = answer;
        SetState(CardState.Submitted);
        
        if (categoryNameText != null)
        {
            string displayText = TruncateAnswer(answer);
            categoryNameText.text = displayText;
        }

        StopAnswerAnimation();
        if (isActiveAndEnabled && iconImage != null && answerPop > 0f)
        {
            answerAnimation = StartCoroutine(AnimateAnswer());
        }
    }

    private IEnumerator AnimateAnswer()
    {
        const float duration = 0.16f;
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            float t = elapsed / duration;
            iconImage.rectTransform.localScale = iconRestScale * (1f + answerPop * (1f - t) * (1f - t));
            yield return null;
        }
        iconImage.rectTransform.localScale = iconRestScale;
        answerAnimation = null;
    }

    private void StopAnswerAnimation()
    {
        if (answerAnimation == null) return;
        StopCoroutine(answerAnimation);
        answerAnimation = null;
        if (iconImage != null) iconImage.rectTransform.localScale = iconRestScale;
    }

    private void OnDisable()
    {
        StopAnswerAnimation();
    }
    
    private string TruncateAnswer(string answer)
    {
        if (string.IsNullOrEmpty(answer))
        {
            return originalCategoryName;
        }
        
        if (answer.Length > 7)
        {
            return answer.Substring(0, 7) + "...";
        }
        
        return answer;
    }
    
    public void ClearAnswer()
    {
        StopAnswerAnimation();
        submittedAnswer = "";
        SetState(CardState.Default);
        
        if (categoryNameText != null)
        {
            categoryNameText.text = originalCategoryName;
        }
    }
    
    private void UpdateVisuals()
    {
        if (backgroundImage == null) return;
        
        switch (currentState)
        {
            case CardState.Default:
                backgroundImage.color = defaultColor;
                if (outlineImage != null) outlineImage.gameObject.SetActive(false);
                break;
                
            case CardState.Selected:
                backgroundImage.color = defaultColor;
                if (outlineImage != null) outlineImage.gameObject.SetActive(true);
                break;
                
            case CardState.Submitted:
                backgroundImage.color = submittedColor;
                if (outlineImage != null) outlineImage.gameObject.SetActive(false);
                break;
        }
    }
    
    private void HandleClick()
    {
        OnCardClicked?.Invoke(this);
    }
    
    private void OnDestroy()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(HandleClick);
        }
    }
}
