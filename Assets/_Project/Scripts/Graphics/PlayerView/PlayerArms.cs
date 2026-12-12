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

    private void Start()
    {
        Refresh();
    }

    private void Refresh()
    {
        foreach (NoodleArm hand in _arms)
        {
            hand.SetTarget(Target);
        }
    }
}
