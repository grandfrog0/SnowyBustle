using UnityEngine;
using Zenject;

public class GameInstaller : MonoInstaller
{
    public override void InstallBindings()
    {
        Container.Bind<PartyService>()
            .FromNewComponentOnNewGameObject()
            .AsSingle()
            .NonLazy();


        Container.Bind<LeaderboardContainer>()
            .FromNewComponentOnNewGameObject()
            .AsSingle()
            .NonLazy();


        Container.Bind<MinigameDataContainer>()
            .FromNewComponentOnNewGameObject()
            .AsSingle()
            .NonLazy();
    }
}
