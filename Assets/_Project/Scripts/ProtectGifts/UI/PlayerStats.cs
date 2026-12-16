
using UnityEngine;
using System;

public class PlayerStats : MonoBehaviour
{
    [SerializeField] private int _lives = 3;
    [SerializeField] private int _score = 0;
    [SerializeField] private float _damageCooldown = 1f;

    private float _nextDamageTime;

    public int Lives => _lives;
    public int Score => _score;
    public bool IsEliminated { get; private set; }

    public event Action OnStatsChanged;
    public event Action OnPlayerEliminated;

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
