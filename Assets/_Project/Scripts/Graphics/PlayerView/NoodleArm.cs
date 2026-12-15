using UnityEngine;

public class NoodleArm : MonoBehaviour
{
    [SerializeField] private Transform[] joints;      // от плеча до кисти
    [SerializeField] private Transform target;        // куда тянуться
    [SerializeField] private int iterations = 10;
    [SerializeField] private float tolerance = 0.001f;
    [SerializeField] private float followSpeed = 12f; // "ленивость" лапши

    private Vector3[] _pos;
    private float[] _len;
    private float _total;
    private Vector3 _smoothTarget;
    private Vector3 _targetOffset;

    public Vector3 RootPosition => joints.Length > 0 ? joints[0].position : transform.position;

    [SerializeField] private Collider[] bodyColliders;  // торс, голова... (не коллайдеры самой руки)
    [SerializeField] private float armRadius = 0.08f;   // "толщина" лапши

    [SerializeField] private Transform bodyRoot;   // корень модели, который поворачивается

    private Vector3[] _initDirLocal;
    private Quaternion[] _initRotLocal;

    private void Awake()
    {
        if (bodyRoot == null)
        {
            bodyRoot = transform;
        }

        int n = joints.Length;
        _pos = new Vector3[n];
        _len = new float[n - 1];
        _initDirLocal = new Vector3[n - 1];
        _initRotLocal = new Quaternion[n - 1];

        for (int i = 0; i < n - 1; i++)
        {
            Vector3 d = joints[i + 1].position - joints[i].position;
            _len[i] = d.magnitude;
            _total += _len[i];

            _initDirLocal[i] = bodyRoot.InverseTransformDirection(d.normalized);
            _initRotLocal[i] = Quaternion.Inverse(bodyRoot.rotation) * joints[i].rotation;
        }
        _smoothTarget = joints[n - 1].position;
    }

    private void Apply()
    {
        int n = joints.Length;
        for (int i = 0; i < n; i++)
        {
            joints[i].position = _pos[i];   // + wobble, если он у вас есть

            if (i < n - 1)
            {
                Vector3 dir = (_pos[i + 1] - _pos[i]).normalized;

                // поза покоя в текущей ориентации тела
                Vector3 restDir = bodyRoot.TransformDirection(_initDirLocal[i]);
                Quaternion restRot = bodyRoot.rotation * _initRotLocal[i];

                joints[i].rotation = Quaternion.FromToRotation(restDir, dir) * restRot;
            }
        }
    }

    public void SetTarget(Transform target)
    {
        this.target = target;
    }

    public void SetTargetOffset(Vector3 offset)
    {
        _targetOffset = offset;
    }

    private Vector3 PushOut(Vector3 p)
    {
        foreach (var c in bodyColliders)
        {
            Vector3 closest = c.ClosestPoint(p);
            Vector3 delta = p - closest;
            float dist = delta.magnitude;

            if (dist > 1e-5f)
            {
                // снаружи, но ближе радиуса руки
                if (dist < armRadius)
                    p = closest + delta / dist * armRadius;
            }
            else
            {
                // внутри коллайдера: выталкиваем от центра к ближайшей поверхности
                Vector3 dir = (p - c.bounds.center).normalized;
                if (dir == Vector3.zero) dir = Vector3.up;
                Vector3 surface = c.ClosestPoint(p + dir * 10f);
                p = surface + dir * armRadius;
            }
        }
        return p;
    }

    private void LateUpdate()
    {
        // сглаживаем цель — рука "догоняет", а не телепортируется
        _smoothTarget = Vector3.Lerp(_smoothTarget, target.position + _targetOffset,
                                     1f - Mathf.Exp(-followSpeed * Time.deltaTime));
        Solve(_smoothTarget);
        Apply();
    }

    private void Solve(Vector3 targetPos)
    {
        targetPos = PushOut(targetPos); // цель не должна быть внутри тела

        int n = joints.Length;
        Vector3 root = joints[0].position;
        for (int i = 0; i < n; i++) _pos[i] = joints[i].position;

        if ((targetPos - root).sqrMagnitude >= _total * _total)
        {
            Vector3 dir = (targetPos - root).normalized;
            for (int i = 1; i < n; i++)
                _pos[i] = PushOut(_pos[i - 1] + dir * _len[i - 1]);
            return;
        }

        for (int it = 0; it < iterations; it++)
        {
            _pos[n - 1] = targetPos;
            for (int i = n - 2; i >= 0; i--)
                _pos[i] = _pos[i + 1] + (_pos[i] - _pos[i + 1]).normalized * _len[i];

            _pos[0] = root;
            for (int i = 1; i < n; i++)
                _pos[i] = _pos[i - 1] + (_pos[i] - _pos[i - 1]).normalized * _len[i - 1];

            // выталкиваем суставы (кроме плеча и кисти-цели) из тела
            for (int i = 1; i < n - 1; i++)
                _pos[i] = PushOut(_pos[i]);

            if ((_pos[n - 1] - targetPos).sqrMagnitude < tolerance * tolerance) break;
        }
    }
}