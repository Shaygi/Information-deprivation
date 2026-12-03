
using UnityEngine;

public class ZoneTrigger : MonoBehaviour
{
    [SerializeField] private ZoneType zoneType;
    [SerializeField] private string zoneId;
    [SerializeField] private string boundaryId;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        if (TelemetryManager.Instance == null)
            return;

        TelemetryManager.Instance.ZoneEntered(
            zoneType,
            zoneId,
            boundaryId
        );
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        if (TelemetryManager.Instance == null)
            return;

        TelemetryManager.Instance.ZoneExited(
            zoneType,
            zoneId,
            boundaryId
        );
    }
}
