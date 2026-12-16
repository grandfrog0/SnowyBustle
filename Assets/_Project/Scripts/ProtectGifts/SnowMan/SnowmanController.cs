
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
    [SerializeField] private float _stopDistance = 0.5f;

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
        _target = FindNearestPlayer();

        if (_target == null)
        {
            CancelShotWarning();
            return;
        }

        float distance = Vector3.Distance(
            transform.position, _target.position);

        if (distance > _stopDistance)
        {
            Vector3 direction =
                (_target.position - transform.position).normalized;

            transform.position += direction * _speed * Time.deltaTime;
        }

        if (distance <= _shootDistance)
        {
            PrepareShoot();
        }
        else
        {
            CancelShotWarning();
        }
    }

    private void Shoot()
    {
        if (Time.time < _nextShootTime)
            return;

        if (_snowBallPrefab == null || _shootPoint == null)
            return;

        Vector3 direction =
            (_target.position - _shootPoint.position).normalized;

        GameObject snowBall = Instantiate(
            _snowBallPrefab,
            _shootPoint.position,
            Quaternion.identity);
        CancelShotWarning();

        Rigidbody rb = snowBall.GetComponent<Rigidbody>();

        if (rb != null)
        {
            rb.AddForce(direction * _throwForce, ForceMode.Impulse);
        }

        _nextShootTime = Time.time + _shootCooldown;
    }

    public void Initialize(SnowmanConfig config)
    {
        _config = config;
        _hp = _config.HP;
        _speed = _config.Speed;

        _healthSlider = GetComponentInChildren<Slider>();

        _healthSlider.maxValue = _hp;
        _healthSlider.value = _hp;
    }

    private Transform FindNearestPlayer()
    {
        GameObject[] players =
            GameObject.FindGameObjectsWithTag("Player");

        Transform nearestPlayer = null;
        float minDistance = Mathf.Infinity;

        foreach (GameObject player in players)
        {
            PlayerStats stats = player.GetComponent<PlayerStats>();

            if (stats == null || stats.IsEliminated)
                continue;

            float distance = Vector3.Distance(
                transform.position, player.transform.position);

            if (distance < minDistance)
            {
                minDistance = distance;
                nearestPlayer = player.transform;
            }
        }

        return nearestPlayer;
    }

    public void TakeDamage(int damage, PlayerStats attacker)
    {
        _hp -= damage;
        _healthSlider.value = _hp;

        if (_hp <= 0)
        {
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

        PlayerStats playerStats =
            other.GetComponent<PlayerStats>();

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

            _fireWarning.SetActive(true);
        }

        _warningTimer -= Time.deltaTime;

        if (_warningTimer <= 0)
        {
            Shoot();
        }
    }

    private void CancelShotWarning()
    {
        _isPreparingShot = false;

        if (_fireWarning != null)
            _fireWarning.SetActive(false);
    }
}
