using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewPlayerViewConfig", menuName = "SO/Player/Player View Config")]
public class PlayerViewConfig : ScriptableObject
{
    [field: SerializeField] public List<Color> MainColors { get; private set; }
    [field: SerializeField] public List<Color> SecondColors { get; private set; }
    [field: SerializeField] public List<Texture2D> Faces { get; private set; }
}
