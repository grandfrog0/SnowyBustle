
using UnityEngine;

public class SledCameraController : MonoBehaviour
{
    [Header("Transform камеры относительно саней")]
    [SerializeField] private Vector3 _positionOffset = new Vector3(0f, 6f, -9f);
    [SerializeField] private float _lookAhead = 12f;
    [SerializeField] private float _lookHeight = 1.5f;

    [Header("Плавность")]
    [SerializeField] private float _positionSmooth = 5f;
    [SerializeField] private float _rotationSmooth = 5f;

    private Transform _target;

    public void SetTarget(Transform target)
    {
        _target = target;
        transform.position = _target.TransformPoint(_positionOffset);
        Vector3 lookPosition = _target.position + _target.forward * _lookAhead + Vector3.up * _lookHeight;
        transform.rotation = Quaternion.LookRotation(lookPosition - transform.position);
    }

    private void LateUpdate()
    {
        if (_target == null)
            return;

        Vector3 desiredPosition = _target.TransformPoint(_positionOffset);
        transform.position = Vector3.Lerp(transform.position, desiredPosition, _positionSmooth * Time.deltaTime);
        Vector3 lookPosition = _target.position + _target.forward * _lookAhead + Vector3.up * _lookHeight;
        Quaternion desiredRotation = Quaternion.LookRotation(lookPosition - transform.position);
        transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, _rotationSmooth * Time.deltaTime);
    }
}
