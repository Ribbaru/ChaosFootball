using System;
using Fusion;
using Fusion.Addons.SimpleKCC;
using UnityEngine;

public class PlayerKick : NetworkBehaviour
{
    [SerializeField] private float kickDistance = 2f;
    [SerializeField] private float minForce = 2f;
    [SerializeField] private float maxForce = 12f;
    [SerializeField] private float maxLift = 0.5f;
    [SerializeField, Min(0.01f)]
    private float chargeDuration = 0.3f;
    [SerializeField, Range(-1f, 1f)]
    private float minKickDot = 0.8f;
    
    private SimpleKCC  _kcc;

    [Networked] public float KickCharge { get; private set; }
    [Networked] public bool KickRequested { get; private set; }
    [Networked] public NetworkBool IsCharging { get; private set; }
    
    private void Awake()
    {
        _kcc = GetComponent<SimpleKCC>();
    }

    public void Charge()
    {
        KickCharge = Mathf.Clamp01(KickCharge + Runner.DeltaTime / chargeDuration);
    }
    public void SetCharging(bool value)
    {
        IsCharging = value;
    }
    public void RequestKick()
    {
        KickRequested = true;
    }
    public void ResetKick()
    {
        KickRequested = false;
        KickCharge = 0f;
        IsCharging = false;
    }
    public bool TryGetKickVelocityChange(Vector3 ballPosition, float ballMass, out Vector3 velocityChange)
    {
        velocityChange = Vector3.zero;
        if (!KickRequested)
        {
            return false;
        }
        Vector3 toBall = ballPosition - _kcc.Position;
        float distance = toBall.magnitude;

        if (distance > kickDistance)
        {
            return false;
        }
        Vector3 lookDirection = _kcc.TransformRotation * Vector3.forward;
        toBall.y = 0f;
        float dot = Vector3.Dot(lookDirection, toBall.normalized);
        if (dot < minKickDot)
        {
            return false;
        }
        float force = Mathf.Lerp(minForce, maxForce, KickCharge);
        float lift = maxLift * KickCharge;
        Vector3 kickDirection = (lookDirection + Vector3.up * lift).normalized;
        Vector3 impulse = kickDirection * force;
        velocityChange = impulse/ballMass;
        return true;
    }
}