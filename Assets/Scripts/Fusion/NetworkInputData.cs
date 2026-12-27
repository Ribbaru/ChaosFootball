using Fusion;
using UnityEngine;

public enum PlayerButtons
{
    Jump,
    Sprint,
    Kick
}
public struct NetworkInputData : INetworkInput
{
    public Vector3 direction;
    public Vector2 lookRotation;
    public NetworkButtons buttons;
    
}
