using UnityEngine;

public class DogHearing : MonoBehaviour
{
    [Header("Hearing Settings")]
    [SerializeField, Min(0f)]
    private float hearingMultiplier = 1f;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    public bool HasHeardNoise { get; private set; }
    public Vector3 LastHeardPosition { get; private set; }

    public void HearNoise(
        Vector3 noisePosition,
        float noiseRadius)
    {
        if (!isActiveAndEnabled || noiseRadius <= 0f)
            return;

        float effectiveRadius =
            noiseRadius * hearingMultiplier;

        if (effectiveRadius <= 0f)
            return;

        float distance = Vector3.Distance(
            transform.position,
            noisePosition
        );

        if (distance > effectiveRadius)
            return;

        LastHeardPosition = noisePosition;
        HasHeardNoise = true;

        if (showDebugLogs)
        {
            Debug.Log(
                "[DogHearing] Bruit entendu : " +
                noisePosition +
                " | Rayon : " + effectiveRadius,
                this
            );
        }
    }

    public void ClearNoise()
    {
        HasHeardNoise = false;
    }

    private void OnDisable()
    {
        ClearNoise();
    }
}