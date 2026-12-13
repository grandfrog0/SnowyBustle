using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class LobbyPlayersService : MonoBehaviour
{
    [SerializeField] private PlayerLobbyView _playerLobbyViewPrefab;
    [SerializeField] private List<Transform> _spawnPoints;
    [Inject] private PartyService _partyService;

    private readonly Dictionary<string, PlayerLobbyView> _playerViews = new();

    private void Start()
    {
        _partyService.OnPlayerConnected += OnPlayerLobbyConnected;
        _partyService.OnPlayerDisconnected += OnPlayerLobbyDisconnected;
    }

    private void OnDestroy()
    {
        _partyService.OnPlayerConnected -= OnPlayerLobbyConnected;
        _partyService.OnPlayerDisconnected -= OnPlayerLobbyDisconnected;
    }

    private void OnPlayerLobbyConnected(IPlayerInput playerInput)
    {
        if (_playerViews.Count >= _spawnPoints.Count || playerInput.Index >= _spawnPoints.Count)
        {
            Debug.LogError($"Не удалось добавить игрока: достигнуто максимальное количество ({_spawnPoints.Count})");
            _partyService.DisconnectPlayer(playerInput);
            return;
        }

        Transform spawnPoint = _spawnPoints[playerInput.Index];
        PlayerLobbyView view = Instantiate(_playerLobbyViewPrefab, spawnPoint.position, Quaternion.identity, spawnPoint);
        view.SetPlayer(playerInput);
        view.KickRequested += OnPlayerKickRequested;

        _playerViews[playerInput.Id] = view;
    }

    private void OnPlayerLobbyDisconnected(IPlayerInput playerInput)
    {
        if (!_playerViews.TryGetValue(playerInput.Id, out PlayerLobbyView view)) return;

        view.KickRequested -= OnPlayerKickRequested;
        _playerViews.Remove(playerInput.Id);
        Destroy(view.gameObject);
    }

    private void OnPlayerKickRequested(IPlayerInput playerInput)
    {
        _partyService.DisconnectPlayer(playerInput);
    }
}
