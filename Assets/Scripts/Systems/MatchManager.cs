using Unity.Netcode;
using UnityEngine;

public enum GameState
{
    proceed,
    ended,
    redWin,
    blueWin,
    Tie,
}

public class MatchManager : NetworkBehaviour
{
    [SerializeField] private int matchDuration = 240;
    [SerializeField] private MatchUI matchUI;
    [SerializeField] Ball _ball;
    
    private readonly  NetworkVariable<int> _redScore = new(0); 
    private readonly NetworkVariable<int> _blueScore = new(0);
    
    private readonly NetworkVariable<GameState> matchState  =  new(GameState.proceed);
    private readonly NetworkVariable<int> _timeRemaining = new(0);
    
    private float _timerAccumulator;
    
    public override void OnNetworkSpawn()
    {
        if (IsServer) _timeRemaining.Value = matchDuration;
        if (!IsClient) return;
        _timeRemaining.OnValueChanged += HandleTimeChanged;
        _redScore.OnValueChanged += HandleRedScoreChanged;
        _blueScore.OnValueChanged += HandleBlueScoreChanged;
        matchState.OnValueChanged += HandleMatchStateChanged;
        
        
        matchUI.UpdateBlueScore(_blueScore.Value);
        matchUI.UpdateRedScore(_redScore.Value);
        matchUI.UpdateTimer(_timeRemaining.Value);
        UpdateMatchStateUI(matchState.Value);
    }

    public override void OnNetworkDespawn()
    {
        _timeRemaining.OnValueChanged -= HandleTimeChanged;
        _redScore.OnValueChanged -= HandleRedScoreChanged;
        _blueScore.OnValueChanged -= HandleBlueScoreChanged;
        matchState.OnValueChanged -= HandleMatchStateChanged;
    }

    private void Update()
    {
        if (IsServer && IsSpawned && matchState.Value == GameState.proceed)
        {
            _timerAccumulator += Time.deltaTime;
            
            if (_timerAccumulator >= 1f)
            {
                int elapsedSeconds = Mathf.FloorToInt(_timerAccumulator);
                
                _timerAccumulator -= elapsedSeconds;
                _timeRemaining.Value = Mathf.Max(0, _timeRemaining.Value - elapsedSeconds); 
                
                if(_timeRemaining.Value == 0)
                {
                    DetermineWinner();
                }
            }
        }
    }

    private void DetermineWinner()
    {
        if (_redScore.Value > _blueScore.Value)
        {
            matchState.Value = GameState.redWin;
        }
        else if (_blueScore.Value > _redScore.Value)
        {
            matchState.Value = GameState.blueWin;
        }
        else
        {
            matchState.Value = GameState.Tie;
        }
    }
    
    public void AddScore(Teams team)
    {
        if (!IsServer || matchState.Value != GameState.proceed || !IsSpawned) return;
        
        if (team == Teams.Blue) _blueScore.Value++;
        else if (team == Teams.Red) _redScore.Value++;
        
        if(_ball == null) return;
        _ball.ResetToCenter();
    }

    private void UpdateMatchStateUI(GameState state)
    {
        if (state == GameState.redWin || state == GameState.blueWin || state == GameState.Tie)
        {
            matchUI.ShowEndPanel(_redScore.Value, _blueScore.Value, state);
        }
    }
    
    private void HandleTimeChanged(int previousValue, int newValue) 
    {
        matchUI.UpdateTimer(newValue);
    }
    private void HandleRedScoreChanged(int previousValue, int newValue)
    {
        matchUI.UpdateRedScore(newValue);
    }
    private void HandleBlueScoreChanged(int previousValue, int newValue) 
    {
        matchUI.UpdateBlueScore(newValue);
    }
    private void HandleMatchStateChanged(GameState previousValue, GameState newValue)
    {
        UpdateMatchStateUI(newValue);
    }
}
