using UnityEngine;

public class GoalTrigger : MonoBehaviour
{
    [SerializeField] private string playerTag = "Player";

    public bool IsReached { get; private set; }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(playerTag))
        {
            return;
        }

        IsReached = true;
        Debug.Log("Goal reached");
    }
}
