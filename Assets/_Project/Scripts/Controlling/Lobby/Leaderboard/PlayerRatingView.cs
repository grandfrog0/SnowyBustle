using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerRatingView : MonoBehaviour
{
    [SerializeField] private TMP_Text _numberText;
    [SerializeField] private TMP_Text _nameText;
    [SerializeField] private TMP_Text _scoreText;
    [SerializeField] private Image _outlineImage;
    [SerializeField] private Image _additinalSpriteImage;

    public void Initialize(RatingViewConfig ratingViewConfig, int index, string playerName, int score)
    {
        _nameText.text = playerName;
        _scoreText.text = $"{score:00}";

        _outlineImage.color = ratingViewConfig.OutlineColor;

        _numberText.gameObject.SetActive(ratingViewConfig.AdditionalIcon == null);
        _numberText.text = $"#{index + 1}";

        _additinalSpriteImage.gameObject.SetActive(ratingViewConfig.AdditionalIcon != null);
        _additinalSpriteImage.sprite = ratingViewConfig.AdditionalIcon;
    }
}
