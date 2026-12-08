using System;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;

public class PlayerDribble : NetworkBehaviour
{
    [SerializeField] private Ball ball;
    [SerializeField] private float acquireDistance = 1.2f;
    [SerializeField] private float releaseDistance = 1.8f;
    [SerializeField] private float maxDribbleImpulse = 2f;
    [SerializeField] private float minDribbleSpeed = 0.3f;
    [SerializeField] private float maxAcquireBallSpeed = 8f;
    [SerializeField] private float maxBallHeightDifference = 0.7f;

    [Header("Касания")]
    [SerializeField] private float strideLength = 1.4f;
    [SerializeField] private float leadWalk = 1.25f;
    [SerializeField] private float leadSprint = 1.25f;
    [SerializeField] private float walkSpeed = 5f;
    [SerializeField] private float sprintSpeed = 7f;

    private PlayerMovement _playerMovement;
    private Vector3 _playerVelocity;

    private float _lastTouchTime;

    public override void OnNetworkSpawn()
    {
       _playerMovement = GetComponent<PlayerMovement>();

        GameObject ballObject = GameObject.FindGameObjectWithTag("Ball");
        if (!ballObject || !_playerMovement)
        {
            return;
        }
        
        ball = ballObject.GetComponent<Ball>();
    }

    private float _logTimer;
    private const float _logInterval = 0.2f;

    private void Update()
    {
        if (IsOwner && !IsServer)
        {
            _logTimer += Time.deltaTime;
            if (_logTimer >= _logInterval)
            {
                _logTimer = 0f;

                Vector3 toball = ball.transform.position - transform.position;
                Vector3 moveDirection = _playerMovement.MoveVelocity.normalized;
                Debug.Log($"Dot: {Vector3.Dot(toball, moveDirection)}");
            }
        }
    }

    private void FixedUpdate()
    {
        if (!IsServer || !IsSpawned || !ball || !_playerMovement)
        {
            return;
        }

        _playerVelocity = _playerMovement.MoveVelocity;
        _playerVelocity.y = 0f;
       

        Vector3 toBall = ball.Position - transform.position;
        toBall.y = 0;

        if (ball.HasPossessor)
        {
            if (ball.PossessorClientId != OwnerClientId)
            {
                return;
            }

            if (toBall.magnitude > releaseDistance || Mathf.Abs(ball.Position.y - transform.position.y) > maxBallHeightDifference)
            {
                ball.ReleasePossession();
                return;
            }

            float speed = _playerVelocity.magnitude;
            
            if (speed < minDribbleSpeed)
            {
                return;
            }

            float touchInterval = Mathf.Clamp(strideLength / speed, 0.15f, 0.4f);
            if (Time.fixedTime - _lastTouchTime < touchInterval)
            {
                return;
            }

            if (toBall.magnitude > acquireDistance)
            {
                return;
            }
    
            
            
            Vector3 moveDirection = _playerVelocity / speed;
            if (Vector3.Dot(moveDirection, toBall.normalized) < -0.2f)
            {
                return;
            }
            float leadFactor = Mathf.Lerp(leadWalk, leadSprint, Mathf.InverseLerp(walkSpeed, sprintSpeed, speed));
            Vector3 targetVelocity = moveDirection * (speed * leadFactor);

            Vector3 velocityError = targetVelocity - ball.Velocity;
            velocityError.y = 0f;

            Vector3 impulse = velocityError * ball.Mass;
            impulse = Vector3.ClampMagnitude(impulse, maxDribbleImpulse);

            if (ball.TryDribbleTouch(OwnerClientId, impulse))
            {
                Debug.Log($"PlayerSpeed: {speed}, targetBallVelocity: {targetVelocity.magnitude}, currentBallSpeed: {ball.Velocity.magnitude},\n impulse: {impulse.magnitude}, TimeBetweenTouches: {Time.fixedTime-_lastTouchTime}");
                _lastTouchTime = Time.fixedTime;
            }
            return;
        }

        if (toBall.sqrMagnitude > acquireDistance * acquireDistance)
        {
            return;
        }

        Vector3 forward = transform.forward;
        forward.y = 0f;
        forward.Normalize();

        float dot = Vector3.Dot(forward, toBall.normalized);
        if (dot < 0.3f)
        {
            return;
        }

        if (ball.Velocity.magnitude > maxAcquireBallSpeed || Mathf.Abs(ball.Position.y - transform.position.y) > maxBallHeightDifference)
        {
            return;
        }

        if (ball.TryAquirePossession(OwnerClientId))
        {
            _lastTouchTime = float.NegativeInfinity;
        }
    }
}