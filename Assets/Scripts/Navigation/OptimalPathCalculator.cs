using UnityEngine;
using UnityEngine.AI;

public class OptimalPathCalculator : MonoBehaviour
{
    [Header("Path Positions")]
    [SerializeField] private Transform startPoint;
    [SerializeField] private Transform goalPoint;

    [Header("NavMesh Settings")]
    [SerializeField] private float sampleDistance = 2f;

    public float OptimalDistance { get; private set; }

    public bool CalculateOptimalDistance()
    {
        if (startPoint == null || goalPoint == null)
        {
            Debug.LogError("Start- oder Zielposition fehlt.");
            return false;
        }

        if (!NavMesh.SamplePosition(
            startPoint.position,
            out NavMeshHit startHit,
            sampleDistance,
            NavMesh.AllAreas))
        {
            Debug.LogError("Startposition liegt nicht nahe genug am NavMesh.");
            return false;
        }

        if (!NavMesh.SamplePosition(
            goalPoint.position,
            out NavMeshHit goalHit,
            sampleDistance,
            NavMesh.AllAreas))
        {
            Debug.LogError("Zielposition liegt nicht nahe genug am NavMesh.");
            return false;
        }

        NavMeshPath path = new NavMeshPath();

        bool pathFound = NavMesh.CalculatePath(
            startHit.position,
            goalHit.position,
            NavMesh.AllAreas,
            path
        );

        if (!pathFound || path.status != NavMeshPathStatus.PathComplete)
        {
            Debug.LogError("Kein vollständiger NavMesh-Pfad zwischen Start und Ziel gefunden.");
            return false;
        }

        float distance = 0f;
        Vector3[] corners = path.corners;

        for (int i = 1; i < corners.Length; i++)
        {
            distance += Vector3.Distance(
                corners[i - 1],
                corners[i]
            );
        }

        OptimalDistance = distance;

        Debug.Log($"Optimale Wegstrecke: {OptimalDistance:F2} Meter");

        return true;
    }

    private void OnDrawGizmosSelected()
    {
        if (startPoint == null || goalPoint == null)
            return;

        Gizmos.color = Color.green;
        Gizmos.DrawSphere(startPoint.position, 0.2f);

        Gizmos.color = Color.red;
        Gizmos.DrawSphere(goalPoint.position, 0.2f);
    }
}