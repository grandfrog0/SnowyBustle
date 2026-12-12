using UnityEngine;
using static PartyService;

public interface IPlayerInput
{
    /// <summary>
    /// Готов ли к использованию
    /// </summary>
    bool IsReady { get; }

    /// <summary>
    /// Идентификатор пользователя
    /// </summary>
    string Id { get; }
    /// <summary>
    /// Никнейм пользователя (для лидербордов)
    /// </summary>
    string Name { get; }
    /// <summary>
    /// Индекс игрока [0-3]
    /// </summary>
    int ColorIndex { get; }

    /// <summary>
    /// Вектор движения (левый джойстик)
    /// </summary>
    Vector2 Move { get; }
    /// <summary>
    /// Вектор движения рук (правый джойстик)
    /// </summary>
    Vector2 Hands { get; }
}