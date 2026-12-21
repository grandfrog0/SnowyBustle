using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Zenject;

public class GiftPlayerSpawner : MonoBehaviour
{
    public static event Action OnGameStart;

    [Inject] private PartyService _partyService;
    [Inject] private MinigameDataContainer _minigameDataContainer;

    [SerializeField] private GiftPlayerController _playerPrefab;
    [SerializeField] private Transform[] _spawnPoints;

    [SerializeField] private TMP_Text _countdownText;
    [SerializeField] private float _countdownDuration = 1f;
    [SerializeField] private Conveyer _conveyer;

    private HashSet<GiftPlayerController> _players = new();

    private void Start()
    {
        _partyService.OnPlayerDisconnected += RemovePlayer;
        GiftScoreCounter.OnScoreChanged += OnScoreChanged;

        foreach (var playerInput in _minigameDataContainer.PlayerInputs)
        {
            Spawn(playerInput);
        }
        _conveyer.MaxGiftIndex = _minigameDataContainer.PlayerInputs.Count - 1;

        StartCoroutine(StartCountdown());
    }

    private void OnScoreChanged(int index, float score)
    {
        GiftPlayerController player = _players.FirstOrDefault(x => x.PlayerInput.Index == index);

        if (player == null)
        {
            return;
        }

        player.Score = score;
    }

    private void OnDestroy()
    {
        _partyService.OnPlayerDisconnected -= RemovePlayer;
        GiftScoreCounter.OnScoreChanged -= OnScoreChanged;
    }

    private void Spawn(IPlayerInput playerInput)
    {
        if (_players.Any(x => x.PlayerInput == playerInput))
            return;

        int index = playerInput.Index;

        if (index < 0 || index >= _spawnPoints.Length)
            return;

        Transform startPoint = _spawnPoints[index];

        GiftPlayerController player = Instantiate(_playerPrefab, startPoint.position, Quaternion.identity);
        player.Initialize(playerInput);
        player.enabled = false;

        _players.Add(player);
    }

    private IEnumerator StartCountdown()
    {
        if (_countdownText != null)
        {
            _countdownText.gameObject.SetActive(true);

            for (int i = 3; i > 0; i--)
            {
                _countdownText.text = i.ToString();
                yield return new WaitForSeconds(_countdownDuration);
            }

            _countdownText.text = "СТАРТ!";
        }

        foreach (GiftPlayerController player in _players)
        {
            if (player != null)
            {
                player.enabled = true;
            }
        }

        yield return new WaitForSeconds(1f);

        if (_countdownText != null)
        {
            _countdownText.text = "";
            _countdownText.gameObject.SetActive(false);
        }

        OnGameStart?.Invoke();
    }

    private void RemovePlayer(IPlayerInput playerInput)
    {
        GiftPlayerController player = _players.FirstOrDefault(x => x.PlayerInput.Id == playerInput.Id);

        if (player == null)
            return;

        Destroy(player.gameObject);
        _players.Remove(player);

        //_minigameDataContainer.PlayerInputs.Remove(playerInput);
    }
}
