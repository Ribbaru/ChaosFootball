using Fusion;
using Fusion.Addons.SimpleKCC;
using UnityEngine;

public class Player : NetworkBehaviour
{
    [SerializeField] private float walkSpeed = 5f;
    [SerializeField] private float runSpeed = 7f;
    [SerializeField] private float acceleration = 28f;
    [SerializeField] private float deceleration = 36f;
    [SerializeField] private float jumpForce = 7f;
    [SerializeField] private float jumpCooldown = 2f;

    [Header("Стамина")]
    [SerializeField, Min(1f)] private float maxStamina = 100f;
    [SerializeField] private float staminaDrain = 25f;
    [SerializeField] private float staminaRegen = 20f;
    [SerializeField] private float regenDelay = 1f;
    [SerializeField] private float minStaminaToSprint = 20f;

    [Networked] public NetworkBool CanMove { get; private set; }
    [Networked] public NetworkBool CanInteract { get; private set; }
    [Networked] private NetworkButtons _previousButtons { get; set; }
    [Networked] private TickTimer _jumpTimer { get; set; }
    [Networked] private float Stamina { get; set; }
    [Networked] private TickTimer _regenTimer { get; set; }
    [Networked] private NetworkBool _exhausted { get; set; }
    [Networked] private Vector3 MoveVelocity { get; set; }

    public float WalkSpeed => walkSpeed;
    public float SprintSpeed => runSpeed;
    public float Stamina01 => Stamina / maxStamina;

    private SimpleKCC _kcc;
    private PlayerKick _playerKick;
    private PlayerImpact _playerImpact;

    private void Awake()
    {
        _kcc = GetComponent<SimpleKCC>();
        _playerKick = GetComponent<PlayerKick>();
        _playerImpact = GetComponent<PlayerImpact>();
    }

    public override void Spawned()
    {
        if (!HasStateAuthority) return;
        CanMove = false;
        CanInteract = false;
        Stamina = maxStamina;
    }

    public void SetControls(bool move, bool interact)
    {
        if (!HasStateAuthority) return;
        CanMove = move;
        CanInteract = interact;
        if (!move) MoveVelocity = Vector3.zero;
        if (!interact)
        {
            _playerKick.SetCharging(false);
            _playerKick.ResetKick();
        }
    }

    public void ResetForKickoff(Vector3 position)
    {
        if (!HasStateAuthority) return;
        SetControls(false, false);
        Stamina = maxStamina;
        _exhausted = false;
        _regenTimer = TickTimer.None;
        _jumpTimer = TickTimer.None;
        // Сбрасываем в том числе скорость незавершённого прыжка.
        _kcc.ResetVelocity();
        _kcc.SetPosition(position);
        _playerImpact.ResetImpact();
        // Сохраняем угол взгляда. Следующий ввод всё равно содержит абсолютный yaw.
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority && !HasInputAuthority)
        {
            return;
        }

        bool hasInput = GetInput(out NetworkInputData data);
        if (hasInput)
        {
            HandleTestImpact(data);
        }

        bool stunned = _playerImpact.IsStunned;
        float jumpImpulse = 0f;
        
        if (hasInput && !stunned)
        {
            Rotate(data);
        }

        if (stunned || !CanMove)
        {
            MoveVelocity = Vector3.zero;
            UpdateStamina(data, false);
        }
        else if (hasInput)
        {
            jumpImpulse = CalculateMovement(data);
        }

        if (stunned || !CanInteract)
        {
            _playerKick.ResetKick();
        }
        else if (hasInput)
        {
            HandleKick(data);
        }

        ApplyMovement(jumpImpulse);

        _playerImpact.ProcessImpact();

        if (hasInput)
        {
            _previousButtons = data.buttons;
        }
    }

    private void HandleTestImpact(NetworkInputData data)
    {
        if (!HasStateAuthority) return;
        if (!CanInteract) return;

        if (data.buttons.WasPressed(_previousButtons, PlayerButtons.TestImpact))
        {
            Vector3 direction = _kcc.TransformRotation * Vector3.back;

            _playerImpact.ApplyImpact(direction * 15f, 2f);
        }
    }
    
    private void Rotate(NetworkInputData data)
    {
        _kcc.SetLookRotation(0f, data.lookRotation.x);
    }

    private void ApplyMovement(float  jumpImpulse)
    {
        Vector3 finalVelocity = MoveVelocity + _playerImpact.ImpactVelocity;
        
        _kcc.Move(finalVelocity, jumpImpulse);
    }

    private float CalculateMovement(NetworkInputData data)
    {
        Vector3 direction = Vector3.ClampMagnitude(_kcc.TransformRotation * data.direction, 1f);
        bool sprinting = UpdateStamina(data, direction.sqrMagnitude > 0f);
        Vector3 targetVelocity = direction * (sprinting ? runSpeed : walkSpeed);
        float rate = direction.sqrMagnitude > 0f ? acceleration : deceleration;
        MoveVelocity = Vector3.MoveTowards(MoveVelocity, targetVelocity, rate * Runner.DeltaTime);

        float jumpImpulse = 0f;
        if (data.buttons.WasPressed(_previousButtons, PlayerButtons.Jump) &&
            _kcc.IsGrounded && _jumpTimer.ExpiredOrNotRunning(Runner))
        {
            _jumpTimer = TickTimer.CreateFromSeconds(Runner, jumpCooldown);
            jumpImpulse = jumpForce;
        }

        return jumpImpulse;
    }

    private bool UpdateStamina(NetworkInputData data, bool isMoving)
    {
        bool sprinting = data.buttons.IsSet(PlayerButtons.Sprint) && isMoving && !_exhausted;
        if (sprinting)
        {
            Stamina = Mathf.Max(0f, Stamina - staminaDrain * Runner.DeltaTime);
            _regenTimer = TickTimer.CreateFromSeconds(Runner, regenDelay);
            if (Stamina <= 0f) _exhausted = true;
        }
        else if (_regenTimer.ExpiredOrNotRunning(Runner))
        {
            Stamina = Mathf.Min(maxStamina, Stamina + staminaRegen * Runner.DeltaTime);
            if (Stamina >= minStaminaToSprint) _exhausted = false;
        }
        return sprinting;
    }

    private void HandleKick(NetworkInputData data)
    {
        if (_playerKick.KickRequested) _playerKick.ResetKick();

        bool held = data.buttons.IsSet(PlayerButtons.Kick);
        bool wasCharging = _playerKick.IsCharging;
        bool pressed = data.buttons.WasPressed(_previousButtons, PlayerButtons.Kick);
        bool charging = held && (pressed || wasCharging);
        _playerKick.SetCharging(charging);
        if (charging) _playerKick.Charge();
        if (!held && wasCharging) _playerKick.RequestKick();
    }
}
