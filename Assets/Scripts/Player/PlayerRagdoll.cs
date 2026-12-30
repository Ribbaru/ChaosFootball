using UnityEngine;

public class PlayerRagdoll : MonoBehaviour
{
    [SerializeField] private Transform visual;
    [SerializeField] private Animator animator;

    [Header("Воздействие")]
    [SerializeField] private Rigidbody head;
    [SerializeField] private float headForce = 5f;
    [SerializeField] private float upwardForce = 3f;
    [SerializeField] private float rotationForce = 4f;
    [Header("Коррекция положения")]
    [SerializeField] private Rigidbody hips;
    [SerializeField, Min(0f)] private float followStrength = 6f;
    [SerializeField, Min(0f)] private float maxCorrectionSpeed = 10f;
    
    private Rigidbody[] _ragdollBodies;
    
    public bool IsRagdoll { get; private set; }

    private void Awake()
    {
        _ragdollBodies = visual.GetComponentsInChildren<Rigidbody>(true);
        DisableRagdoll();
    }

    [ContextMenu("Enable Ragdoll")]
    public void EnableRagdoll()
    {
        if (IsRagdoll)
        {
            return;
        }
        IsRagdoll = true;
        animator.enabled = false;
        foreach (Rigidbody rb in _ragdollBodies)
        {
            rb.isKinematic = false;
            rb.detectCollisions = true;
        }
        
    }
    [ContextMenu("Disable Ragdoll")]
    public void DisableRagdoll()
    {
        IsRagdoll = false;

        foreach (Rigidbody rb in _ragdollBodies)
        {
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            rb.detectCollisions = false;
            rb.isKinematic = true;
        }
        animator.enabled = true;
    }
    
    public void ApplyImpact(Vector3 velocity)
    {
        if (!IsRagdoll)
        {
            return;
        }
        Vector3 direction = velocity.normalized;
        
        Vector3 launchVelocity = velocity + Vector3.up * upwardForce;
        
        foreach (Rigidbody rb in _ragdollBodies)
        {
            rb.linearVelocity = launchVelocity;
        }

        head.AddForce(direction * headForce, ForceMode.Impulse);

        Vector3 rotationAxis = Vector3.Cross(Vector3.up, direction);

        head.AddTorque(rotationAxis * rotationForce, ForceMode.Impulse);
    }
    public void CorrectPosition(Vector3 impactVelocity)
    {
        if (!IsRagdoll)
        {
            return;
        }
        
        Vector3 positionError = transform.position - hips.position;
        
        positionError.y = 0;

        Vector3 correctionVelocity = positionError * followStrength;

        correctionVelocity = Vector3.ClampMagnitude(correctionVelocity, maxCorrectionSpeed);
        Vector3 targetVelocity = impactVelocity + correctionVelocity;

        Vector3 currentVelocity  = hips.linearVelocity;

        Vector3 velocityChange = targetVelocity - currentVelocity;

        velocityChange.y = 0;
  
        foreach (Rigidbody rb in  _ragdollBodies)
        {
            rb.AddForce(velocityChange, ForceMode.VelocityChange);
        }
    }
}