using TMPro;
using UnityEngine;

public class PlayerWorldUI : MonoBehaviour
{
    [SerializeField] private PlayerStats _playerStats;
    [SerializeField] private TMP_Text _livesText;
    [SerializeField] private TMP_Text _scoreText;

    private void OnEnable()
    {
        _playerStats.OnStatsChanged += UpdateUI;
        UpdateUI();
    }

    private void OnDisable()
    {
        _playerStats.OnStatsChanged -= UpdateUI;
    }

    private void UpdateUI()
    {
        _livesText.text = _playerStats.Lives.ToString();
        _scoreText.text = _playerStats.Score.ToString();
    }
}


