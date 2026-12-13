using UnityEngine;

[CreateAssetMenu(fileName = "NewRatingViewConfig", menuName = "SO/Lobby/Leaderboard/Rating View Config")]
public class RatingViewConfig : ScriptableObject
{
    [field: SerializeField] public Color OutlineColor { get; set; }
    [field: SerializeField] public Sprite AdditionalIcon { get; set; }
}