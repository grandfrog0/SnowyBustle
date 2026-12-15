using System.Linq;
using UnityEngine;

public class PlayerInput : IPlayerInput
{
    public static IPlayerInput GetByIndex(int index)
    {
        return new PlayerInput(index);
    }

    public static IPlayerInput FromData(PartyService.PlayerInputData playerInputData)
    {
        return new PlayerInput(playerInputData);
    }

    public string Id => PlayerInputData.id;
    public string Name => PlayerInputData.name;
    public int Index => PlayerInputData.colorIndex;
    public Vector2 Move => PlayerInputData.move;
    public Vector2 Hands => PlayerInputData.hands;

    public bool IsReady
    {
        get
        {
            //Debug.Log((PlayerInputData != null, PlayerInputData != null && PlayerInputData.isConnected));
            return PlayerInputData != null && PlayerInputData.isConnected;
        }
    }

    private readonly int _index;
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

    private PlayerInput(PartyService.PlayerInputData playerInputData)
    {
        _playerInputData = playerInputData;
    }
}
