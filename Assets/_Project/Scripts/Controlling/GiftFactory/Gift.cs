using UnityEngine;

public class Gift : MonoBehaviour
{
    public void Initialize(GiftView giftViewPrefab, PresentConfig config)
    {
        Instantiate(giftViewPrefab, transform.position, Quaternion.identity, transform).Initialize(config);
    }
}
