
using UnityEngine;

public class ThrowBall : MonoBehaviour
{
    [SerializeField] private float _throwForce = 10f;

    public void Throw(GameObject ball, Vector3 direction)
    {
        if (ball == null)
            return;

        ball.transform.SetParent(null);

        Rigidbody rb = ball.GetComponent<Rigidbody>();

        if (rb == null)
        {
            Debug.LogError("У снежка отсутствует Rigidbody!");

            if (SnowballPool.Instance != null)
                SnowballPool.Instance.Return(ball);

            return;
        }

        rb.isKinematic = false;
        rb.useGravity = true;

        direction.Normalize();

        rb.AddForce(
            direction * _throwForce,
            ForceMode.Impulse
        );
    }
}
