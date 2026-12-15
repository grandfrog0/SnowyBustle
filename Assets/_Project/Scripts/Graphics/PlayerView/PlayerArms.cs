using System.Collections.Generic;
using UnityEngine;

public class PlayerArms : MonoBehaviour
{
    [SerializeField] private List<NoodleArm> _arms;
    [SerializeField] private Transform _target;
    public Transform Target
    {
        get => _target;
        set
        {
            _target = value;
            Refresh();
        }
    }

    private float[] _armSides;

    private void Start()
    {
        Refresh();
        EnsureSides();
    }

    public void SetHandsPose(Vector3 offset, Vector3 spreadAxis, float spreadDistance)
    {
        EnsureSides();

        for (int i = 0; i < _arms.Count; i++)
        {
            Vector3 armOffset = offset + spreadAxis * _armSides[i] * spreadDistance;
            _arms[i].SetTargetOffset(armOffset);
        }
    }

    private void EnsureSides()
    {
        if (_armSides != null)
        {
            return;
        }

        _armSides = new float[_arms.Count];
        for (int i = 0; i < _arms.Count; i++)
        {
            float side = Vector3.Dot(_arms[i].RootPosition - transform.position, transform.right);
            if (Mathf.Abs(side) < 0.001f)
            {
                side = i % 2 == 0 ? -1f : 1f;
            }

            _armSides[i] = Mathf.Sign(side);
        }
    }

    private void Refresh()
    {
        foreach (NoodleArm hand in _arms)
        {
            hand.SetTarget(Target);
        }
    }
}
