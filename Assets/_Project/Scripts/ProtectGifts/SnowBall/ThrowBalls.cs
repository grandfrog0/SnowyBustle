
using UnityEngine;

public class ThrowBall : MonoBehaviour
{
    [SerializeField] private float _throwForce = 10f;

    public void Throw(GameObject ball, Vector3 direction)
    {
        if (ball == null)
            return;

        // Отсоединяем снежок от руки
        ball.transform.SetParent(null);

        Rigidbody rb = ball.GetComponent<Rigidbody>();

        if (rb == null)
        {
            Debug.LogError("У снежка отсутствует Rigidbody!");
            Destroy(ball);
            return;
        }

        // Включаем физику
        rb.isKinematic = false;

        // Нормализуем направление
        direction.Normalize();

        // Придаем снежку импульс
        rb.AddForce(
            direction * _throwForce,
            ForceMode.Impulse
        );
    }
}
