
using UnityEngine;

public class SnowDriftCollision : MonoBehaviour
{
    [SerializeField] private ParticleSystem _snowEffect;

    private bool _isHit;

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
            ParticleSystem effect = Instantiate(_snowEffect,transform.position,Quaternion.identity);

            effect.Play();
            Destroy(effect.gameObject, 3f);
        }

        Destroy(gameObject);
    }
}
