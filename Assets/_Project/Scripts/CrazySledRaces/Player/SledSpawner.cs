using System;
using System.Collections.Generic;
using Unity.VisualScripting.Dependencies.Sqlite;
using UnityEngine;
using UnityEngine.Rendering;

public class SledSpawner : MonoBehaviour
{
    [SerializeField] private PartyService _partyService;
    [SerializeField] private GameObject _sledPrefab;
    [SerializeField] private Transform[] _startPoints;

    private Dictionary<string, GameObject> _playerSleds = new Dictionary<string, GameObject>();

    private void Start()
    {
        _partyService.OnPlayerConnected += SpawnSled;
        _partyService.OnPlayerDisconnected -= RemoveSled;

        foreach(var playerData in PartyService.Players.Values)
        {
            SpawnSled(PlayerInput.FromData(playerData));
        }
    }
    private void OnDestroy()
    {
        if (_partyService != null)
        {
            _partyService.OnPlayerConnected -= SpawnSled;
            _partyService.OnPlayerDisconnected -= RemoveSled;
        }

    }
    private void SpawnSled(IPlayerInput playerInput)
    {
        if (_playerSleds.ContainsKey(playerInput.Id))
        {
            return;
        }

        int index = playerInput.Index;

        if(index < 0 || index >= _startPoints.Length)
        {
            return;
        }
        Transform startPoints = _startPoints[index];
        GameObject sled = Instantiate(_sledPrefab, startPoints.position, startPoints.rotation);

        _playerSleds.Add(playerInput.Id, sled);
    }

    private void RemoveSled(IPlayerInput playerInput)
    {
        if (!_playerSleds.ContainsKey(playerInput.Id))
        {
            return;
        }

        Destroy(_playerSleds[playerInput.Id]);
        _playerSleds.Remove(playerInput.Id);
    }
}
