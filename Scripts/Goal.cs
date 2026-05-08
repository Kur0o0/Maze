using Fusion;
using UnityEngine;

public class GoalDetector : NetworkBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        
        if (!HasStateAuthority) return;

        if (other.gameObject.name == "Goal")
        {
            Debug.Log($"🎉 Player {Object.InputAuthority.PlayerId} đã thắng!");

            Time.timeScale = 0f;

        }
    }
}