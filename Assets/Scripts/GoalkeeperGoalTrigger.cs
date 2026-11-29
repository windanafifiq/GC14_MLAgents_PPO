
using UnityEngine;

public class GoalkeeperGoalTrigger : MonoBehaviour
{
    [SerializeField] private GoalkeeperAgent goalkeeper;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Ball"))
        {
            goalkeeper.OnGoalScored();
        }
    }
}
