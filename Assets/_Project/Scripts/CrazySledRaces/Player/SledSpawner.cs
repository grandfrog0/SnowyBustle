
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Zenject;

public class SledSpawner : MonoBehaviour
{
    [Inject] private PartyService _partyService;
    [Inject] private MinigameDataContainer _minigameDataContainer;

    [Header("Настройки саней")]
    [SerializeField] private GameObject _sledPrefab;
    [SerializeField] private Transform[] _startPoints;

    [Header("Обратный отсчёт")]
    [SerializeField] private TMP_Text _countdownText;
    [SerializeField] private float _countdownDuration = 1f;

    private Dictionary<string, GameObject> _playerSleds = new Dictionary<string, GameObject>();

    private void Start()
    {
        if (_minigameDataContainer == null || _minigameDataContainer.PlayerInputs == null)
        {
            Debug.LogError("MinigameDataContainer или PlayerInputs не найдены!");
            return;
        }

        _partyService.OnPlayerDisconnected += RemoveSled;

        foreach (var playerInput in _minigameDataContainer.PlayerInputs)
        {
            SpawnSled(playerInput);
        }

        StartCoroutine(StartCountdown());
    }

    private void OnDestroy()
    {
        if (_partyService != null)
        {
            _partyService.OnPlayerDisconnected -= RemoveSled;
        }
    }

    private void SpawnSled(IPlayerInput playerInput)
    {
        if (_playerSleds.ContainsKey(playerInput.Id))
            return;

        int index = playerInput.Index;

        if (index < 0 || index >= _startPoints.Length)
            return;

        Transform startPoint = _startPoints[index];

        GameObject sled = Instantiate(_sledPrefab, startPoint.position, Quaternion.Euler(0f, 140f, 0f));

        SledController controller = sled.GetComponent<SledController>();

        if (controller == null)
        {
            Debug.LogError("На префабе саней отсутствует SledController!");
            Destroy(sled);
            return;
        }

        controller.SetPlayer(playerInput);
        SledMarker marker = sled.GetComponent<SledMarker>();

        if (marker != null)
        {
            marker.SetIndex(playerInput.Index);
            marker.SetName(string.IsNullOrWhiteSpace(playerInput.Name)
                ? "Игрок " + (playerInput.Index + 1)
                : playerInput.Name);
        }
        controller.SetMovementEnabled(false);

        _playerSleds.Add(playerInput.Id, sled);

        if (playerInput.Index == 0)
        {
            SledCameraController cameraController = Camera.main != null ? Camera.main.GetComponent<SledCameraController>() : null;

            if (cameraController != null)
            {
                cameraController.SetTarget(sled.transform);
            }
        }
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

        foreach (GameObject sled in _playerSleds.Values)
        {
            if (sled != null)
            {
                SledController controller = sled.GetComponent<SledController>();

                if (controller != null)
                {
                    controller.SetMovementEnabled(true);
                }
            }
        }

        yield return new WaitForSeconds(1f);

        if (_countdownText != null)
        {
            _countdownText.text = "";
            _countdownText.gameObject.SetActive(false);
        }
    }

    private void RemoveSled(IPlayerInput playerInput)
    {
        if (!_playerSleds.ContainsKey(playerInput.Id))
            return;

        Destroy(_playerSleds[playerInput.Id]);
        _playerSleds.Remove(playerInput.Id);

        _minigameDataContainer.PlayerInputs.Remove(playerInput);
    }
}
