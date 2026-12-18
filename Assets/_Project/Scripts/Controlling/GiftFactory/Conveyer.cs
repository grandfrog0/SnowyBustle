using NUnit.Framework;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using Unity.Properties;
using UnityEngine;

public class Conveyer : MonoBehaviour
{
    private static readonly int TexturePropertyId = Shader.PropertyToID("_BaseMap");

    [SerializeField] private Gift _giftPrefab;
    [SerializeField] private Transform _giftSpawnPoint;
    [SerializeField] private float _spawnPeriod;
    [SerializeField] private MeshRenderer _renderer;
    [SerializeField] private float _moveSpeed = -0.05f;
    private Coroutine _spawnRoutine;
    private Vector2 _offset;

    [SerializeField] List<GiftView> _giftViewPrefabs;
    [SerializeField] List<PresentConfig> _presentConfigs;
    [SerializeField] int _maxGiftIndex;

    public int MaxGiftIndex
    {
        get => _maxGiftIndex;
        set => _maxGiftIndex = value;
    }

    private void Start()
    {
        _offset = Vector2.zero;
        SetOffset();

        GiftPlayerSpawner.OnGameStart += StartConveyer;
    }

    private void FixedUpdate()
    {
        if (_spawnRoutine != null)
        {
            SetOffset();

            _offset.y += _moveSpeed * Time.deltaTime;
            _offset.x %= 1f;
            _offset.y %= 1f;
        }
    }

    private void SetOffset()
    {
        _renderer.material.SetTextureOffset(TexturePropertyId, _offset);
    }

    public void StartConveyer()
    {
        StopConveyer();
        _spawnRoutine = StartCoroutine(SpawnRoutine());
    }

    public void StopConveyer()
    {
        if (_spawnRoutine != null)
        {
            StopCoroutine(_spawnRoutine);
            _spawnRoutine = null;
        }
    }

    private IEnumerator SpawnRoutine()
    {
        int index = Random.Range(0, _maxGiftIndex);
        while (true)
        {
            Gift gift = Instantiate(_giftPrefab, _giftSpawnPoint.transform.position, Quaternion.Euler(0, Random.Range(0, 360), 0));
            gift.Initialize(_giftViewPrefabs[Random.Range(0, _giftViewPrefabs.Count)], _presentConfigs[index]);

            index = ++index % (_maxGiftIndex + 1);

            yield return new WaitForSeconds(_spawnPeriod);
        }
    }

    private void OnDestroy()
    {
        GiftPlayerSpawner.OnGameStart -= StartConveyer;
    }
}
