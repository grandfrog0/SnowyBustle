using UnityEngine;

public abstract class PlayerObject : MonoBehaviour
{
    [SerializeField] protected int _playerIndex = 0;
    [SerializeField] protected PlayerView _playerView;
    protected IPlayerInput _playerInput;
    private bool _isReady = false;

    protected virtual void Awake()
    {
        _isReady = false;

        // Получаем ссылку на ввод игрока (передаем индекс игрока от 0 до 3)
        if (_playerInput != null)
        {
            _playerInput = PlayerInput.GetByIndex(_playerIndex);
        }
    }

    protected virtual void Start()
    {
        _playerView.SetIndex(_playerIndex);
    }

    private void Update()
    {
        // Используем, только если ввод готов к использованию
        if (!_playerInput.IsReady)
        {
            return;
        }

        if (!_isReady)
        {
            _playerView.SetName(_playerInput.Name);
            _isReady = true;
        }

        HandleUpdate();
    }

    /// <summary>
    /// Работает только когда игрок готов
    /// </summary>
    protected virtual void HandleUpdate()
    {

    }
}