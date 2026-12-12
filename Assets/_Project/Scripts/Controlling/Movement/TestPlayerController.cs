using System.Linq;
using UnityEngine;

public class TestPlayerController : MonoBehaviour
{
    public int playerSlotIndex = 0; // 0 = Красный, 1 = Синий, 2 = Зеленый, 3 = Желтый
    public float moveSpeed = 5f;
    public Transform handsPivot;    // Объект рук персонажа

    private void Update()
    {
        // Ищем игрока, которому выдан этот слот
        var player = LocalPartyServer.Players.Values
            .FirstOrDefault(p => p.colorIndex == playerSlotIndex);

        //if (playerSlotIndex == 0)
        //{
        //    Debug.Log($"player:" + player);
        //    Debug.Log($"[{player.name}] Move: {player.move} | Hands: {player.hands}");
        //}

        if (player == null) return;

        //Debug.Log(player.move);

        if (player.move != Vector2.zero)
        {
            Debug.Log(player.move, this);
        }

        // 1. Левый джойстик — движение
        Vector3 moveDir = new Vector3(player.move.x, 0f, player.move.y);
        transform.position += moveDir * (moveSpeed * Time.deltaTime);

        // 2. Правый джойстик — направление рук
        if (player.hands.sqrMagnitude > 0.05f && handsPivot != null)
        {
            float angle = Mathf.Atan2(player.hands.x, player.hands.y) * Mathf.Rad2Deg;
            handsPivot.rotation = Quaternion.Euler(0f, angle, 0f);
        }
    }
}
