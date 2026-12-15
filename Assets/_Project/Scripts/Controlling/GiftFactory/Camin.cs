using System.Collections;
using Unity.VisualScripting;
using UnityEngine;

public class Camin : MonoBehaviour
{
    [SerializeField] private Animator _animator;
    [SerializeField] private Transform _giftHandler;
    [SerializeField] private GiftShape _giftShape;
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
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.transform.parent?.parent?.TryGetComponent(out Gift gift) == true)
        {
            SendGift(gift);
        }
    }
}
