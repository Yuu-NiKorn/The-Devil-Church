using UnityEngine;

public class SearchRoom : MonoBehaviour
{
    [SerializeField] private Transform[] searchPoints;
    public Transform[] SearchPoints => searchPoints;

    private void OnDrawGizmosSelected()
    {
        if (searchPoints == null) return;
        Gizmos.color = Color.cyan;
        foreach (Transform point in searchPoints)
        {
            if (point == null) continue;
            Gizmos.DrawWireSphere(point.position, 0.3f);
            Gizmos.DrawLine(transform.position, point.position);
        }
    }
}
