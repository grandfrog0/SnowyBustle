
using UnityEngine;

public class SpawnBall : MonoBehaviour
{
    [SerializeField] private GameObject _ballPrefab;
    [SerializeField] private Transform _spawnPoint;
    [SerializeField] private PlayerStats _playerStats;

    private GameObject _currentBall;

    public GameObject CurrentBall => _currentBall;

    public void Spawn()
    {
        if (_currentBall != null)
            return;

        _currentBall = Instantiate(
            _ballPrefab,
            _spawnPoint.position,
            _spawnPoint.rotation
        );

        // Назначаем владельца снежка
        SnowBall snowBall = _currentBall.GetComponent<SnowBall>();
        snowBall.SetOwner(_playerStats);

        // Отсоединяем столкновения со своим игроком
        Collider ballCollider = _currentBall.GetComponent<Collider>();

        Collider[] playerColliders = GetComponentsInChildren<Collider>();

        if (ballCollider != null)
        {
            foreach (Collider playerCollider in playerColliders)
            {
                if (playerCollider != ballCollider)
                {
                    Physics.IgnoreCollision(
                        ballCollider,
                        playerCollider
                    );
                }
            }
        }

        // Прикрепляем снежок к точке появления
        _currentBall.transform.SetParent(_spawnPoint);

        Rigidbody rb = _currentBall.GetComponent<Rigidbody>();
        rb.isKinematic = true;
    }

    // Освобождаем ссылку, не уничтожая снежок
    public void ReleaseBall()
    {
        _currentBall = null;
    }

    // Уничтожаем снежок
    public void ClearBall()
    {
        if (_currentBall != null)
        {
            Destroy(_currentBall);
            _currentBall = null;
        }
    }
}
