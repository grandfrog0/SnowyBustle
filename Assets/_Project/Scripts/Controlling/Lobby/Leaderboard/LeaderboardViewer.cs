using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class LeaderboardViewer : MonoBehaviour
{
    [SerializeField] private LeaderboardDto _leaderboardDto;

    [SerializeField] private PlayerRatingView _playerRatingViewPrefab;
    [SerializeField] private RectTransform _playerRatingViewsParent;

    [SerializeField] private RatingViewConfig _goldenRatingConfig;
    [SerializeField] private RatingViewConfig _silverRatingConfig;
    [SerializeField] private RatingViewConfig _bronzeRatingConfig;
    [SerializeField] private RatingViewConfig _defaultRatingConfig;

    private List<PlayerRatingView> _playerRatingViews = new();

    public void SetMinigame(MinigameInfo minigameInfo)
    {
        // пересоздать все под мини-игру
        Clear();

        MinigameStatDto minigameStat = _leaderboardDto.MinigameStats.FirstOrDefault(x => x.Id == minigameInfo.Id);

        int i = 0;
        foreach (PlayerRating playerRating in minigameStat.PlayerRatings)
        {
            PlayerRatingView view = Instantiate(_playerRatingViewPrefab, _playerRatingViewsParent);
            view.Initialize(GetRatingViewConfig(i), playerRating.Name, playerRating.Score);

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