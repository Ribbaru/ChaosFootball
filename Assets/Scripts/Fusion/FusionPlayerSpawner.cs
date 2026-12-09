using UnityEngine;
using Fusion;
public class FusionPlayerSpawner : SimulationBehaviour, IPlayerJoined,IPlayerLeft
{
    [SerializeField] private NetworkPrefabRef _playerPrefab;

    public void PlayerJoined(PlayerRef player)
    {
        if (!Runner.IsServer)
        {
            return;
        }
        Debug.Log($"Player joined: {player}");
        
        Vector3 spawnPosition = new Vector3(player.RawEncoded * 3, 1, 0);
        NetworkObject networkObject = Runner.Spawn(_playerPrefab, spawnPosition, Quaternion.identity, player);
        Runner.SetPlayerObject(player, networkObject);
        Debug.Log($"Player spawned: {networkObject.Id}");
    }

    public void PlayerLeft(PlayerRef player)
    {
        if (!Runner.IsServer)
        {
            return;
        }
    
        Debug.Log($"Player left: {player}");
        
        if (Runner.TryGetPlayerObject(player, out NetworkObject networkObject))
        {
            Runner.Despawn(networkObject);
            Debug.Log($"Player despawned: {player}");
        }
    }
}
