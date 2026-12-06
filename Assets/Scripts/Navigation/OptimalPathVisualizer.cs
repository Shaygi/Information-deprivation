using UnityEngine;
using UnityEngine.AI;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class OptimalPathVisualizer : MonoBehaviour
{
    [Header("Path Positions")]
    [SerializeField] private Transform startPoint;
    [SerializeField] private Transform goalPoint;

    [Header("Visualization")]
    [SerializeField] private Color pathColor = Color.green;
    [SerializeField] private float lineWidth = 0.12f;
    [SerializeField] private float sampleDistance = 1f;

    private NavMeshPath calculatedPath;
    private float calculatedDistance;
    private bool pathValid;

    private void Start()
    {
        CalculatePath();
    }

    private void CalculatePath()
    {
        calculatedPath = new NavMeshPath();
        calculatedDistance = 0f;
        pathValid = false;

        if (startPoint == null || goalPoint == null)
        {
            Debug.LogError(
                "OptimalPathVisualizer: Start- oder Zielposition fehlt."
            );
            return;
        }

        if (!NavMesh.SamplePosition(
            startPoint.position,
            out NavMeshHit startHit,
            sampleDistance,
            NavMesh.AllAreas))
        {
            Debug.LogError("Startposition liegt nicht auf dem NavMesh.");
            return;
        }

        if (!NavMesh.SamplePosition(
            goalPoint.position,
            out NavMeshHit goalHit,
            sampleDistance,
            NavMesh.AllAreas))
        {
            Debug.LogError("Zielposition liegt nicht auf dem NavMesh.");
            return;
        }

        bool success = NavMesh.CalculatePath(
            startHit.position,
            goalHit.position,
            NavMesh.AllAreas,
            calculatedPath
        );

        if (!success ||
            calculatedPath.status != NavMeshPathStatus.PathComplete)
        {
            Debug.LogError("Kein vollständiger NavMesh-Pfad gefunden.");
            return;
        }

        Vector3[] corners = calculatedPath.corners;

        for (int i = 1; i < corners.Length; i++)
        {
            calculatedDistance += Vector3.Distance(
                corners[i - 1],
                corners[i]
            );
        }

        pathValid = true;

        Debug.Log(
            $"OptimalPathVisualizer: Optimale Wegstrecke = " +
            $"{calculatedDistance:F2} m"
        );
    }

    private void OnDrawGizmos()
    {
        if (!pathValid || calculatedPath == null)
            return;

        Vector3[] corners = calculatedPath.corners;

        Gizmos.color = pathColor;

        for (int i = 1; i < corners.Length; i++)
        {
            Gizmos.DrawLine(
                corners[i - 1],
                corners[i]
            );

            Gizmos.DrawSphere(
                corners[i],
                lineWidth * 1.5f
            );
        }

        if (corners.Length > 0)
        {
            Gizmos.DrawSphere(corners[0], 0.2f);
            Gizmos.DrawSphere(corners[corners.Length - 1], 0.2f);
        }

#if UNITY_EDITOR
        Handles.Label(
            corners[0] + Vector3.up * 1.5f,
            $"Optimal Path: {calculatedDistance:F2} m"
        );
#endif
    }
}
