using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Zenject;

public class GiftScoreCounter : MonoBehaviour
{
    public static event Action<int, float> OnScoreChanged;

    [Inject] private MinigameDataContainer _minigameDataContainer;
    [SerializeField] private EndScreen _end;
    public List<float> Score { get; private set; }

    private void Start()
    {
        Camin.OnScoreAdded += AddScore;
        GiftGameCounter.OnTimerFinish += OnTimerFinish;

        Score = new();
        foreach (var x in _minigameDataContainer.PlayerInputs)
        {
            Score.Add(0);
        }
    }

    private void OnTimerFinish()
    {
        for (int i = 0; i < Score.Count; i++)
        {
            Debug.Log(_minigameDataContainer.Stat);
            Debug.Log((_minigameDataContainer.PlayerInputs.Count, Score.Count, i));
            _minigameDataContainer.Stat.AddRating(new PlayerRating
            {
                Name = _minigameDataContainer.PlayerInputs[i].Name,
                Score = Mathf.RoundToInt(Score[i])
            });
        }

        _end.Show();
    }

    public void AddScore(int index, float score)
    {
        Score[index] += score;
        OnScoreChanged?.Invoke(index, Score[index]);
    }

    private void OnDestroy()
    {
        Camin.OnScoreAdded -= AddScore;
        GiftGameCounter.OnTimerFinish -= OnTimerFinish;
    }
}
