using UnityEngine;

[CreateAssetMenu(fileName = "NewPresentConfig", menuName = "SO/Snowy Bustle/Present Config")]
public class PresentConfig : ScriptableObject
{
    [field: SerializeField] public int Index { get; private set; }
    [field: SerializeField] public Color MainColor { get; private set; }
    [field: SerializeField] public Color SecondColor { get; private set; }
}
