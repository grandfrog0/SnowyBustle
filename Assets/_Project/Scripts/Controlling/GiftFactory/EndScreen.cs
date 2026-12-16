using System.Text;
using TMPro;
using UnityEngine;
using Zenject;

public class EndScreen : MonoBehaviour
{
    [Inject] private MinigameDataContainer _minigame;
    [SerializeField] private GiftScoreCounter _score;
    [SerializeField] private TMP_Text _scoreText;
    [SerializeField] private GameObject _testCanvas;

    public void Show()
    {
        gameObject.SetActive(true);

        StringBuilder b = new StringBuilder();
        for (int i = 0; i < _score.Score.Count; i++)
        {
            b.Append($"{_minigame.PlayerInputs[i].Name}: {Mathf.RoundToInt(_score.Score[i])}\n");
        }
        _scoreText.text = b.ToString();

        _testCanvas.SetActive(false);
    }
}
