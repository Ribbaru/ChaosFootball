using Fusion;
using Fusion.Addons.SimpleKCC;
using UnityEngine;

public class PlayerDribble : NetworkBehaviour
{
    [SerializeField] private float acquireDistance = 1.2f;
    [SerializeField] private float minDribbleDistance = 0.65f;
    [SerializeField] private float maxDribbleImpulse = 2f;
    [SerializeField] private float minDribbleSpeed = 0.3f;
    [SerializeField] private float maxAcquireBallSpeed = 8f;
    [SerializeField] private float maxBallHeightDifference = 0.7f;
    [SerializeField] private float maxLeadFactor = 1.25f;

    [Header("Касания")]
    [SerializeField] private float strideLength = 1.4f;
    [SerializeField, Range(0f,1f)]
    private float lookInfluence = 0.7f;
    [SerializeField, Range(-1f, 1f)]
    private float minDribbleDot = 0.3f;

    private SimpleKCC _kcc;
    private Player _player;
    
    private float speedFactor;
    private float distanceFactor;

    [Networked] private TickTimer _touchTimer  { get; set; }

    private void Awake()
    {
        _player = GetComponent<Player>();
        _kcc = GetComponent<SimpleKCC>();
    }
    
    public bool TryGetDribbleVelocityChange(Vector3 ballPosition, Vector3 ballVelocity, float ballMass, out Vector3 velocityChange)
    {
        velocityChange = Vector3.zero;
       
        if (!_kcc.IsGrounded || !_touchTimer.ExpiredOrNotRunning(Runner))
        {
            return false;
        }
        
        Vector3 playerVelocity = _kcc.RealVelocity;
        playerVelocity.y = 0f;
        
        float speed = playerVelocity.magnitude;
        
        if (speed < minDribbleSpeed)
        {
            return false;
        }
        
        Vector3 toBall = ballPosition - _kcc.Position;
        toBall.y = 0;
        float distance = toBall.magnitude;
        
        if (toBall.sqrMagnitude > acquireDistance * acquireDistance)
        {
            return false;
        }
        if (ballVelocity.magnitude > maxAcquireBallSpeed || Mathf.Abs(ballPosition.y - _kcc.Position.y) > maxBallHeightDifference)
        {
            return false;
        }
        Vector3 lookDirection = _kcc.TransformRotation * Vector3.forward;
        Vector3 moveDirection = playerVelocity / speed;
        
        Vector3 dribbleDirection = Vector3.Lerp(moveDirection, lookDirection, lookInfluence).normalized;
        
        float ballDot = Vector3.Dot(lookDirection, toBall.normalized);

        if (ballDot < minDribbleDot)
        {
            return false;
        }
        float movementDot = Vector3.Dot(moveDirection, lookDirection);

        if (movementDot < -0.3f)
        {
            return false;
        }
        speedFactor = Mathf.InverseLerp(0f, _player.SprintSpeed,speed);
        float distanceFactor = Mathf.InverseLerp(acquireDistance, minDribbleDistance, distance);
        float combinedFactor = speedFactor * distanceFactor;

        float leadFactor = Mathf.Lerp(1f, maxLeadFactor, combinedFactor);
        Vector3 targetVelocity = dribbleDirection * (speed * leadFactor); 
        
        float touchInterval = Mathf.Clamp(strideLength / speed, 0.15f, 0.4f);
        Vector3 velocityError = targetVelocity - ballVelocity;
        velocityError.y = 0f;

        Vector3 impulse = velocityError * ballMass;
        impulse = Vector3.ClampMagnitude(impulse, maxDribbleImpulse);
        
        velocityChange = impulse / ballMass;
        if (velocityChange.sqrMagnitude < 0.000001f)
        {
            return false;
        }
        _touchTimer = TickTimer.CreateFromSeconds(Runner, touchInterval);
        return true;
    }
    
}