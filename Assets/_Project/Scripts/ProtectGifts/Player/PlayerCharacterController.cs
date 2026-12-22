
using UnityEngine;

public class PlayerCharacterController : MonoBehaviour
{
    [SerializeField] private PlayerView _playerView;
    [Header("Движение")]
    [SerializeField] private float _moveSpeed = 5f;

    private CharacterController _characterController;
    private Vector3 _direction;
    private IPlayerInput _playerInput;

    [Header("Поворот игрока")]
    [SerializeField] private Transform _model;
    [SerializeField] private float _rotationSpeed = 10f;

    [Header("Рука")]
    [SerializeField] private NoodleArm _rightArm;
    [SerializeField] private Transform _armTarget;
    [SerializeField] private float _pullbackDistance = 0.5f;
    [SerializeField] private float _armMoveSpeed = 8f;

    [Header("Снежок")]
    [SerializeField] private SpawnBalls _spawnBall;
    [SerializeField] private ThrowBall _throwBall;

    [Header("Выбывание")]
    [SerializeField] private GameObject _eliminatedCanvas;

    private PlayerStats _playerStats;
    private bool _isEliminated;
    private bool _isCharging;

    private Vector3 _restArmPosition;

    public string PlayerName => _playerInput != null ? _playerInput.Name : "";


    private void Awake()
    {
        _characterController = GetComponent<CharacterController>();

        if (_characterController == null)
        {
            Debug.LogError("CharacterController не найден!");
            enabled = false;
            return;
        }

        _playerStats = GetComponent<PlayerStats>();

        if (_playerStats != null)
        {
            _playerStats.OnPlayerEliminated += HandleElimination;
        }
        _restArmPosition = _armTarget.localPosition;

        _rightArm.SetTarget(_armTarget);

        _eliminatedCanvas.SetActive(false);
    }
    public void SetPlayer(IPlayerInput playerInput)
    {
        _playerInput = playerInput;
    }

    private void Update()
    {
        if (_isEliminated)
            return;

        if (_playerInput == null)
            return;

        if (!_playerInput.IsReady)
            return;

        HandleMove();
        HandleAim();
    }

    // Движение игрока через CharacterController
    private void HandleMove()
    {
        _direction = new Vector3(_playerInput.Move.x, 0f, _playerInput.Move.y );
        if (_direction.sqrMagnitude > 1f)
        {
            _direction.Normalize();
        }

        _characterController.Move(_direction * _moveSpeed * Time.deltaTime
        );
        _playerView.Animator.SetBool("IsRunning", _direction != Vector3.zero);
    }

    // Поворот и управление рукой
    private void HandleAim()
    {
        Vector2 input = _playerInput.Hands;

        Vector3 direction = new Vector3(input.x, 0f, input.y);

        bool isInputActive = direction.sqrMagnitude > 0.05f;

        if (isInputActive)
        {
            direction.Normalize();

            Quaternion targetRotation = Quaternion.LookRotation(direction);

            _model.rotation = Quaternion.Slerp(_model.rotation, targetRotation, _rotationSpeed * Time.deltaTime);

            float power = Mathf.Clamp01(input.magnitude);

            Vector3 targetPosition =_restArmPosition + Vector3.back * (_pullbackDistance * power);

            _armTarget.localPosition = Vector3.Lerp(_armTarget.localPosition, targetPosition, _armMoveSpeed * Time.deltaTime );

            if (!_isCharging)
            {
                _isCharging = true;
                _spawnBall.Spawn();
            }
        }
        else
        {
            if (_isCharging)
            {
                _isCharging = false;

                GameObject ball = _spawnBall.CurrentBall;

                if (ball != null)
                {
                    Vector3 throwDirection = _model.forward;

                    _throwBall.Throw(ball, throwDirection);

                    _spawnBall.ReleaseBall();
                }
            }
            _armTarget.localPosition = Vector3.Lerp(_armTarget.localPosition, _restArmPosition, _armMoveSpeed * Time.deltaTime);
        }
    }

    // Обработка выбывания игрока
    private void HandleElimination()
    {
        _isEliminated = true;
        _isCharging = false;
        _direction = Vector3.zero;
        _playerView.Animator.SetBool("IsRunning", false);

        _armTarget.localPosition = _restArmPosition;

        _spawnBall.ClearBall();

        _eliminatedCanvas.SetActive(true);
    }


    private void OnDestroy()
    {
        if (_playerStats != null)
        {
            _playerStats.OnPlayerEliminated -= HandleElimination;
        }
    }
}
