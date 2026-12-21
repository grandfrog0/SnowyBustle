
using UnityEngine;
using System;
using System.Collections.Generic;

public class PlayerStats : MonoBehaviour
{
    [SerializeField] private int _lives = 3;
    [SerializeField] private int _score = 0;
    [SerializeField] private float _damageCooldown = 1f;

    // Общий список всех игроков
    private static readonly List<PlayerStats> _players = new List<PlayerStats>();

    public static IReadOnlyList<PlayerStats> Players => _players;

    private float _nextDamageTime;

    public int Lives => _lives;
    public int Score => _score;
    public bool IsEliminated { get; private set; }

    public event Action OnStatsChanged;
    public event Action OnPlayerEliminated;

    // Добавляем игрока в список
    private void OnEnable()
    {
        if (!_players.Contains(this))
            _players.Add(this);
    }

    // Удаляем игрока из списка
    private void OnDisable()
    {
        _players.Remove(this);
    }

    public void LoseLife()
    {
        if (IsEliminated)
            return;

        if (Time.time < _nextDamageTime)
            return;

        _nextDamageTime = Time.time + _damageCooldown;

        _lives--;

        OnStatsChanged?.Invoke();

        if (_lives <= 0)
        {
            IsEliminated = true;
            OnPlayerEliminated?.Invoke();
        }
    }

    public void AddScore(int amount)
    {
        if (IsEliminated || amount <= 0)
            return;

        _score += amount;
        OnStatsChanged?.Invoke();
    }
}
