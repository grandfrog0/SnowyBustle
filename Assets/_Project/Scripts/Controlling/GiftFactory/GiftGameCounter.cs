using System;
using System.Collections;
using TMPro;
using UnityEngine;

public class GiftGameCounter : MonoBehaviour
{
    public static event Action OnTimerFinish;

    [SerializeField] private int _seconds = 180;
    [SerializeField] private TMP_Text _timerText;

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
