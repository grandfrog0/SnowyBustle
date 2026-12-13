using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerRatingView : MonoBehaviour
{
    [SerializeField] private TMP_Text _nameText;
    [SerializeField] private TMP_Text _scoreText;
    [SerializeField] private Image _outlineImage;
    [SerializeField] private Image _additinalSpriteImage;

    public void Initialize(RatingViewConfig ratingViewConfig, string playerName, int score)
    {
        _nameText.text = playerName;
        _scoreText.text = $"{score:00}";

        _outlineImage.color = ratingViewConfig.OutlineColor;

        _additinalSpriteImage.gameObject.SetActive(ratingViewConfig.AdditionalIcon != null);
        _additinalSpriteImage.sprite = ratingViewConfig.AdditionalIcon;
    }
}
