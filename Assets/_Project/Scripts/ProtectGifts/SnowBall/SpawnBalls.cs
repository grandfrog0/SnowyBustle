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

        _currentBall = Instantiate(_ballPrefab, _spawnPoint.position, _spawnPoint.rotation);
        SnowBall snowBall = _currentBall.GetComponent<SnowBall>();
        snowBall.SetOwner(_playerStats);


        _currentBall.transform.SetParent(_spawnPoint);

        Rigidbody rb = _currentBall.GetComponent<Rigidbody>();
        rb.isKinematic = true;
    }

    public void ClearBall()
    {
        _currentBall = null;
    }
}