
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class SnowDriftCollision : MonoBehaviour
{
    [Header("Эффект столкновения")]
    [SerializeField] private ParticleSystem _snowEffect;

    private bool _isHit;

    private void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_isHit)
            return;

        SledController sled = other.GetComponentInParent<SledController>();

        if (sled == null)
            return;

        _isHit = true;

        sled.HitSnowdrift();

        if (_snowEffect != null)
        {
            ParticleSystem effect = Instantiate(_snowEffect, transform.position, Quaternion.identity);
            effect.Play();
            Destroy(effect.gameObject, 5f);
        }

        Destroy(gameObject);
    }
}
