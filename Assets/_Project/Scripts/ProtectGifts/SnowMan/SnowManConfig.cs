
using UnityEngine;

[CreateAssetMenu(menuName = "Snowman/Config")]
public class SnowmanConfig : ScriptableObject
{
    [SerializeField] private string _name;
    [SerializeField] private int _hp;
    [SerializeField] private int _scoreValue;
    [SerializeField] private float _speed;
    [SerializeField] private GameObject _prefab;
    [Range(0, 100)][SerializeField] private int _spawnWeight;//red-10, blue-30, cyan-60                                
    public string Name => _name;
    public int HP => _hp;
    public int Score => _scoreValue; 
    public float Speed => _speed;
    public GameObject Prefab => _prefab;
    public int SpawnWeight => _spawnWeight;

}
