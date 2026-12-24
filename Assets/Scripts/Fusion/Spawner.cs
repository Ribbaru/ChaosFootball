using System;
using System.Collections.Generic;
using Fusion;
using Fusion.Sockets;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Spawner : MonoBehaviour, INetworkRunnerCallbacks
{
    private NetworkRunner _networkRunner;
    
    [SerializeField] private Transform[] redSpawnPoints;
    [SerializeField] private Transform[] blueSpawnPoints;
    [SerializeField, Range(1, 3)]
    private int teamSize = 1;
    
    [SerializeField] private NetworkPrefabRef _ballPrefab;
    [SerializeField] private Transform ballSpawnPoint;

    private NetworkObject _spawnedBall;
    
    [SerializeField] private NetworkPrefabRef _playerPrefab;
    private Dictionary<PlayerRef, PlayerData> _players  = new ();

    async void StartGame(GameMode mode)
    {
        _networkRunner = gameObject.AddComponent<NetworkRunner>();
        _networkRunner.ProvideInput = true;

        var scene = SceneRef.FromIndex(SceneManager.GetActiveScene().buildIndex);
        var sceneInfo = new NetworkSceneInfo();
        if (scene.IsValid)
        {
            sceneInfo.AddSceneRef(scene, LoadSceneMode.Additive);
        }

        await _networkRunner.StartGame(new StartGameArgs()
        {
            GameMode = mode,
            SessionName = "ChaosFootball",
            PlayerCount = teamSize * 2,
            Scene = sceneInfo,
            SceneManager = gameObject.AddComponent<NetworkSceneManagerDefault>()
        });
        
    }
    private Teams GetAvailableTeam()
    {
        int red = 0;
        int blue = 0;
        foreach (PlayerData player in  _players.Values)
        {
            if (player.Team == Teams.Red)
            {
                red++;
            }

            if (player.Team == Teams.Blue)
            {
                blue++;
            }
        }

        if (red <= blue)
        {
            return Teams.Red;
        }
        else
        {
            return Teams.Blue;
        }
    }
    private int GetFreeSpawnIndex(Teams team)
    {
        for (int i = 0; i < teamSize; i++)
        {
            bool isOccupied = false;
            
            foreach (PlayerData player in _players.Values)
            {
                if(player.Team==team && player.SpawnIndex == i)
                {
                    isOccupied = true; 
                    break;
                }
            }

            if (!isOccupied)
            {
                return i;
            }
        }

        return -1;
    }

    private void OnGUI()
    {
        if (_networkRunner == null)
        {
            if (GUI.Button(new Rect(0, 0, 200, 40), "Host"))
            {
                StartGame(GameMode.Host);
            }

            if (GUI.Button(new Rect(0, 40, 200, 40), "Join"))
            {
                StartGame(GameMode.Client);
            }
        }
    }

    public void SpawnBall(NetworkRunner runner)
    {
        if (!runner.IsServer || _spawnedBall != null)
        {
            return;
        }

        _spawnedBall = runner.Spawn(_ballPrefab, ballSpawnPoint.position, ballSpawnPoint.rotation);
    }
    
    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player)
    {
        
    }

    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player)
    {
        
    }

    
    public void OnPlayerJoined(NetworkRunner runner,  PlayerRef player)
    {
        if (!runner.IsServer) return;

        SpawnPlayer(runner, player);
        
    }

    private void SpawnPlayer(NetworkRunner runner,PlayerRef player)
    {
        if (_players.ContainsKey(player))
        {
            return;
        }
        
        Teams team = GetAvailableTeam();
        
        int spawnIndex = GetFreeSpawnIndex(team);
        if (spawnIndex == -1)
        {
            return;
        }
        
        Transform[] spawnPoints = team == Teams.Red ? redSpawnPoints : blueSpawnPoints;
        Transform spawnPoint = spawnPoints[spawnIndex];
        NetworkObject character = runner.Spawn(_playerPrefab, spawnPoint.position, spawnPoint.rotation, player);
        
        PlayerData data = new PlayerData
        {
            Character = character,
            Team = team,
            SpawnIndex = spawnIndex
        };
        
        _players.Add(player,data);
    }
    
    private void DespawnPlayer(NetworkRunner runner, PlayerRef player)
    {
        if (!_players.TryGetValue(player, out PlayerData  data))
        {
            return;    
        }
        runner.Despawn(data.Character);
        _players.Remove(player);
    }
    
    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
    {
        if (!runner.IsServer)
        {
            return;
        }
        DespawnPlayer(runner, player);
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

    public void OnInput(NetworkRunner runner, NetworkInput input)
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
        SpawnBall(runner);
    }

    public void OnSceneLoadStart(NetworkRunner runner)
    {
        
    }
}
