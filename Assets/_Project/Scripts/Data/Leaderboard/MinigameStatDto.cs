using System;
using System.Collections.Generic;
using System.Linq;

[Serializable]
public class MinigameStatDto
{
    public string Id;
    public List<PlayerRating> PlayerRatings = new();

    public void AddRating(PlayerRating rating)
    {
        PlayerRating old = PlayerRatings.FirstOrDefault(x => x.Name == rating.Name);

        if (old != null)
        {
            if (old.Score < rating.Score)
            {
                PlayerRatings.Remove(old);
                PlayerRatings.Add(rating);
            }
        }
        else
        {
            PlayerRatings.Add(rating);
        }

        PlayerRatings = PlayerRatings.OrderBy(x => -x.Score).ToList();

        if (PlayerRatings.Count > 100)
        {
            PlayerRatings = PlayerRatings.GetRange(0, 100);
        }
    }
}