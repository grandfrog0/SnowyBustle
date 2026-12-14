using UnityEngine;

[CreateAssetMenu(fileName = "NewMinigameInfo", menuName = "SO/Minigames/Minigame Info")]
public class MinigameInfo : ScriptableObject
{
    [field: SerializeField] public string Id { get; private set; }
    [field: SerializeField] public string Name { get; private set; }
    [field: SerializeField] public string Description { get; private set; }
    [field: SerializeField] public Sprite Banner { get; private set; }
    [field: SerializeField] public int SceneBuildIndex { get; private set; }
}
