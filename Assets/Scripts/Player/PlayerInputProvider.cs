using System;
using System.Collections.Generic;
using Fusion;
using Fusion.Sockets;
using UnityEngine;

public class PlayerInputProvider : NetworkBehaviour, INetworkRunnerCallbacks
{
    [SerializeField] private float sensitivity = 2f;
    [SerializeField, Range(0,85)] private int rotationAngle = 65;
    
    private Vector2 _lookRotation;

    public Vector2 LookRotation => _lookRotation;
    
    private bool _jumpButton;
    private bool _testImpactButton;

    private void Update()
    {
        if (!HasInputAuthority)
        {
            return;
        }
        _jumpButton |= Input.GetKeyDown(KeyCode.Space);
        _testImpactButton |= Input.GetKey(KeyCode.T);
        if (Input.GetKey(KeyCode.LeftAlt))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return;
        }
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        
        _lookRotation.x += Input.GetAxis("Mouse X") * sensitivity;
        _lookRotation.y -= Input.GetAxis("Mouse Y") * sensitivity;
        _lookRotation.y = Mathf.Clamp(_lookRotation.y,-rotationAngle,rotationAngle);        
    }

    void INetworkRunnerCallbacks.OnInput(NetworkRunner runner, NetworkInput input)
    {
        var data = new NetworkInputData();

        if (Input.GetKey(KeyCode.W))
            data.direction += Vector3.forward;

        if (Input.GetKey(KeyCode.S))
            data.direction += Vector3.back;

        if (Input.GetKey(KeyCode.A))
            data.direction += Vector3.left;

        if (Input.GetKey(KeyCode.D))
            data.direction += Vector3.right;
        
        data.buttons.Set(PlayerButtons.Jump,_jumpButton);
        data.buttons.Set(PlayerButtons.Sprint,Input.GetKey(KeyCode.LeftShift));
        data.buttons.Set(PlayerButtons.Kick, Input.GetMouseButton(0));
        data.buttons.Set(PlayerButtons.TestImpact, _testImpactButton);
        data.lookRotation = _lookRotation;
        _jumpButton = false;
        _testImpactButton = false;
        input.Set(data);
    }
    
    public override void Spawned()
    {
        if (!HasInputAuthority) return;

        _lookRotation.x = transform.eulerAngles.y;

        Runner.AddCallbacks(this);
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        runner.RemoveCallbacks(this);
    }

    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player)
    {
        
    }

    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player)
    {
        
    }

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
        
    }

    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
    {
        
    }

    public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
    {
        
    }

    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
    {
        
    }

    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token)
    {
        
    }

    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason)
    {
        
    }

    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data)
    {
        
    }

    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress)
    {
        
    }
    

    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input)
    {
        
    }

    public void OnConnectedToServer(NetworkRunner runner)
    {
        
    }

    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList)
    {
        
    }

    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data)
    {
        
    }

    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken)
    {
        
    }

    public void OnSceneLoadDone(NetworkRunner runner)
    {
        
    }

    public void OnSceneLoadStart(NetworkRunner runner)
    {
        
    }
}