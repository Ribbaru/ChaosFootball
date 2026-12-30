using System;
using Fusion;
using UnityEngine;

public class MatchManager : NetworkBehaviour
{
    [Header("Match Settings")]
    [SerializeField] private float matchDuration = 300f;
    [SerializeField] private float countdownDuration = 3f;
    [SerializeField] private float celebrationDuration = 5f;
    [SerializeField] private float reconnectDuration = 30f;
    [SerializeField] private Spawner spawner;

    [Networked, OnChangedRender(nameof(OnStateChanged))]
    public MatchState State { get; private set; }
    [Networked, OnChangedRender(nameof(OnScoreChanged))]
    public int RedScore { get; private set; }
    [Networked, OnChangedRender(nameof(OnScoreChanged))]
    public int BlueScore { get; private set; }
    [Networked] public TickTimer MatchTimer { get; private set; }
    [Networked] public TickTimer StateTimer { get; private set; }
    [Networked] public int RemainingMatchTicks { get; private set; }

    public event Action<int, int> ScoreChanged;
    public event Action<MatchState> StateChanged;
    private bool _readySent;

    public override void Spawned()
    {
        _readySent = false;
        if (!HasStateAuthority) return;
        State = MatchState.WaitingForPlayers;
        RedScore = BlueScore = 0;
        MatchTimer = StateTimer = TickTimer.None;
        RemainingMatchTicks = Mathf.RoundToInt(matchDuration / Runner.DeltaTime);
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority) return;
        switch (State)
        {
            case MatchState.WaitingForPlayers:
                if (spawner.AreAllPlayersReady()) StartCountdown();
                break;
            case MatchState.Countdown:
                if (!spawner.AreAllPlayersReady())
                {
                    StateTimer = TickTimer.None;
                    State = MatchState.WaitingForPlayers;
                    break;
                }
                if (StateTimer.Expired(Runner)) StartPlaying();
                break;
            case MatchState.Playing:
                if (MatchTimer.Expired(Runner)) FinishMatch();
                break;
            case MatchState.GoalCelebration:
                if (StateTimer.Expired(Runner)) StartCountdown();
                break;
            case MatchState.WaitingForReconnect:
            case MatchState.Finished:
                break;
        }
    }

    public override void Render()
    {
        if (_readySent || !spawner.IsSceneLoaded) return;
        if (!Runner.TryGetPlayerObject(Runner.LocalPlayer, out var character) ||
            character == null || !character.IsValid) return;
        RPC_PlayerReady();
        _readySent = true;
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority, HostMode = RpcHostMode.SourceIsHostPlayer)]
    public void RPC_PlayerReady(RpcInfo info = default)
    {
        spawner.SetPlayerReady(info.Source);
    }

    private void OnStateChanged() => StateChanged?.Invoke(State);
    private void OnScoreChanged() => ScoreChanged?.Invoke(RedScore, BlueScore);

    // goalTeam — команда, чьи ворота пересёк мяч.
    public void RegisterGoal(Teams goalTeam)
    {
        if (Object == null || !Object.IsValid || !HasStateAuthority) return;
        if (State != MatchState.Playing || !MatchTimer.IsRunning || MatchTimer.Expired(Runner)) return;

        if (goalTeam == Teams.Red) BlueScore++;
        else if (goalTeam == Teams.Blue) RedScore++;
        else return;

        RemainingMatchTicks = Mathf.Max(0, MatchTimer.RemainingTicks(Runner) ?? 0);
        MatchTimer = TickTimer.None;
        State = MatchState.GoalCelebration;
        StateTimer = TickTimer.CreateFromSeconds(Runner, celebrationDuration);
        spawner.SetControls(true, false);
        Debug.Log($"Гол! {RedScore}:{BlueScore}. Осталось тиков {RemainingMatchTicks}");
    }

    // Общая точка входа для первого розыгрыша и всех последующих.
    private void StartCountdown()
    {
        if (!spawner.ResetForKickoff(Runner)) return;
        State = MatchState.Countdown;
        StateTimer = TickTimer.CreateFromSeconds(Runner, countdownDuration);
    }

    private void StartPlaying()
    {
        if (RemainingMatchTicks <= 0)
        {
            FinishMatch();
            return;
        }
        State = MatchState.Playing;
        StateTimer = TickTimer.None;
        MatchTimer = TickTimer.CreateFromTicks(Runner, RemainingMatchTicks);
        spawner.SetControls(true, true);
    }

    private void FinishMatch()
    {
        State = MatchState.Finished;
        MatchTimer = StateTimer = TickTimer.None;
        RemainingMatchTicks = 0;
        spawner.SetControls(false, false);
    }
}
