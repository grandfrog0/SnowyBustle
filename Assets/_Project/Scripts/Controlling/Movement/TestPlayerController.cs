using System.Linq;
using UnityEngine;

public class TestPlayerController : MonoBehaviour
{
    [SerializeField] private int _playerIndex = 0;
    [SerializeField] private Transform _model;
    [SerializeField] private float _maxAngleDelta = 30f;

    [SerializeField] private float _moveSpeed = 5f;

    [SerializeField] private Transform _handsPivot;

    private IPlayerInput _playerInput;

    private void Awake()
    {
        // Получаем ссылку на ввод игрока (передаем индекс игрока от 0 до 3)
        _playerInput = PlayerInput.GetByIndex(_playerIndex);
    }

    private void Update()
    {
        // Используем, только если ввод готов к использованию
        if (!_playerInput.IsReady)
        {
            return;
        }

        HandleMove();
        HandleHands();
    }

    private void HandleMove()
    {
        Vector3 direction = new Vector3(_playerInput.Move.x, 0f, _playerInput.Move.y);

        if (direction != Vector3.zero)
        {
            transform.Translate(direction * _moveSpeed * Time.deltaTime, Space.World);
        }
    }

    private void HandleHands()
    {
        Vector3 vector = Vector3.ClampMagnitude(_playerInput.Hands, 1f);

        if (vector.sqrMagnitude > 0.05f && _handsPivot != null)
        {
            float angle = Mathf.Atan2(vector.x, vector.y) * Mathf.Rad2Deg;
            _handsPivot.rotation = Quaternion.Euler(0f, angle, 0f);

            float modelAngle = Vector3.Angle(_handsPivot.forward, _model.forward);

            if (modelAngle > _maxAngleDelta)
            {
                _model.forward = Vector3.Slerp(_model.forward, Vector3.RotateTowards(_model.forward, _handsPivot.forward, (modelAngle - _maxAngleDelta) * Mathf.Deg2Rad, 100f), 100 * Time.deltaTime);
            }
        }
    }
}
