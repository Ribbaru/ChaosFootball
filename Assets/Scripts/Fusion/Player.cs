using Fusion;
using UnityEngine;
using Fusion.Addons.SimpleKCC;

public class Player : NetworkBehaviour
{
    [SerializeField] private float walkSpeed = 5f;
    [SerializeField] private float runSpeed = 7f;
    [SerializeField] private float acceleration = 28f;
    [SerializeField] private float deceleration = 36f;
    [SerializeField] private float jumpForce = 7f;
    [SerializeField] private float jumpCooldown = 2f;
    
    [Networked] private NetworkButtons _previousButtons { get; set; }
    [Networked] private TickTimer _jumpTimer { get; set; }
    public float WalkSpeed => walkSpeed;
    public float SprintSpeed => runSpeed;
    
    private SimpleKCC _kcc;
    private PlayerKick _playerKick;

    [Networked] private Vector3 MoveVelocity { get; set; }
   
    private void Awake()
    {
        _kcc = GetComponent<SimpleKCC>();
        _playerKick = GetComponent<PlayerKick>();
    }
    
    public override void FixedUpdateNetwork()
    {
        if (!GetInput(out NetworkInputData data)) return;
        Rotate(data);
        Move(data);
        HandleKick(data);
        _previousButtons = data.buttons;
    }

    private void Rotate(NetworkInputData data)
    {
        _kcc.SetLookRotation(0f,data.lookRotation.x);
    }
    private void Move(NetworkInputData data)
    {
        float moveSpeed = data.buttons.IsSet(PlayerButtons.Sprint) ? runSpeed : walkSpeed;
        float jumpImpulse = 0f;
        Vector3 direction;
        direction = Vector3.ClampMagnitude(_kcc.TransformRotation * data.direction, 1f);
        Vector3 targetVelocity = direction * moveSpeed;
        
        float rate = direction.sqrMagnitude > 0f ? acceleration : deceleration;

        MoveVelocity = Vector3.MoveTowards(MoveVelocity, targetVelocity, rate * Runner.DeltaTime);
        if (data.buttons.WasPressed(_previousButtons, PlayerButtons.Jump) && _kcc.IsGrounded && 
            _jumpTimer.ExpiredOrNotRunning(Runner))
        {
            _jumpTimer = TickTimer.CreateFromSeconds(Runner, jumpCooldown);
            jumpImpulse = jumpForce;
        }
        _kcc.Move(MoveVelocity,jumpImpulse);
    }
    private void HandleKick(NetworkInputData data)
    {
        if (data.buttons.IsSet(PlayerButtons.Kick))
        {
            _playerKick.Charge();
        }

        if (data.buttons.WasReleased(_previousButtons, PlayerButtons.Kick))
        {
            _playerKick.RequestKick();
        }
    }
}
