
using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class SpawnPlayersTest : MonoBehaviour
{
    [Inject] private PartyService _partyService;
    [Inject] private MinigameDataContainer _minigameDataContainer;

    [Header("Настройки игроков")]
    [SerializeField] private GameObject _playerPrefab;
    [SerializeField] private Transform[] _startPoints;

    private readonly Dictionary<string, GameObject> _players =
        new Dictionary<string, GameObject>();

    private void Start()
    {
        if (_minigameDataContainer == null)
        {
            Debug.LogError("MinigameDataContainer не найден!");
            return;
        }

        if (_minigameDataContainer.PlayerInputs == null)
        {
            Debug.LogError("PlayerInputs не найден!");
            return;
        }

        if (_playerPrefab == null)
        {
            Debug.LogError("Player Prefab не назначен!");
            return;
        }

        if (_startPoints == null || _startPoints.Length == 0)
        {
            Debug.LogError("Start Points не назначены!");
            return;
        }

        _partyService.OnPlayerDisconnected += RemovePlayer;

        Debug.Log(_minigameDataContainer.PlayerInputs.Count);

        foreach (IPlayerInput playerInput in _minigameDataContainer.PlayerInputs)
        {
            SpawnPlayer(playerInput);
        }
    }

    private void OnDestroy()
    {
        if (_partyService != null)
        {
            _partyService.OnPlayerDisconnected -= RemovePlayer;
        }
    }

    private void SpawnPlayer(IPlayerInput playerInput)
    {
        if (playerInput == null)
        {
            Debug.LogError("PlayerInput равен null!");
            return;
        }

        if (_players.ContainsKey(playerInput.Id))
            return;

        int index = playerInput.Index;

        if (index < 0 || index >= _startPoints.Length)
        {
            Debug.LogError("Неправильный индекс точки появления: " + index);
            return;
        }

        if (_startPoints[index] == null)
        {
            Debug.LogError("Точка появления не назначена!");
            return;
        }

        GameObject player = Instantiate(
            _playerPrefab,
            _startPoints[index].position,
            Quaternion.identity
        );

        PlayerCharacterController controller =
            player.GetComponent<PlayerCharacterController>();

        PlayerStats stats = player.GetComponent<PlayerStats>();

        PlayerView playerView =
            player.GetComponentInChildren<PlayerView>(true);

        if (controller == null || stats == null)
        {
            Debug.LogError("PlayerCharacterController или PlayerStats не найден!");
            Destroy(player);
            return;
        }

        if (playerView == null)
        {
            Debug.LogError("PlayerView не найден!");
            Destroy(player);
            return;
        }

        playerView.SetIndex(playerInput.Index);
        playerView.SetName(playerInput.Name);

        // Передаем управление новому контроллеру
        controller.SetPlayer(playerInput);

        _players.Add(playerInput.Id, player);
    }

    private void RemovePlayer(IPlayerInput playerInput)
    {
        if (playerInput == null)
            return;

        if (!_players.TryGetValue(playerInput.Id, out GameObject player))
            return;

        Destroy(player);

        _players.Remove(playerInput.Id);

        _minigameDataContainer.PlayerInputs.Remove(playerInput);

        Debug.Log($"Игрок отключился: {playerInput.Name}");
    }
}
