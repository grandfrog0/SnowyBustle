using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using Zenject;

public class LeaderboardViewer : MonoBehaviour
{
    [SerializeField] private PlayerRatingView _playerRatingViewPrefab;
    [SerializeField] private RectTransform _playerRatingViewsParent;
    [SerializeField] private TMP_Text _title;

    [SerializeField] private RatingViewConfig _goldenRatingConfig;
    [SerializeField] private RatingViewConfig _silverRatingConfig;
    [SerializeField] private RatingViewConfig _bronzeRatingConfig;
    [SerializeField] private RatingViewConfig _defaultRatingConfig;

    private List<PlayerRatingView> _playerRatingViews = new();

    [Inject] private LeaderboardContainer _leaderboardContainer;

    public void SetMinigame(MinigameInfo minigameInfo)
    {
        // пересоздать все под мини-игру
        Clear();

        _title.text = $"{minigameInfo.Name}";

        MinigameStatDto minigameStat = _leaderboardContainer.LeaderboardDto.MinigameStats.FirstOrDefault(x => x.Id == minigameInfo.Id);

        if (minigameStat == null)
        {
            return;
        }

        int i = 0;
        foreach (PlayerRating playerRating in minigameStat.PlayerRatings)
        {
            PlayerRatingView view = Instantiate(_playerRatingViewPrefab, _playerRatingViewsParent);
            view.Initialize(GetRatingViewConfig(i), i, playerRating.Name, playerRating.Score);
            _playerRatingViews.Add(view);

            i++;
        }
    }

    private RatingViewConfig GetRatingViewConfig(int index)
    {
        return index switch
        {
            0 => _goldenRatingConfig,
            1 => _silverRatingConfig,
            2 => _bronzeRatingConfig,
            _ => _defaultRatingConfig
        };
    }

    private void Clear()
    {
        foreach (PlayerRatingView view in _playerRatingViews)
        {
            Destroy(view.gameObject);
        }
        _playerRatingViews.Clear();
    }
}