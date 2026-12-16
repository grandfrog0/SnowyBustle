
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using Zenject;

public class SnowmanLidearbord : MonoBehaviour
{
    [Inject] private MinigameDataContainer _minigameDataContainer;
    [Inject] private LeaderboardContainer _leaderboardContainer;
    
    [SerializeField] private UnityEngine.UI.Button _lobbyButton;
    [SerializeField] private int _lobbySceneIndex = 0;

    [Header("Таймер")]
    [SerializeField] private float _gameDuration = 120f;
    [SerializeField] private TMP_Text _timerText;

    [Header("Панель окончания")]
    [SerializeField] private GameObject _endPanel;
    [SerializeField] private TMP_Text _endTitle;
    [SerializeField] private TMP_Text _elapsedTimeText;
    [SerializeField] private TMP_Text _resultsText;

    private PlayerStats[] _players;

    private float _timer;
    private float _startTime;
    private bool _gameEnded;

    private void Start()
    {
        _timer = _gameDuration;
        _startTime = Time.time;

        if (_endPanel != null)
            _endPanel.SetActive(false);

        if (_lobbyButton != null)
            _lobbyButton.onClick.AddListener(GoToLobby);

        FindPlayers();
        UpdateTimerText();
    }

    private void Update()
    {
        if (_gameEnded)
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

        _timerText.text = FormatTime(_timer);
    }

    private string FormatTime(float time)
    {
        int minutes = Mathf.FloorToInt(time / 60f);
        int seconds = Mathf.FloorToInt(time % 60f);

        return $"{minutes:00}:{seconds:00}";
    }

    private void CheckPlayers()
    {
        // Повторно ищем игроков, если они ещё не появились в сцене
        if (_players == null || _players.Length == 0)
            FindPlayers();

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

        float elapsedTime = Time.time - _startTime;

        SaveResults();
        ShowResults(elapsedTime);

        Debug.Log("Игра окончена!");
    }

    private void ShowResults(float elapsedTime)
    {
        if (_endPanel != null)
            _endPanel.SetActive(true);

        if (_endTitle != null)
            _endTitle.text = "ИГРА ОКОНЧЕНА";

        if (_elapsedTimeText != null)
            _elapsedTimeText.text =
                "Время игры: " + FormatTime(elapsedTime);

        if (_resultsText != null)
            _resultsText.text = BuildResults();
    }

    private string BuildResults()
    {
        List<PlayerStats> sortedPlayers = _players
            .Where(p => p != null)
            .OrderByDescending(p => p.Score)
            .ToList();

        StringBuilder builder = new StringBuilder();

        builder.AppendLine("РЕЗУЛЬТАТЫ ИГРОКОВ");
        builder.AppendLine();

        for (int i = 0; i < sortedPlayers.Count; i++)
        {
            PlayerStats player = sortedPlayers[i];

            PlayerControllers controller =
                player.GetComponent<PlayerControllers>();

            string playerName = controller != null
                ? controller.PlayerName
                : "Игрок " + (i + 1);

            builder.AppendLine(
                $"{i + 1}. {playerName} — {player.Score} очков");
        }

        return builder.ToString();
    }

    private void SaveResults()
    {
        MinigameStatDto stat = GetOrCreateStat();

        if (stat == null)
        {
            Debug.LogWarning("Не удалось получить статистику мини-игры.");
            return;
        }

        foreach (PlayerStats player in _players)
        {
            if (player == null)
                continue;

            PlayerControllers controller =
                player.GetComponent<PlayerControllers>();

            if (controller == null)
                continue;

            string playerName = controller.PlayerName;

            if (string.IsNullOrWhiteSpace(playerName))
                continue;

            PlayerRating oldRating =
                stat.PlayerRatings.Find(x => x.Name == playerName);

            int oldScore = oldRating != null ? oldRating.Score : 0;

            // Удаляем старые записи, чтобы не создавать дубликаты
            stat.PlayerRatings.RemoveAll(x => x.Name == playerName);

            stat.AddRating(new PlayerRating
            {
                Name = playerName,
                Score = oldScore + player.Score
            });
        }

        Debug.Log("Результаты сохранены!");
    }

    private MinigameStatDto GetOrCreateStat()
    {
        if (_minigameDataContainer == null ||
            _minigameDataContainer.Info == null ||
            _leaderboardContainer == null ||
            _leaderboardContainer.LeaderboardDto == null)
        {
            return null;
        }

        List<MinigameStatDto> stats =
            _leaderboardContainer.LeaderboardDto.MinigameStats;

        if (stats == null)
            return null;

        string id = _minigameDataContainer.Info.Id;

        MinigameStatDto stat = stats.Find(x => x.Id == id);

        if (stat == null)
        {
            stat = new MinigameStatDto { Id = id };
            stats.Add(stat);
        }

        return stat;
    }
    private void GoToLobby()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene(_lobbySceneIndex);
    }
    private void OnDestroy()
    {
        if (_lobbyButton != null)
            _lobbyButton.onClick.RemoveListener(GoToLobby);
    }
}
