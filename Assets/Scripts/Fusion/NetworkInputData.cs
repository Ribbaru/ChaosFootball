using Fusion;
using UnityEngine;

public enum PlayerButtons
{
    Jump,
    Sprint,
    Kick,
    TestImpact
}
public struct NetworkInputData : INetworkInput
{
    public Vector3 direction;
    public Vector2 lookRotation;
    public NetworkButtons buttons;
    
}
