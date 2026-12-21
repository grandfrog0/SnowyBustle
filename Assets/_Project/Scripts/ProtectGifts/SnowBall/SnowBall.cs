
using UnityEngine;

public class SnowBall : MonoBehaviour
{
    [SerializeField] private int _damage = 1;
    [SerializeField] private float _lifeTime = 5f;

    private PlayerStats _owner;
    private float _timer;

    private void OnEnable()
    {
        _timer = _lifeTime;
        _owner = null;
    }

    private void Update()
    {
        _timer -= Time.deltaTime;

        if (_timer <= 0f)
        {
            ReturnToPool();
        }
    }

    public void SetOwner(PlayerStats owner)
    {
        _owner = owner;
    }

    private void OnCollisionEnter(Collision collision)
    {
        PlayerStats hitPlayer = collision.gameObject.GetComponentInParent<PlayerStats>();

        // Не попадаем в своего игрока
        if (hitPlayer != null && hitPlayer == _owner)
            return;

        SnowmanController snowman = collision.gameObject.GetComponentInParent<SnowmanController>();

        if (snowman != null)
        {
            snowman.TakeDamage(_damage, _owner);
        }

        ReturnToPool();
    }

    private void ReturnToPool()
    {
        if (SnowballPool.Instance != null)
        {
            SnowballPool.Instance.Return(gameObject);
        }
            
    }
}
