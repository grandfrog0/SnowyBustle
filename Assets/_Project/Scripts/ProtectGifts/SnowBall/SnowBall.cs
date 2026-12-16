using UnityEngine;

public class SnowBall : MonoBehaviour
{
    [SerializeField] private int _damage = 1;
    private PlayerStats _owner;
    [SerializeField] private float _lifeTime = 5f;

    private void Start()
    {
        Destroy(gameObject, _lifeTime);
    }

    private void OnCollisionEnter(Collision collision)
    {
        Debug.Log("Снежок столкнулся с: " + collision.gameObject.name);
        SnowmanController snowman = collision.gameObject.GetComponent<SnowmanController>();

        if (snowman != null)
        {
            snowman.TakeDamage(_damage, _owner);
        }

        Destroy(gameObject);
    }
    public void SetOwner(PlayerStats owner)
    {
        _owner = owner;
    }
}

