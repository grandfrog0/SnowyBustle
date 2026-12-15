
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Zenject;

public class SnowmanLidearbord : MonoBehaviour
{
    [Inject] private MinigameDataContainer _minigameDataContainer;
    [Inject] private LeaderboardContainer _leaderboardContainer;

    [Header("Таймер")]
    [SerializeField] private float _gameDuration = 120f;
    [SerializeField] private TMP_Text _timerText;

    [Header("Игроки")]
    [SerializeField] private PlayerStats[] _players;

    [Header("Экран окончания")]
    [SerializeField] private GameObject _endPanel;
    [SerializeField] private TMP_Text _endText;
    [SerializeField] private GameObject _hideOnEnd;

    [Header("Рейтинг")]
    [SerializeField] private LeaderboardViewer _leaderboardViewer;

    private float _timer;
    private bool _gameStarted;
    private bool _gameEnded;

    private void Start()
    {
        _timer = _gameDuration;
        _gameStarted = true;

        if (_endPanel != null) 
            _endPanel.SetActive(false);

        if (_leaderboardViewer != null)
            _leaderboardViewer.gameObject.SetActive(false);

        FindPlayers();
        UpdateTimerText();
    }

    private void Update()
    {
        if (!_gameStarted || _gameEnded)
            return;

        _timer -= Time.deltaTime;

        if (_timer < 0f)
            _timer = 0f;

        UpdateTimerText();

        if (_timer <= 0f)
        {
            EndGame();
            return;
        }

        CheckPlayers();
    }

    private void FindPlayers()
    {
        _players = FindObjectsOfType<PlayerStats>();
    }

    private void UpdateTimerText()
    {
        if (_timerText == null)
            return;

        int minutes = Mathf.FloorToInt(_timer / 60f);
        int seconds = Mathf.FloorToInt(_timer % 60f);

        _timerText.text = $"{minutes:00}:{seconds:00}";
    }

    private void CheckPlayers()
    {
        if (_players == null || _players.Length == 0)
            return;

        foreach (PlayerStats player in _players)
        {
            if (player != null && !player.IsEliminated)
                return;
        }

        EndGame();
    }

    private void EndGame()
    {
        if (_gameEnded)
            return;

        _gameEnded = true;
        _gameStarted = false;

        SaveResults();

        if (_endText != null)
            _endText.text = "ИГРА ОКОНЧЕНА";

        if (_endPanel != null)
            _endPanel.SetActive(true);

        if (_hideOnEnd != null)
            _hideOnEnd.SetActive(false);

        ShowLeaderboard();

        Debug.Log("Игра окончена!");
    }

    private void SaveResults()
    {
        if (_minigameDataContainer == null || _minigameDataContainer.Stat == null || _leaderboardContainer == null)
        {
            Debug.LogWarning("Не удалось получить данные рейтинга!");
            return;
        }

        foreach (PlayerStats player in _players)
        {
            if (player == null)
                continue;

            PlayerControllers controller = player.GetComponent<PlayerControllers>();

            if (controller == null)
                continue;

            string playerName = controller.PlayerName;

            if (string.IsNullOrWhiteSpace(playerName))
                continue;

            PlayerRating oldRating = _minigameDataContainer.Stat.PlayerRatings.Find(x => x.Name == playerName);

            int oldScore = oldRating != null ? oldRating.Score : 0;
            int totalScore = oldScore + player.Score;

            _minigameDataContainer.Stat.AddRating(
                new PlayerRating
                {
                    Name = playerName,
                    Score = totalScore
                });
        }

        Debug.Log("Результаты игроков сохранены!");
    }

    private void ShowLeaderboard()
    {
        if (_leaderboardViewer == null)
        {
            Debug.LogWarning("LeaderboardViewer не назначен!");
            return;
        }

        if (_minigameDataContainer == null || _minigameDataContainer.Info == null)
        {
            Debug.LogWarning("Не найдена информация о мини-игре!");
            return;
        }

        _leaderboardViewer.gameObject.SetActive(true);
        _leaderboardViewer.SetMinigame(_minigameDataContainer.Info);
    }
}
