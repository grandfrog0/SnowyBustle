using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class ConveyorBelt : MonoBehaviour
{
    [SerializeField] private float _speed = 3f;
    [SerializeField] Vector3 _direction = Vector3.forward;

    private void Start()
    {
        GetComponent<BoxCollider>().isTrigger = true;
    }

    private void OnTriggerStay(Collider other)
    {
        if (other.attachedRigidbody != null && !other.attachedRigidbody.isKinematic)
        {
            Vector3 worldDirection = transform.TransformDirection(_direction.normalized);

            Vector3 targetVelocity = worldDirection * _speed;
            targetVelocity.y = other.attachedRigidbody.linearVelocity.y;

            other.attachedRigidbody.linearVelocity = targetVelocity;
        }
    }
}
