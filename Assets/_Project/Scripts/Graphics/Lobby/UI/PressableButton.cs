using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class PressableButton : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private Vector2 _iconStart;
    [SerializeField] private Vector2 _iconPressedOffset;
    [SerializeField] private Vector2 _pressedSize;
    [SerializeField] private Vector2 _unpressedSize;

    [Header("Misc")]
    [SerializeField] private Button _button;
    [SerializeField] private Image _backgroundImage;
    [SerializeField] private RectTransform _iconRect;

    [SerializeField] private Sprite _unpressedSprite;
    [SerializeField] private Sprite _pressedSprite;

    private void OnValidate()
    {
        _backgroundImage.sprite = _unpressedSprite;
        _backgroundImage.rectTransform.sizeDelta = _unpressedSize;
        _iconRect.anchoredPosition = _iconStart;
    }

    private void Start()
    {
        OnUnpress();
    }

    public void OnUnpress()
    {
        _backgroundImage.sprite = _unpressedSprite;
        _backgroundImage.rectTransform.sizeDelta = _unpressedSize;
        _iconRect.anchoredPosition = _iconStart;
    }

    public void OnPress()
    {
        _backgroundImage.sprite = _pressedSprite;
        _backgroundImage.rectTransform.sizeDelta = _pressedSize;
        _iconRect.anchoredPosition = _iconPressedOffset;
    }

    public void AddListener(UnityAction action)
    {
        _button.onClick.AddListener(action);
    }

    public void RemoveListener(UnityAction action)
    {
        _button.onClick.RemoveListener(action);
    }
}
