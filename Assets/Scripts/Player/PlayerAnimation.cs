using Fusion;
using Fusion.Addons.SimpleKCC;
using UnityEngine;

public class PlayerAnimation : NetworkBehaviour
{
    [SerializeField] private Animator animator;
    private SimpleKCC _kcc;

    private void Awake()
    {
        _kcc = GetComponent<SimpleKCC>();
    }

    public override void Render()
    {
        Vector3 localVelocity = transform.InverseTransformDirection(_kcc.RealVelocity);
        animator.SetFloat("MoveX", localVelocity.x);
        animator.SetFloat("MoveZ", localVelocity.z);
    }
}
