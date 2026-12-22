using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using Zenject;

public class Leaderboard : MonoBehaviour
{
    [Inject] private MinigameDataContainer _minigameDataContainer;
    [Inject] private LeaderboardContainer _leaderboardContainer;

    [Header("Таблица")]
    [SerializeField] private TMP_Text _text;
    [SerializeField] private Transform _finish;
    [SerializeField] private float _updateInterval = 0.1f;

    [Header("Финиш")]
    [SerializeField] private float _finishRadius = 6f;

    [Header("Выбывание")]
    [SerializeField] private float _maxLagDistance = 40f;
    [SerializeField] private float _maxLagTime = 3f;

    [Header("Очки")]
    [Tooltip("На сколько секунд рассчитана трасса. Очки = это значение минус время игрока (минимум 1).")]
    [SerializeField] private float _maxRaceTime = 60f;
    [Tooltip("Очки выбывшим, чтобы они тоже попадали в зачёт.")]
    [SerializeField] private int _eliminatedPoints = 5;

    [Header("Экран окончания")]
    [SerializeField] private GameObject _endPanel;
    [SerializeField] private TMP_Text _endText;
    [Tooltip("Что спрятать при окончании гонки (например, LeaderboardPanel). Можно оставить пустым.")]
    [SerializeField] private GameObject _hideOnEnd;

    public Transform Finish => _finish;

    private class Racer
    {
        public SledController Sled;
        public string Name;
        public bool Finished;
        public bool Eliminated;
        public float LagTimer;
        public float Distance;
        public float FinishTime;
        public int Points;
    }

    private readonly List<Racer> _racers = new List<Racer>();
    private readonly List<Racer> _finishOrder = new List<Racer>();

    private float _timer;
    private bool _started;
    private float _startTime;
    private bool _raceEnded;

    private void Update()
    {
        if (_raceEnded)
            return;

        _timer += Time.deltaTime;

        if (_timer < _updateInterval)
            return;

        float dt = _timer;
        _timer = 0f;

        FindNewSleds();

        _racers.RemoveAll(r => r.Sled == null);
        _finishOrder.RemoveAll(r => r.Sled == null);

        if (_racers.Count == 0)
            return;

        UpdateDistances();

        if (!_started)
            TryStart();

        if (_started)
        {
            CheckFinish();
            CheckElimination(dt);
        }

        _text.text = BuildTable("ТЕКУЩИЕ МЕСТА", false);

        // Гонка заканчивается, когда не осталось тех, кто ещё едет (последний финишировал или выбыл)
        if (_started && IsRaceOver())
            EndRace();
    }

    private void FindNewSleds()
    {
        foreach (SledController sled in FindObjectsOfType<SledController>())
        {
            bool known = false;

            foreach (Racer r in _racers)
            {
                if (r.Sled == sled)
                {
                    known = true;
                    break;
                }
            }

            if (known)
                continue;

            string name = sled.Player != null ? sled.Player.Name : "";

            if (string.IsNullOrWhiteSpace(name))
                name = "Игрок " + (sled.Player != null ? sled.Player.Index + 1 : _racers.Count + 1);

            // Очки хранятся по имени, поэтому одинаковые имена нужно различать
            string baseName = name;
            int number = 2;

            while (_racers.Exists(r => r.Name == name))
                name = baseName + " (" + number++ + ")";

            _racers.Add(new Racer { Sled = sled, Name = name });
        }
    }

    private void UpdateDistances()
    {
        foreach (Racer r in _racers)
        {
            Vector3 a = r.Sled.transform.position;
            Vector3 b = _finish.position;
            a.y = 0f;
            b.y = 0f;
            r.Distance = Vector3.Distance(a, b);
        }
    }

    // Старт гонки: момент, когда после отсчёта сани получили право ехать
    private void TryStart()
    {
        foreach (Racer r in _racers)
        {
            if (r.Sled.CanMove)
            {
                _started = true;
                _startTime = Time.time;
                return;
            }
        }
    }

    private void CheckFinish()
    {
        foreach (Racer r in _racers)
        {
            if (r.Finished || r.Eliminated)
                continue;

            if (r.Distance <= _finishRadius)
            {
                r.Finished = true;
                r.FinishTime = Time.time - _startTime;
                _finishOrder.Add(r);

                // Финишировавшие замирают и больше не управляются
                r.Sled.SetMovementEnabled(false);
            }
        }
    }

