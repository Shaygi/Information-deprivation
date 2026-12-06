
using UnityEngine;

public class PracticeGoalTrigger : MonoBehaviour
{
    private bool hasBeenTriggered;

    private void OnTriggerEnter(Collider other)
    {
        if (hasBeenTriggered)
            return;

        if (!other.CompareTag("Player"))
            return;

        ConditionManager conditionManager =
            FindFirstObjectByType<ConditionManager>();

        if (conditionManager == null)
        {
            Debug.LogError(
                "PracticeGoalTrigger: ConditionManager wurde nicht gefunden."
            );
            return;
        }

        hasBeenTriggered = true;

        conditionManager.StartExperimentFromPractice();
    }
}
