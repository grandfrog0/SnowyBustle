using System;
using System.Collections;
using TMPro;
using UnityEngine;

public class GiftGameCounter : MonoBehaviour
{
    public static event Action OnTimerFinish;

    [SerializeField] private int _seconds = 180;
    [SerializeField] private TMP_Text _timerText;

    private void Start()
    {
        GiftPlayerSpawner.OnGameStart += StartTimer;
    }

    private void OnDestroy()
    {
        GiftPlayerSpawner.OnGameStart -= StartTimer;
    }

    public void StartTimer()
    {
        StartCoroutine(TimerRoutine(_seconds));
    }

    private IEnumerator TimerRoutine(int seconds)
    {
        for (int i = seconds; i > 0; i--)
        {
            _timerText.text = i.ToString();
            yield return new WaitForSeconds(1f);
        }

        _timerText.text = "";

        OnTimerFinish?.Invoke();
    }
}
