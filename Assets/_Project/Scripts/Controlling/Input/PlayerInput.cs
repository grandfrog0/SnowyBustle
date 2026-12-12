using System;
using System.Linq;
using UnityEngine;

public class PlayerInput : IPlayerInput
{
    public static IPlayerInput GetByIndex(int index)
    {
        return new PlayerInput(index);
    }

    public string Id => PlayerInputData.id;
    public string Name => PlayerInputData.name;
    public int ColorIndex => PlayerInputData.colorIndex;
    public Vector2 Move => PlayerInputData.move;
    public Vector2 Hands => PlayerInputData.hands;

    public bool IsReady => PlayerInputData != null;

    private int _index;
    private PartyService.PlayerInputData PlayerInputData
    {
        get
        {
            if (_playerInputData == null)
            {
                _playerInputData = PartyService.Players.Values.FirstOrDefault(candidate => candidate.colorIndex == _index);
            }
            return _playerInputData;
        }
    }
    private PartyService.PlayerInputData _playerInputData;

    private PlayerInput(int index)
    {
        _index = index;
    }
}