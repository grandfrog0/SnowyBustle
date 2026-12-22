
using UnityEngine;
using UnityEngine.UI;

public class SnowmanController : MonoBehaviour
{
    private SnowmanConfig _config;
    private int _hp;
    private float _speed;
    private Transform _target;
    private Slider _healthSlider;
    private bool _hasHitPlayer;

    [Header("Движение")]
    [SerializeField] private float _stopDistance = 1.5f;

    [Header("Поиск игрока")]
    [SerializeField] private float _targetUpdateInterval = 0.25f;

    private float _targetUpdateTimer;

    [Header("Стрельба")]
    [SerializeField] private GameObject _snowBallPrefab;
    [SerializeField] private Transform _shootPoint;
    [SerializeField] private float _shootDistance = 8f;
    [SerializeField] private float _shootCooldown = 2f;
    [SerializeField] private float _throwForce = 10f;
    [SerializeField] private GameObject _fireWarning;
    [SerializeField] private float _warningTime = 1.5f;

    private bool _isPreparingShot;
    private float _warningTimer;
    private float _nextShootTime;

    private void Update()
    {
        _targetUpdateTimer -= Time.deltaTime;

        if (_targetUpdateTimer <= 0f)
        {
            _target = FindNearestPlayer();
            _targetUpdateTimer = _targetUpdateInterval;
        }

        if (_target == null)
        {
            CancelShotWarning();
            return;
        }

        Vector3 offset = _target.position - transform.position;

        // Не учитываем высоту при движении
        offset.y = 0f;

        float distance = offset.magnitude;

        // Движение к игроку с ограничением расстояния
        if (distance > _stopDistance)
        {
            Vector3 direction = offset.normalized;

            float moveDistance = Mathf.Min(
                _speed * Time.deltaTime,
                distance - _stopDistance
            );

            transform.position += direction * moveDistance;
        }

        // Проверяем расстояние до игрока для стрельбы
        if (distance <= _shootDistance)
        {
            PrepareShoot();
        }
        else
        {
            CancelShotWarning();
        }
    }

    private Transform FindNearestPlayer()
    {
        Transform nearestPlayer = null;
        float minDistanceSqr = Mathf.Infinity;

        var players = PlayerStats.Players;

        foreach (PlayerStats player in players)
        {
            if (player == null || player.IsEliminated)
                continue;

            float distanceSqr =
                (transform.position - player.transform.position).sqrMagnitude;

            if (distanceSqr < minDistanceSqr)
            {
                minDistanceSqr = distanceSqr;
                nearestPlayer = player.transform;
            }
        }

        return nearestPlayer;
    }

    public void Initialize(SnowmanConfig config)
    {
        _config = config;
        _hp = _config.HP;
        _speed = _config.Speed;

        _healthSlider = GetComponentInChildren<Slider>();

        if (_healthSlider != null)
        {
            _healthSlider.maxValue = _hp;
            _healthSlider.value = _hp;
        }
    }

    public void TakeDamage(int damage, PlayerStats attacker)
    {
        _hp -= damage;

        if (_healthSlider != null)
            _healthSlider.value = _hp;

        if (_hp <= 0)
        {
            if (attacker != null)
                attacker.AddScore(_config.Score);

            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        if (_hasHitPlayer)
            return;

        _hasHitPlayer = true;

        PlayerStats playerStats = other.GetComponent<PlayerStats>();

        if (playerStats != null)
        {
            playerStats.LoseLife();
        }
    }

    private void PrepareShoot()
    {
        if (!_isPreparingShot)
        {
            if (Time.time < _nextShootTime)
                return;

            _isPreparingShot = true;
            _warningTimer = _warningTime;

            if (_fireWarning != null)
                _fireWarning.SetActive(true);
        }

        _warningTimer -= Time.deltaTime;

        if (_warningTimer <= 0f)
        {
            Shoot();
        }
    }

    private void Shoot()
    {
        if (Time.time < _nextShootTime)
            return;

        if (_target == null || _snowBallPrefab == null || _shootPoint == null)
            return;

        if (SnowballPool.Instance == null)
        {
            Debug.LogError("SnowballPool не найден!");
            return;
        }

        Vector3 direction =
            (_target.position - _shootPoint.position).normalized;

        GameObject snowBall = SnowballPool.Instance.Get(
            _snowBallPrefab,
            _shootPoint.position,
            Quaternion.identity
        );

        if (snowBall == null)
            return;

        Rigidbody rb = snowBall.GetComponent<Rigidbody>();

        if (rb != null)
        {
            rb.isKinematic = false;
            rb.useGravity = true;

            rb.AddForce(
                direction * _throwForce,
                ForceMode.Impulse
            );
        }

        _nextShootTime = Time.time + _shootCooldown;

        CancelShotWarning();
    }

    private void CancelShotWarning()
    {
        _isPreparingShot = false;

        if (_fireWarning != null)
            _fireWarning.SetActive(false);
    }
}
