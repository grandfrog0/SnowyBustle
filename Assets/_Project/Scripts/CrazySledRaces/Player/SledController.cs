using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class SledController : MonoBehaviour
{
    [Header("Движение")]
    [SerializeField] private float _moveSpeed = 8f;
    [SerializeField] private float _gravity = -20f;

    [Header("Поворот")]
    [SerializeField] private float _turnSpeed = 100f;

    [Header("Занос")]
    [SerializeField] private float _driftStrength = 3f;
    [SerializeField] private float _driftThreshold = 0.6f;
    [SerializeField] private float _driftRecovery = 2f;

    [Header("Плавность")]
    [SerializeField] private float _turnSmooth = 5f;
    [SerializeField] private float _driftSmooth = 3f;

    [Header("Столкновения")]
    [SerializeField] private float _collisionSlowdown = 0.5f;
    [SerializeField] private float _slowdownDuration = 2f;

    private CharacterController _characterController;
    private IPlayerInput _playerInput;

    private float _currentDrift;
    private float _currentSteering;
    private float _verticalVelocity;

    private float _baseMoveSpeed;
    private float _slowdownTimer;

    private float _boostTimer;
    private float _boostMultiplier = 1f;

    public static readonly System.Collections.Generic.List<SledController> All = new();

    private void OnEnable() => All.Add(this);
    private void OnDisable() => All.Remove(this);

    private bool _canMove;

    public IPlayerInput Player => _playerInput;
    public bool CanMove => _canMove;

    private void Awake()
    {
        _characterController = GetComponent<CharacterController>();
        _baseMoveSpeed = _moveSpeed;
    }

    public void SetPlayer(IPlayerInput player)
    {
        _playerInput = player;
    }

    public void SetMovementEnabled(bool enabled)
    {
        _canMove = enabled;

        if (!enabled)
        {
            _currentDrift = 0f;
            _currentSteering = 0f;
            _verticalVelocity = 0f;
        }
    }

    private void Update()
    {
        if (_slowdownTimer > 0f)
        {
            _slowdownTimer -= Time.deltaTime;

            if (_slowdownTimer <= 0f)
            {
                _moveSpeed = _baseMoveSpeed;
            }
        }

        if (_playerInput == null || !_playerInput.IsReady || !_canMove)
            return;

        float deltaTime = Time.deltaTime;

        // Ускорение от бустера
        float speed = _moveSpeed;

        if (_boostTimer > 0f)
        {
            _boostTimer -= deltaTime;
            speed *= _boostMultiplier;
        }

        float steering = Mathf.Clamp(_playerInput.Move.x, -1f, 1f);

        _currentSteering = Mathf.Lerp(_currentSteering, steering, 1f - Mathf.Exp(-_turnSmooth * deltaTime));

        transform.Rotate(0f, _currentSteering * _turnSpeed * deltaTime, 0f);

        float driftTarget = Mathf.Abs(_currentSteering) > _driftThreshold ? _currentSteering * _driftStrength : 0f;
        float driftSmooth = Mathf.Approximately(driftTarget, 0f) ? _driftRecovery : _driftSmooth;

        _currentDrift = Mathf.Lerp(_currentDrift, driftTarget, 1f - Mathf.Exp(-driftSmooth * deltaTime));

        Vector3 forwardMovement = transform.forward * speed;
        Vector3 driftMovement = transform.right * _currentDrift;
        Vector3 movement = forwardMovement + driftMovement;

        if (_characterController.isGrounded)
            _verticalVelocity = -2f;
        else
            _verticalVelocity += _gravity * deltaTime;

        movement.y = _verticalVelocity;

        _characterController.Move(movement * deltaTime);
    }

    public void HitSnowdrift()
    {
        _moveSpeed = _baseMoveSpeed * _collisionSlowdown;
        _slowdownTimer = _slowdownDuration;
    }

    public void ApplyBoost(float multiplier, float duration)
    {
        _boostMultiplier = multiplier;
        _boostTimer = duration;
    }
}