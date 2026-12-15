using UnityEngine;

public class Gift : MonoBehaviour
{
    public GiftShape Shape { get; private set; }
    public int ColorIndex { get; private set; }

    [SerializeField] private ParticleSystem _confettiPrefab;
    [SerializeField] private LayerMask _safeLayerMask;
    private Rigidbody _rigidbody;
    private Collider _collider;
    private bool _isDestroyed;

    public void Initialize(GiftView giftViewPrefab, PresentConfig config)
    {
        GiftView view = Instantiate(giftViewPrefab, transform.position, Quaternion.identity, transform);
        view.Initialize(config);

        Shape = view.Shape;
        ColorIndex = config.Index;

        _rigidbody = GetComponent<Rigidbody>();
        _collider = GetComponentInChildren<Collider>();
    }

    public void Bring(Transform parent)
    {
        Debug.Log("Игрок несет подарок");

        _rigidbody.isKinematic = true;
        _rigidbody.linearVelocity = Vector3.zero;
        _rigidbody.angularVelocity = Vector3.zero;

        _collider.enabled = false;

        transform.parent = parent;
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
    }

    public void Detach()
    {
        Debug.Log("Игрок отпустил подарок");

        _rigidbody.isKinematic = false;
        _collider.enabled = true;

        transform.parent = null;
    }

    public void GoToCamin()
    {
        Debug.Log("Направляемся в камин!");
    }

    public void DestroyGift()
    {
        DestroyGift(transform.position);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (_isDestroyed)
        {
            return;
        }

        if ((_safeLayerMask & (1 << collision.gameObject.layer)) != 0)
        {
            return;
        }

        Vector3 contactPosition = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
        DestroyGift(contactPosition);
    }

    private void DestroyGift(Vector3 position)
    {
        if (_isDestroyed)
        {
            return;
        }

        _isDestroyed = true;

        if (_collider != null)
        {
            _collider.enabled = false;
        }

        SpawnConfetti(position);
        Destroy(gameObject);
    }

    private void SpawnConfetti(Vector3 position)
    {
        ParticleSystem confetti = Instantiate(_confettiPrefab, position, Quaternion.identity);
        confetti.Play();
        Destroy(confetti.gameObject, confetti.main.duration + confetti.main.startLifetime.constantMax + 1f);
    }
}
