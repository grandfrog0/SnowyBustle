
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class SledController : MonoBehaviour
{
    [Header("Движение")]
    [SerializeField] private float _moveSpeed = 8f;

    [Header("Поворот")]
    [SerializeField] private float _turnSpeed = 100f;

    [Header("Занос")]
    [SerializeField] private float _driftStrength = 3f;
    [SerializeField] private float _driftThreshold = 0.6f;
    [SerializeField] private float _driftRecovery = 2f;

    [Header("Плавность")]
    [SerializeField] private float _turnSmooth = 5f;
    [SerializeField] private float _driftSmooth = 3f;

    private Rigidbody _rigidbody;
    private IPlayerInput _playerInput;
    private float _currentDrift;
    private float _currentSteering;
    private bool _canMove;

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();
        _rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
        _rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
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
            Vector3 velocity = _rigidbody.linearVelocity;
            _rigidbody.linearVelocity = new Vector3(0f, velocity.y, 0f);
        }
    }

    private void FixedUpdate()
    {
        if (_playerInput == null || !_playerInput.IsReady || !_canMove)
            return;

        float steering = Mathf.Clamp(_playerInput.Move.x, -1f, 1f);

        _currentSteering = Mathf.Lerp(_currentSteering, steering, _turnSmooth * Time.fixedDeltaTime);

        Quaternion rotation = _rigidbody.rotation * Quaternion.Euler(0f, _currentSteering * _turnSpeed * Time.fixedDeltaTime, 0f);
        _rigidbody.MoveRotation(rotation);

        float driftTarget = Mathf.Abs(_currentSteering) > _driftThreshold ? _currentSteering * _driftStrength : 0f;
        _currentDrift = Mathf.Lerp(_currentDrift, driftTarget, _driftSmooth * Time.fixedDeltaTime);

        Vector3 forwardVelocity = -transform.forward * _moveSpeed;
        Vector3 driftVelocity = transform.right * _currentDrift;
        Vector3 velocity = forwardVelocity + driftVelocity;

        _rigidbody.linearVelocity = new Vector3(velocity.x, _rigidbody.linearVelocity.y, velocity.z);
    }

    public void HitSnowdrift()
    {
        _moveSpeed *= 0.5f;
    }
}
