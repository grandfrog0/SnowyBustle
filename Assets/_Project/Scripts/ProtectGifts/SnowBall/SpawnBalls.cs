
using UnityEngine;

public class SpawnBalls : MonoBehaviour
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

        if (SnowballPool.Instance == null)
        {
            Debug.LogError("SnowballPool не найден в сцене!");
            return;
        }

        _currentBall = SnowballPool.Instance.Get(
            _ballPrefab,
            _spawnPoint.position,
            _spawnPoint.rotation
        );

        if (_currentBall == null)
            return;

        SnowBall snowBall = _currentBall.GetComponent<SnowBall>();

        if (snowBall != null)
            snowBall.SetOwner(_playerStats);

        // Прикрепляем снежок к руке
        _currentBall.transform.SetParent(_spawnPoint);

        Rigidbody rb = _currentBall.GetComponent<Rigidbody>();

        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }
    }

    // Освобождаем ссылку после броска
    public void ReleaseBall()
    {
        _currentBall = null;
    }

    // Возвращаем снежок в пул
    public void ClearBall()
    {
        if (_currentBall == null)
            return;

        if (SnowballPool.Instance != null)
        {
            SnowballPool.Instance.Return(_currentBall);
        }

        _currentBall = null;
    }
}
