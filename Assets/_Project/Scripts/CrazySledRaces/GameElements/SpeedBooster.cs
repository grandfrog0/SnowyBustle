using UnityEngine;

[RequireComponent(typeof(Collider))]
public class SpeedBooster : MonoBehaviour
{
    [Header("Ускорение")]
    [SerializeField] private float _multiplier = 1.8f;
    [SerializeField] private float _duration = 2f;

    private void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        SledController sled = other.GetComponentInParent<SledController>();
        Debug.Log("Бустер: коснулся " + other.name);

        if (sled == null)
            return;

        sled.ApplyBoost(_multiplier, _duration);
    }
}