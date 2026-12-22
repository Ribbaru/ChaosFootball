using Fusion;
using UnityEngine;
using UnityEngine.UIElements;

public class Player : NetworkBehaviour
{
    [SerializeField] private float walkSpeed = 5f;
    [SerializeField] private float runSpeed = 7f;
    [SerializeField] private float acceleration = 28f;
    [SerializeField] private float deceleration = 36f;
    [SerializeField] private float jumpCooldown = 2f;
    
    [Networked] private NetworkButtons _previousButtons { get; set; }
    [Networked] private TickTimer _jumpTimer { get; set; }

    private Rigidbody _rb;
   
    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
    }
    
    public override void FixedUpdateNetwork()
    {
        if (!GetInput(out NetworkInputData data)) return;
        Rotate(data);
        Move(data);
        
        if (data.buttons.WasPressed(_previousButtons,PlayerButtons.Jump))
        {
            TryJump();
        }
        _previousButtons = data.buttons;
    }

    private void Rotate(NetworkInputData data)
    {
        _rb.rotation = Quaternion.Euler(0f, data.lookRotation.x, 0f);
    }
    private void Move(NetworkInputData data)
    {
        float moveSpeed = data.buttons.IsSet(PlayerButtons.Sprint) ? runSpeed : walkSpeed;
        
        Vector3 direction = Vector3.ClampMagnitude(data.direction, 1f);
        direction = _rb.rotation * direction;
        
        Vector3 velocity = _rb.linearVelocity;
        Vector3 targetVelocity = direction * moveSpeed;
        targetVelocity.y = velocity.y;

        float rate = direction.sqrMagnitude > 0f ? acceleration : deceleration;

        _rb.linearVelocity = Vector3.MoveTowards(velocity, targetVelocity, rate * Runner.DeltaTime);
    }

    private void TryJump()
    {
        if (!_jumpTimer.ExpiredOrNotRunning(Runner))
        {
            return;
        }
        _jumpTimer = TickTimer.CreateFromSeconds(Runner, jumpCooldown);
        Debug.Log("Jump");
    }
}
