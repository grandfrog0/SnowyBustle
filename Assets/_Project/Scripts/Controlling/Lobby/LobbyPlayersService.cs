using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using Zenject;

public class LobbyPlayersService : MonoBehaviour
{
    [SerializeField] private PlayerLobbyView _playerLobbyViewPrefab;
    [SerializeField] private List<Transform> _spawnPoints;
    [SerializeField] private TMP_Text _buttonStartText;
    [SerializeField] private MinigamesSelectionController _minigamesSelectionController;
    [Inject] private PartyService _partyService;
    [Inject] private MinigameDataContainer _minigameDataContainer;

    private readonly Dictionary<string, PlayerLobbyView> _playerViews = new();

    private void Start()
    {
        foreach (var p in PartyService.Players)
        {
            OnPlayerLobbyConnected(PlayerInput.FromData(p.Value));
        }

        _partyService.OnPlayerConnected += OnPlayerLobbyConnected;
        _partyService.OnPlayerDisconnected += OnPlayerLobbyDisconnected;

        _buttonStartText.text = _playerViews.Count < 2 || _playerViews.Count > 4 ? "Минимум 2 игрока" : "Играть";
        _minigamesSelectionController.Initialize(_minigameDataContainer.Info);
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

        _buttonStartText.text = _playerViews.Count < 2 || _playerViews.Count > 4 ? "Минимум 2 игрока" : "Играть";
    }

    private void OnPlayerLobbyDisconnected(IPlayerInput playerInput)
    {
        if (!_playerViews.TryGetValue(playerInput.Id, out PlayerLobbyView view)) return;

        view.KickRequested -= OnPlayerKickRequested;
        _playerViews.Remove(playerInput.Id);
        Destroy(view.gameObject);

        _buttonStartText.text = _playerViews.Count < 2 || _playerViews.Count > 4 ? "Минимум 2 игрока" : "Играть";
    }

    private void OnPlayerKickRequested(IPlayerInput playerInput)
    {
        _partyService.DisconnectPlayer(playerInput);
    }

    public void TryStart()
    {
        _buttonStartText.text = _playerViews.Count < 2 || _playerViews.Count > 4 ? "Минимум 2 игрока" : "Играть";

        if (_playerViews.Count >= 2 && _playerViews.Count <= 4)
        {
            _minigameDataContainer.SetMinigame(_minigamesSelectionController.Current, _playerViews.Select(x => x.Value.PlayerInput).ToList());
        }
    }
}
