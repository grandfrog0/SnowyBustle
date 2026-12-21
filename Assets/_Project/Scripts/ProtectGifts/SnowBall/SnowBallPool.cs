
using System.Collections.Generic;
using UnityEngine;

public class SnowballPool : MonoBehaviour
{
    public static SnowballPool Instance { get; private set; }

    [Header("Настройки пула")]
    [SerializeField] private int _initialSize = 10;

    private readonly Dictionary<GameObject, Queue<GameObject>> _pools =
        new Dictionary<GameObject, Queue<GameObject>>();

    private readonly Dictionary<GameObject, GameObject> _prefabs =
        new Dictionary<GameObject, GameObject>();

    private readonly HashSet<GameObject> _returnedBalls =
        new HashSet<GameObject>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError("В сцене уже существует SnowballPool!");
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (prefab == null)
            return null;

        if (!_pools.ContainsKey(prefab))
            CreatePool(prefab);

        Queue<GameObject> pool = _pools[prefab];

        GameObject ball = null;

        while (pool.Count > 0 && ball == null)
        {
            ball = pool.Dequeue();

            if (ball != null)
                _returnedBalls.Remove(ball);
        }

        if (ball == null)
            ball = CreateBall(prefab);

        if (ball == null)
            return null;

        ball.transform.SetParent(null);
        ball.transform.SetPositionAndRotation(position, rotation);

        Rigidbody rb = ball.GetComponent<Rigidbody>();

        if (rb != null)
        {
            // Сначала отключаем кинематический режим
            rb.isKinematic = false;

            // Сбрасываем скорость
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        ball.SetActive(true);

        return ball;
    }

    public void Return(GameObject ball)
    {
        if (ball == null)
            return;

        if (!_prefabs.TryGetValue(ball, out GameObject prefab))
            return;

        if (!_returnedBalls.Add(ball))
            return;

        Rigidbody rb = ball.GetComponent<Rigidbody>();

        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
        }

        ball.SetActive(false);
        ball.transform.SetParent(transform);

        _pools[prefab].Enqueue(ball);
    }

    private void CreatePool(GameObject prefab)
    {
        _pools.Add(prefab, new Queue<GameObject>());

        for (int i = 0; i < _initialSize; i++)
        {
            GameObject ball = CreateBall(prefab);

            if (ball != null)
            {
                ball.SetActive(false);
                _returnedBalls.Add(ball);
                _pools[prefab].Enqueue(ball);
            }
        }
    }

    private GameObject CreateBall(GameObject prefab)
    {
        GameObject ball = Instantiate(prefab, transform);

        _prefabs.Add(ball, prefab);

        return ball;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
