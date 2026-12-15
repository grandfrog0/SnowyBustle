using System;
using System.Collections;
using Unity.VisualScripting;
using UnityEngine;
using Random = UnityEngine.Random;

public class Camin : MonoBehaviour
{
    public static event Action<int, float> OnScoreAdded;

    [SerializeField] private Animator _animator;
    [SerializeField] private Transform _giftHandler;
    [SerializeField] private GiftShape _giftShape;
    [SerializeField] private Vector2 _scoreRange;
    private Coroutine _sendGiftRoutine;
    private Gift _currentGift;

    public void SendGift(Gift gift)
    {
        if (gift.Shape != _giftShape)
        {
            gift.DestroyGift();
        }

        if (_currentGift != null)
        {
            UtilizeGift(_currentGift);
        }

        _currentGift = gift;
        gift.Bring(_giftHandler);

        if (_sendGiftRoutine != null)
        {
            StopCoroutine(_sendGiftRoutine);
        }
        _sendGiftRoutine = StartCoroutine(SendGiftRoutine());
    }

    private IEnumerator SendGiftRoutine()
    {
        _animator.Play("SendGift");

        yield return new WaitForSeconds(2f);

        if (_currentGift)
        {
            UtilizeGift(_currentGift);
            _currentGift = null;
        }

        _sendGiftRoutine = null;
    }

    private void UtilizeGift(Gift gift)
    {
        gift.DestroyGift();
        Debug.Log("Подарок утилизирован!");
        OnScoreAdded?.Invoke(gift.ColorIndex, Random.Range(_scoreRange.x, _scoreRange.y));
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.transform.parent?.parent?.TryGetComponent(out Gift gift) == true)
        {
            SendGift(gift);
        }
    }
}
