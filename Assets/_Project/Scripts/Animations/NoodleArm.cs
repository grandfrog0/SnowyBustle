using UnityEngine;

public class NoodleArm : MonoBehaviour
{
    [SerializeField] private Transform[] joints;      // от плеча до кисти
    [SerializeField] private Transform target;        // куда тянуться
    [SerializeField] private int iterations = 10;
    [SerializeField] private float tolerance = 0.001f;
    [SerializeField] private float followSpeed = 12f; // "ленивость" лапши
    [SerializeField] private float wobble = 0.05f;

    private Vector3[] _pos;
    private float[] _len;
    private float _total;
    private Vector3 _smoothTarget;

    private void Awake()
    {
        int n = joints.Length;
        _pos = new Vector3[n];
        _len = new float[n - 1];
        for (int i = 0; i < n - 1; i++)
        {
            _len[i] = Vector3.Distance(joints[i].position, joints[i + 1].position);
            _total += _len[i];
        }
        _smoothTarget = joints[n - 1].position;
    }

    private void LateUpdate()
    {
        // сглаживаем цель — рука "догоняет", а не телепортируется
        _smoothTarget = Vector3.Lerp(_smoothTarget, target.position,
                                     1f - Mathf.Exp(-followSpeed * Time.deltaTime));
        Solve(_smoothTarget);
        Apply();
    }

    private void Solve(Vector3 targetPos)
    {
        int n = joints.Length;
        Vector3 root = joints[0].position;
        for (int i = 0; i < n; i++) _pos[i] = joints[i].position;

        // цель дальше, чем рука достаёт — вытягиваем в прямую линию
        if ((targetPos - root).sqrMagnitude >= _total * _total)
        {
            Vector3 dir = (targetPos - root).normalized;
            for (int i = 1; i < n; i++)
                _pos[i] = _pos[i - 1] + dir * _len[i - 1];
            return;
        }

        for (int it = 0; it < iterations; it++)
        {
            // backward: от кисти к плечу
            _pos[n - 1] = targetPos;
            for (int i = n - 2; i >= 0; i--)
                _pos[i] = _pos[i + 1] + (_pos[i] - _pos[i + 1]).normalized * _len[i];

            // forward: от плеча к кисти, плечо закреплено
            _pos[0] = root;
            for (int i = 1; i < n; i++)
                _pos[i] = _pos[i - 1] + (_pos[i] - _pos[i - 1]).normalized * _len[i - 1];

            if ((_pos[n - 1] - targetPos).sqrMagnitude < tolerance * tolerance) break;
        }
    }

    private void Apply()
    {
        int n = joints.Length;
        for (int i = 0; i < n; i++)
        {
            // небольшое покачивание, растёт к кончику
            float k = (float)i / (n - 1);
            Vector3 w = new Vector3(
                Mathf.Sin(Time.time * 3f + i),
                Mathf.Cos(Time.time * 2.3f + i),
                0f) * wobble * k;

            joints[i].position = _pos[i] + w;
            if (i < n - 1)
            {
                Vector3 dir = _pos[i + 1] - _pos[i];
                if (dir.sqrMagnitude > 1e-8f)
                    joints[i].rotation = Quaternion.LookRotation(dir); // ось Z кости смотрит вдоль неё
            }
        }
    }
}