    private void CheckElimination(float dt)
    {
        // Лидер среди тех, кто ещё едет
        float leaderDistance = float.MaxValue;

        foreach (Racer r in _racers)
        {
            if (!r.Finished && !r.Eliminated && r.Distance < leaderDistance)
                leaderDistance = r.Distance;
        }

        foreach (Racer r in _racers)
        {
            if (r.Finished || r.Eliminated)
                continue;

            if (r.Distance - leaderDistance > _maxLagDistance)
                r.LagTimer += dt;
            else
                r.LagTimer = 0f;

            if (r.LagTimer >= _maxLagTime)
            {
                r.Eliminated = true;
                r.Sled.SetMovementEnabled(false);
            }
        }
    }

    private bool IsRaceOver()
    {
        foreach (Racer r in _racers)
        {
            if (!r.Finished && !r.Eliminated)
                return false;
        }

        return true;
    }

    private List<Racer> GetOrdered()
    {
        var result = new List<Racer>();

        // 1. Финишировавшие по порядку финиша
        result.AddRange(_finishOrder);

        // 2. Те, кто ещё едет, по расстоянию до финиша
        var racing = new List<Racer>();

        foreach (Racer r in _racers)
        {
            if (!r.Finished && !r.Eliminated)
                racing.Add(r);
        }

        racing.Sort((a, b) => a.Distance.CompareTo(b.Distance));
        result.AddRange(racing);

        // 3. Выбывшие в конце
        foreach (Racer r in _racers)
        {
            if (r.Eliminated)
                result.Add(r);
        }

        return result;
    }

    private string BuildTable(string title, bool showResults)
    {
        var sb = new StringBuilder();
        sb.AppendLine(title);
        sb.AppendLine();

        int place = 1;

        foreach (Racer r in GetOrdered())
        {
            if (r.Eliminated)
            {
                sb.Append("- ").Append(r.Name).Append(" (выбыл)");

                if (showResults)
                    sb.Append("   +").Append(r.Points);

                sb.AppendLine();
                continue;
            }

            sb.Append(place++).Append(". ").Append(r.Name);

            if (showResults)
                sb.Append("   ").Append(r.FinishTime.ToString("F1")).Append(" с   +").Append(r.Points);

            sb.AppendLine();
        }

        return sb.ToString();
    }

    private MinigameStatDto GetOrCreateStat()
    {
        return _minigameDataContainer.Stat;

        //if (_minigameDataContainer == null || _minigameDataContainer.Info == null || _leaderboardContainer == null)
        //    return null;

        //string id = _minigameDataContainer.Info.Id;
        //List<MinigameStatDto> stats = _leaderboardContainer.LeaderboardDto.MinigameStats;

        //MinigameStatDto stat = stats.Find(x => x.Id == id);

        //if (stat == null)
        //{
        //    stat = new MinigameStatDto { Id = id };
        //    stats.Add(stat);
        //}

        //return stat;
    }

    private void CalculatePoints()
    {
        foreach (Racer r in _racers)
        {
            if (r.Eliminated || !r.Finished)
            {
                r.Points = _eliminatedPoints;
                continue;
            }

            // Чем быстрее доехал, тем ближе к максимальному времени. Минимум 1 очко.
            int points = Mathf.RoundToInt(_maxRaceTime - r.FinishTime);
            r.Points = Mathf.Max(points, 1);
        }
    }

    private void AwardPoints()
    {
        CalculatePoints();

        MinigameStatDto stat = GetOrCreateStat();

        if (stat == null)
        {
            Debug.LogWarning("Leaderboard: не найдены данные мини-игры, очки не записаны (запусти игру через лобби).");
            return;
        }

        foreach (Racer r in _racers)
        {
            // AddRating заменяет старую запись, поэтому суммируем сами
            //PlayerRating old = stat.PlayerRatings.Find(x => x.Name == r.Name);
            //int total = (old != null ? old.Score : 0) + r.Points;

            stat.AddRating(new PlayerRating { Name = r.Name, Score = r.Points });
        }
    }

    private void EndRace()
    {
        _raceEnded = true;

        AwardPoints();

        if (_endText != null)
            _endText.text = BuildTable("ГОНКА ОКОНЧЕНА", true);

        if (_endPanel != null)
            _endPanel.SetActive(true);

        if (_hideOnEnd != null)
            _hideOnEnd.SetActive(false);
    }

    private void OnDrawGizmos()
    {
        if (_finish == null)
            return;

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(_finish.position, _finishRadius);
    }
}