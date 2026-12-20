
using UnityEngine;

public class SnowBall : MonoBehaviour
{
    [SerializeField] private int _damage = 1;
    [SerializeField] private float _lifeTime = 5f;

    private PlayerStats _owner;

    private void Start()
    {
        Destroy(gameObject, _lifeTime);
    }

    public void SetOwner(PlayerStats owner)
    {
        _owner = owner;
    }

    private void OnCollisionEnter(Collision collision)
    {
        Debug.Log("Снежок столкнулся с: " + collision.gameObject.name);

        // Не уничтожаем снежок при столкновении со своим игроком
        PlayerStats hitPlayer =
            collision.gameObject.GetComponentInParent<PlayerStats>();

        if (hitPlayer != null && hitPlayer == _owner)
            return;

        // Проверяем попадание в снеговика
        SnowmanController snowman =
            collision.gameObject.GetComponentInParent<SnowmanController>();

        if (snowman != null)
        {
            snowman.TakeDamage(_damage, _owner);
        }

        Destroy(gameObject);
    }
}
