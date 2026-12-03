using UnityEngine;

public class LandmarkManager : MonoBehaviour
{
    [Header("Landmark Parent")]
    [SerializeField] private GameObject landmarksParent;

    public void SetLandmarksVisible(bool visible)
    {
        if (landmarksParent == null)
        {
            Debug.LogError("Landmarks Parent wurde nicht zugewiesen");
            return;
        }

        landmarksParent.SetActive(visible);
    }
}
