using Unity.Netcode;
using UnityEngine;

public class PlayerBallControl : NetworkBehaviour
{
    private Rigidbody _ball;
    [SerializeField] private Transform controlPoint;
    [SerializeField] private float controlDistance = 1f;
    [SerializeField] private float contorlForce = 0.8f;
    [SerializeField] private float positionCorrection = 0.2f;
    
    Vector3 _prevPos;
   

    public override void OnNetworkSpawn()
    {
        if(!IsServer) return;
        GameObject ballObject = GameObject.FindGameObjectWithTag("Ball");
        if (ballObject == null)
            return;
        _ball = ballObject.GetComponent<Rigidbody>();
        _prevPos = controlPoint.position;
    }

    private void FixedUpdate()
    {
        if (!IsSpawned || !IsServer || _ball == null)
            return;
        
        Vector3 deltaPos = controlPoint.position - _prevPos;
        Vector3 controlVelocity = deltaPos / Time.fixedDeltaTime;
        controlVelocity.y = 0f;
        
        Vector3 toBall = _ball.position - transform.position;
        toBall.y = 0f;
        
        _prevPos = controlPoint.position;
        
        if (toBall.magnitude > controlDistance)
            return;

        Vector3 forward = transform.forward;
        forward.y = 0f;
        forward.Normalize();

        float dot = Vector3.Dot(forward, toBall.normalized);

        if (dot <= -0.2f)
            return;
        
        Vector3 direction = controlPoint.position - _ball.position;
        direction.y = 0f;
        Vector3 targetVelocity = controlVelocity + positionCorrection * direction;
        
        Vector3 ballVelocity = _ball.linearVelocity;
        ballVelocity.y = 0f;
        
        Vector3 errorVelocity = targetVelocity - ballVelocity;
        errorVelocity.y = 0f;
        _ball.AddForce(errorVelocity*contorlForce, ForceMode.Acceleration);
    }
    
}
