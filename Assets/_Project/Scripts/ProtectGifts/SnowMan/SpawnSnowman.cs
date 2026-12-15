using System.Collections;
using UnityEngine;

public class SpawnSnowman : MonoBehaviour
{
    [SerializeField] private SnowmanConfig[] _configs;
    [SerializeField] private Transform[] _spawnPoints;
    [SerializeField] private float _spawnInterval = 2f;
    [SerializeField] private int _maxSnowmanCount = 15;

    private void Start()
    {
        Debug.Log("Spawner запущен");
        StartCoroutine(SpawnRoutine());
    }
    private IEnumerator SpawnRoutine()
    {
        while (true)
        {
            if(GameObject.FindGameObjectsWithTag("Snowman").Length < _maxSnowmanCount)
            {
                SpawnSnowmans();
            }
            yield return new WaitForSeconds(_spawnInterval);
        }
    }

    private void SpawnSnowmans()
    {
        SnowmanConfig config = GetRandomConfig();
        Transform spawnPoint = GetRandomSpawnPoint();

        GameObject snowmanObject = Instantiate(config.Prefab, spawnPoint.position, spawnPoint.rotation);

        SnowmanController snowman = snowmanObject.GetComponent<SnowmanController>();
        snowman.Initialize(config);
    }

    private SnowmanConfig GetRandomConfig()
    {
        int totalWeight = 0;
        foreach(SnowmanConfig config in _configs)
        {
            totalWeight += config.SpawnWeight;
        }
        int randomValue = Random.Range(0, totalWeight);
        foreach(SnowmanConfig config in _configs)
        {
            if(randomValue < config.SpawnWeight)
            {
                return config;
            }
            randomValue -= config.SpawnWeight;
            
        }
        return _configs[0];
    }
    private Transform GetRandomSpawnPoint()
    {
        int randomIndex = Random.Range(0, _spawnPoints.Length);
        return _spawnPoints[randomIndex];
    }

}
