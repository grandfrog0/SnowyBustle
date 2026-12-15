using UnityEngine;

public class ThrowBall : MonoBehaviour
{
    [SerializeField] private SpawnBall _spawnBall;
    [SerializeField] private float _throwForce = 10f;

    public void Throw(Vector3 direction)
    {
        GameObject ball = _spawnBall.CurrentBall;

        if (ball == null)
            return;
        ball.transform.SetParent(null); // Отсоединяем снежок от руки
        Rigidbody rb = ball.GetComponent<Rigidbody>();
        rb.isKinematic = false;
        direction.Normalize();
        rb.AddForce(direction * _throwForce, ForceMode.Impulse);// Придаём снежку импульс
        _spawnBall.ClearBall();
    }
}