using UnityEngine;

public class GoalTrigger : MonoBehaviour
{
    [SerializeField] private Teams goalTeam;
    [SerializeField] private MatchManager matchManager;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Ball"))
        {
            matchManager.RegisterGoal(goalTeam);
        }
    }
}