using System;
using UnityEngine;

public class GoalTrigger : MonoBehaviour
{
    [SerializeField] private Teams goalTeam;
    [SerializeField] private MatchManager  matchManager;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Ball"))
        {
            if (goalTeam == Teams.Blue)
            {
                matchManager.AddScore(Teams.Red);
            }
            else if (goalTeam == Teams.Red)
            {
                matchManager.AddScore(Teams.Blue);
            }
        }
    }
}   
