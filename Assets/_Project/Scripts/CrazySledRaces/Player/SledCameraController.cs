using UnityEngine;

// Камера едет по прямому "рельсу" от старта к финишу.
// Вбок не смещается, ни за кем из игроков не переключается.
public class SledCameraController : MonoBehaviour
{
    [Header("Ракурс")]
    [SerializeField] private float _height = 655.7f;
    [SerializeField] private float _distanceBack = 1007.9f;
    [Tooltip("Наклон камеры вниз в градусах (Rotation X).")]
    [SerializeField] private float _pitch = 32f;

    [Header("Скорость вдоль рельса")]
    [Tooltip("Насколько быстро камера подстраивает свою скорость. Меньше = плавнее.")]
    [SerializeField] private float _speedSmooth = 6f;
    [Tooltip("Насколько сильно камера догоняет группу, если отстала или вырвалась вперёд.")]
    [SerializeField] private float _catchUp = 3f;

    private SledController[] _sleds;
    private float[] _previousProgress;

    private Vector3 _railStart;
    private Vector3 _railDirection;
    private float _progress;
    private float _speed;

    private void LateUpdate()
    {
        if (_sleds == null && !TryBuildRail())
            return;

        float deltaTime = Time.deltaTime;

        if (deltaTime > 0f)
            Move(deltaTime);

        ApplyTransform();
    }

    private void Move(float deltaTime)
    {
        float progressSum = 0f;
        float speedSum = 0f;
        int count = 0;

        for (int i = 0; i < _sleds.Length; i++)
        {
            if (_sleds[i] == null)
                continue;

            float progress = GetProgress(_sleds[i].transform.position);
            float speed = (progress - _previousProgress[i]) / deltaTime;
            _previousProgress[i] = progress;

            // Выбывшие и финишировавшие камеру не держат
            if (!_sleds[i].CanMove)
                continue;

            progressSum += progress;
            speedSum += speed;
            count++;
        }

        // Средняя скорость игроков + поправка на расстояние до середины группы
        float targetSpeed = 0f;

        if (count > 0)
            targetSpeed = speedSum / count + (progressSum / count - _progress) * _catchUp;

        // Назад камера не едет
        targetSpeed = Mathf.Max(targetSpeed, 0f);

        _speed = Mathf.Lerp(_speed, targetSpeed, 1f - Mathf.Exp(-_speedSmooth * deltaTime));
        _progress += _speed * deltaTime;
    }

    private bool TryBuildRail()
    {
        SledController[] sleds = FindObjectsOfType<SledController>();
        Leaderboard leaderboard = FindObjectOfType<Leaderboard>();

        if (sleds.Length == 0 || leaderboard == null || leaderboard.Finish == null)
            return false;

        Vector3 center = Vector3.zero;

        foreach (SledController sled in sleds)
            center += sled.transform.position;

        center /= sleds.Length;

        Vector3 toFinish = leaderboard.Finish.position - center;
        toFinish.y = 0f;

        _sleds = sleds;
        _railStart = center;
        _railDirection = toFinish.normalized;
        _previousProgress = new float[sleds.Length];

        for (int i = 0; i < sleds.Length; i++)
            _previousProgress[i] = GetProgress(sleds[i].transform.position);

        _progress = 0f;
        _speed = 0f;

        return true;
    }

    private float GetProgress(Vector3 position)
    {
        return Vector3.Dot(position - _railStart, _railDirection);
    }

    private void ApplyTransform()
    {
        transform.position = _railStart
                             + _railDirection * (_progress - _distanceBack)
                             + Vector3.up * _height;

        transform.rotation = Quaternion.LookRotation(_railDirection) * Quaternion.Euler(_pitch, 0f, 0f);
    }
}