
using UnityEngine;

public class SnowmanSnowBall : MonoBehaviour
{
    [SerializeField] private int _damage = 1;
    [SerializeField] private float _lifeTime = 5f;

    private float _timer;

    private void OnEnable()
    {
        _timer = _lifeTime;
    }

    private void Update()
    {
        _timer -= Time.deltaTime;

        if (_timer <= 0f)
        {
            ReturnToPool();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!collision.gameObject.CompareTag("Player"))
            return;

        PlayerStats playerStats =
            collision.gameObject.GetComponentInParent<PlayerStats>();

        if (playerStats != null)
        {
            playerStats.LoseLife();
        }

        ReturnToPool();
    }

    private void ReturnToPool()
    {
        if (SnowballPool.Instance != null)
            SnowballPool.Instance.Return(gameObject);
    }
}
