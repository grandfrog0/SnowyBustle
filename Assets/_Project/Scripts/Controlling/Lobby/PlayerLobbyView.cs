using System;
using TMPro;
using UnityEngine;

public class PlayerLobbyView : MonoBehaviour
{
    public event Action<IPlayerInput> KickRequested;

    [SerializeField] private PlayerView _playerView;
    [SerializeField] private TMP_Text _nameText;
    [SerializeField] private PressableButton _kickButton;
    [SerializeField] private Canvas _localCanvas;

    public IPlayerInput PlayerInput => _playerInput;
    private IPlayerInput _playerInput;

    private void OnEnable()
    {
        _kickButton.AddListener(OnKickClicked);
        _localCanvas.worldCamera = Camera.main;
    }

    private void OnDisable()
    {
        _kickButton.RemoveListener(OnKickClicked);
    }

    public void SetPlayer(IPlayerInput player)
    {
        _playerInput = player;

        _playerView.SetName(player.Name);
        _playerView.SetIndex(player.Index);

        _nameText.text = player.Name;
    }

    private void OnKickClicked()
    {
        KickRequested?.Invoke(_playerInput);
    }
}
