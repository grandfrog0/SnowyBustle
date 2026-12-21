using NUnit.Framework;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MinigamesSelectionController : MonoBehaviour
{
    [SerializeField] private PressableButton _previousButton;
    [SerializeField] private PressableButton _nextButton;
    [SerializeField] private PressableButton _selectButton;

    [SerializeField] private TMP_Text _menuMinigameText;
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private TMP_Text _descriptionText;
    [SerializeField] private Image _bannerImage;
    [SerializeField] private LeaderboardViewer _leaderboardViewer;

    [SerializeField] private List<MinigameInfo> _minigameInfos;

    public MinigameInfo Current { get; private set; }
    private int _selectedIndex;
    private MinigameInfo _current;

    public void Initialize(MinigameInfo startMinigame)
    {
        _selectedIndex = _minigameInfos.IndexOf(startMinigame);

        if (_selectedIndex == -1)
        {
            _selectedIndex = 0;
        }

        SetMinigame(_minigameInfos[_selectedIndex]);
        Select();
    }

    private void OnEnable()
    {
        _previousButton.AddListener(Previous);
        _nextButton.AddListener(Next);
        _selectButton.AddListener(Select);
    }

    private void OnDisable()
    {
        _previousButton.RemoveListener(Previous);
        _nextButton.RemoveListener(Next);
        _selectButton.RemoveListener(Select);
    }

    public void OpenCurrent()
    {
        SetMinigame(Current);
    }

    private void Previous()
    {
        _selectedIndex = (--_selectedIndex + _minigameInfos.Count) % _minigameInfos.Count;
        SetMinigame(_minigameInfos[_selectedIndex]);
    }

    private void Next()
    {
        _selectedIndex = ++_selectedIndex % _minigameInfos.Count;
        SetMinigame(_minigameInfos[_selectedIndex]);
    }

    private void Select()
    {
        Current = _current;

        // 1. Обновить кнопку в меню
        _menuMinigameText.text = _current.Name;
    }

    private void SetMinigame(MinigameInfo minigameInfo)
    {
        _current = minigameInfo;

        // 2. Обновить текст названия, описания и скриншот
        _titleText.text = minigameInfo.Name;
        _descriptionText.text = minigameInfo.Description;
        _bannerImage.sprite = minigameInfo.Banner;

        // 3. Обновить лидерборд
        _leaderboardViewer.SetMinigame(minigameInfo);
    }
}
