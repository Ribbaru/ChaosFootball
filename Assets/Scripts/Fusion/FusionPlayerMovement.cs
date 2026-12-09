using Fusion;
using UnityEngine;
public class FusionPlayerMovement : NetworkBehaviour
{
   [SerializeField] private float moveSpeed = 5f;

   public override void FixedUpdateNetwork()
   {
       if (!GetInput<FusionInputData>(out FusionInputData inputData))
       {
           return;
       }

       Vector2 clampedDirection = Vector2.ClampMagnitude(inputData.Direction,1f);
       Vector3 direction = new Vector3(clampedDirection.x, 0f, clampedDirection.y);
       Vector3 displacement = direction * moveSpeed * Runner.DeltaTime;
       transform.position += displacement;
   }
}
