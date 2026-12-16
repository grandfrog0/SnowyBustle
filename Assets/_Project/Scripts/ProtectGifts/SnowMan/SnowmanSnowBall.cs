using UnityEngine;

public class SnowmanSnowBall : MonoBehaviour
{
    [SerializeField] private int _damage = 1;
    [SerializeField] private float _lifeTime = 5f;

    private void Start()
    {
        Destroy(gameObject, _lifeTime);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!collision.gameObject.CompareTag("Player"))
            return;

        PlayerStats playerStats =
            collision.gameObject.GetComponent<PlayerStats>();

        if (playerStats != null)
        {
            playerStats.LoseLife();
        }

        Destroy(gameObject);
    }
}
