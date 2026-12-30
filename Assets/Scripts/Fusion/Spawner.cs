using System;
using System.Collections.Generic;
using Fusion;
using Fusion.Addons.Physics;
using Fusion.Sockets;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Spawner : MonoBehaviour, INetworkRunnerCallbacks
{
    private NetworkRunner _networkRunner;
    [SerializeField] private Transform[] redSpawnPoints;
    [SerializeField] private Transform[] blueSpawnPoints;
    [SerializeField, Range(1, 3)] private int teamSize = 1;
    [SerializeField] private NetworkPrefabRef _ballPrefab;
    [SerializeField] private Transform ballSpawnPoint;
    [SerializeField] private NetworkPrefabRef _playerPrefab;
    private NetworkObject _spawnedBall;
    private readonly Dictionary<PlayerRef, PlayerData> _players = new();
    public bool IsSceneLoaded { get; private set; }

    public void SetControls(bool move, bool interact)
    {
        foreach (var data in _players.Values)
        {
            if (data.Character == null || !data.Character.IsValid) continue;
            data.Character.GetComponent<Player>().SetControls(move, interact);
        }
    }

    public bool ResetForKickoff(NetworkRunner runner)
    {
        if (!runner.IsServer || _spawnedBall == null || !_spawnedBall.IsValid) return false;
        foreach (var data in _players.Values)
        {
            if (data.Character == null || !data.Character.IsValid) return false;
        }

        foreach (var data in _players.Values)
        {
            Transform point = GetPoint(data.Team, data.SpawnIndex);
            data.Character.GetComponent<Player>().ResetForKickoff(point.position);
        }

        // Один и тот же сетевой мяч остаётся в игре между голами.
        var body = _spawnedBall.GetComponent<Rigidbody>();
        var networkBody = _spawnedBall.GetComponent<NetworkRigidbody>();
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        networkBody.Teleport(ballSpawnPoint.position, ballSpawnPoint.rotation);
        if (_spawnedBall.TryGetComponent(out BallPredictionSmoothing smoothing))
            smoothing.NotifyKickoff();
        return true;
    }

    private Transform GetPoint(Teams team, int index)
    {
        return team == Teams.Red ? redSpawnPoints[index] : blueSpawnPoints[index];
    }

    private async void StartGame(GameMode mode)
    {
        _networkRunner = gameObject.AddComponent<NetworkRunner>();
        _networkRunner.ProvideInput = true;
        var scene = SceneRef.FromIndex(SceneManager.GetActiveScene().buildIndex);
        var sceneInfo = new NetworkSceneInfo();
        if (scene.IsValid) sceneInfo.AddSceneRef(scene, LoadSceneMode.Additive);
        var result = await _networkRunner.StartGame(new StartGameArgs
        {
            GameMode = mode,
            SessionName = "ChaosFootball",
            PlayerCount = teamSize * 2,
            Scene = sceneInfo,
            SceneManager = gameObject.AddComponent<NetworkSceneManagerDefault>()
        });
        if (!result.Ok) Debug.LogError($"Не удалось войти в матч. {result.ShutdownReason}");
    }

    private void OnGUI()
    {
        if (_networkRunner) return;
        if (GUI.Button(new Rect(0, 0, 200, 40), "Host")) StartGame(GameMode.Host);
        if (GUI.Button(new Rect(0, 40, 200, 40), "Join")) StartGame(GameMode.Client);
    }

    private Teams GetAvailableTeam()
    {
        int red = 0, blue = 0;
        foreach (var p in _players.Values)
        {
            if (p.Team == Teams.Red) red++;
            if (p.Team == Teams.Blue) blue++;
        }
        return red <= blue ? Teams.Red : Teams.Blue;
    }

    private int GetFreeSpawnIndex(Teams team)
    {
        for (int i = 0; i < teamSize; i++)
        {
            bool occupied = false;
            foreach (var p in _players.Values)
            {
                if (p.Team == team && p.SpawnIndex == i)
                {
                    occupied = true;
                    break;
                }
            }
            if (!occupied) return i;
        }
        return -1;
    }

    public void SpawnBall(NetworkRunner runner)
    {
        if (!runner.IsServer || _spawnedBall != null) return;
        _spawnedBall = runner.Spawn(_ballPrefab, ballSpawnPoint.position, ballSpawnPoint.rotation);
    }

    public bool AreAllPlayersReady()
    {
        if (_players.Count != teamSize * 2) return false;
        foreach (var p in _players.Values)
            if (!p.IsReady || p.Character == null || !p.Character.IsValid) return false;
        return true;
    }

    public void SetPlayerReady(PlayerRef player)
    {
        if (!_players.TryGetValue(player, out var data)) return;
        data.IsReady = true;
        Debug.Log($"Игрок {player} готов");
    }

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
        if (!runner.IsServer || _players.ContainsKey(player)) return;
        Teams team = GetAvailableTeam();
        int index = GetFreeSpawnIndex(team);
        if (index < 0) return;
        Transform point = GetPoint(team, index);
        var character = runner.Spawn(_playerPrefab, point.position, point.rotation, player);
        _players.Add(player, new PlayerData { Character = character, Team = team, SpawnIndex = index });
        runner.SetPlayerObject(player, character);
    }

    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
    {
        if (!runner.IsServer || !_players.TryGetValue(player, out var data)) return;
        if (data.Character != null && data.Character.IsValid) runner.Despawn(data.Character);
        _players.Remove(player);
    }

    public void OnSceneLoadDone(NetworkRunner runner)
    {
        SpawnBall(runner);
        IsSceneLoaded = true;
    }

    public void OnSceneLoadStart(NetworkRunner runner) => IsSceneLoaded = false;
    public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason) => IsSceneLoaded = false;
    public void OnInput(NetworkRunner runner, NetworkInput input) { }
    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) { }
    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }
    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data) { }
    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
    public void OnConnectedToServer(NetworkRunner runner) { }
    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
}
