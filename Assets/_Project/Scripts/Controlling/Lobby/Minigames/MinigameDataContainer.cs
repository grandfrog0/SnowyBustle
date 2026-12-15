using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Zenject;

public class MinigameDataContainer : MonoBehaviour
{
    [Inject] private LeaderboardContainer _leaderboardContainer;

    public MinigameInfo Info { get; private set; }
    public MinigameStatDto Stat { get; private set; }
    public List<IPlayerInput> PlayerInputs { get; private set; }

    public void SetMinigame(MinigameInfo info, List<IPlayerInput> playerInputs)
    {
        Info = info;

        MinigameStatDto minigameStatDto = _leaderboardContainer.LeaderboardDto.MinigameStats.FirstOrDefault(x => x.Id == info.Id);

        if (minigameStatDto == null)
        {
            minigameStatDto = new()
            {
                Id = info.Id
            };
            _leaderboardContainer.LeaderboardDto.MinigameStats.Add(minigameStatDto);
        }

        Stat = minigameStatDto;

        PlayerInputs = playerInputs;

        SceneManager.LoadScene(info.SceneBuildIndex);
    }
}
