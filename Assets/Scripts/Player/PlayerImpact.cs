using Fusion;
using UnityEngine;
using Fusion.Addons.Physics;

public class PlayerImpact : NetworkBehaviour
{
    [SerializeField] private float deceleration = 20f;
    [SerializeField] private float maxImpactSpeed = 30f;
    
    [Networked] private int ImpactCount { get; set; }
    [Networked] public Vector3 ImpactVelocity { get; private set; }
    [Networked] private TickTimer StunTimer { get; set; }

    public bool IsStunned => !StunTimer.ExpiredOrNotRunning(Runner);
    
    private int _lastImpactCount;
    private PlayerRagdoll _playerRagdoll;
    private RunnerSimulatePhysics _physicsSimulator;

    private void Awake()
    {
        _playerRagdoll = GetComponent<PlayerRagdoll>();
    }

    public override void Spawned()
    {
        _lastImpactCount = ImpactCount;
        TrySubscribePhysics();
    }

    private void TrySubscribePhysics()
    {
        if (_physicsSimulator != null) return;

        if (Runner.TryGetComponent(out _physicsSimulator))
        {
            _physicsSimulator.OnBeforeSimulate += OnBeforeSimulate;
        }
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        if (_physicsSimulator != null)
        {
            _physicsSimulator.OnBeforeSimulate -= OnBeforeSimulate;
            _physicsSimulator = null;
        }
    }

    private void OnBeforeSimulate(NetworkRunner runner)
    {
        if (runner.IsResimulation) return;
        if (!_playerRagdoll.IsRagdoll) return;
        if (!IsStunned) return;

        _playerRagdoll.CorrectPosition(ImpactVelocity);
    }

    public void ApplyImpact(Vector3 velocity, float stunDuration)
    {
        if (!HasStateAuthority)
        {
            return;
        }
        
        velocity.y = 0f;
        ImpactVelocity += velocity;
        ImpactVelocity = Vector3.ClampMagnitude(ImpactVelocity, maxImpactSpeed);
        
        float remainingTime = StunTimer.RemainingTime(Runner) ?? 0f;

        StunTimer = TickTimer.CreateFromSeconds(Runner, Mathf.Max(remainingTime, stunDuration));
        ImpactCount++;

    }

    public void ProcessImpact()
    {
        ImpactVelocity = Vector3.MoveTowards(ImpactVelocity, Vector3.zero, deceleration * Runner.DeltaTime);
    }

    public void ResetImpact()
    {
        ImpactVelocity = Vector3.zero;
        StunTimer = TickTimer.None;
    }

    public override void Render()
    {
        TrySubscribePhysics();
        
        if (IsStunned)
        {
            if (!_playerRagdoll.IsRagdoll)
            {
                _playerRagdoll.EnableRagdoll();
            }
            if (ImpactCount != _lastImpactCount)
            {
                _playerRagdoll.ApplyImpact(ImpactVelocity);
                _lastImpactCount = ImpactCount;
            }
        }
        else
        {
            if (_playerRagdoll.IsRagdoll)
            {
                _playerRagdoll.DisableRagdoll();
            }
            _lastImpactCount = ImpactCount;
        }
    }
}