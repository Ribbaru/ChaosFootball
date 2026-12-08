using UnityEngine;
using Fusion;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(NetworkRunner))]
[RequireComponent(typeof(NetworkSceneManagerDefault))]
public class FusionBootstrap : MonoBehaviour
{
    private NetworkRunner _networkRunner;
    private bool _startRequested;

    private void Awake()
    {
        _networkRunner = GetComponent<NetworkRunner>();
    }

    private void Update()
    {
        if (_startRequested)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.H))
        {
            StartGame(GameMode.Host);
        }
        else if (Input.GetKeyDown(KeyCode.J))
        {
            StartGame(GameMode.Client);
        }
    }

    private async void StartGame(GameMode mode)
    {
        _startRequested = true;
        _networkRunner.ProvideInput = true;

        SceneRef scene = SceneRef.FromIndex(
            SceneManager.GetActiveScene().buildIndex);

        var result = await _networkRunner.StartGame(
            new StartGameArgs()
            {
                GameMode = mode,
                SessionName = "ChaosFootballTest",
                PlayerCount = 4,
                Scene = scene,
                SceneManager = GetComponent<NetworkSceneManagerDefault>()
            });

        if (result.Ok)
        {
            Debug.Log($"Successfully connected as {mode}");
        }
        else
        {
            Debug.LogError($"Connection failed: {result.ShutdownReason}");
        }
    }
}