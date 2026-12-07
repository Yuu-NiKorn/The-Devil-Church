using UnityEngine;

[RequireComponent(typeof(DoorController))]
public class DoorNoise : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private DogHearing dogHearing;
    [SerializeField] private Transform noisePoint;

    [Header("Noise Settings")]
    [SerializeField] private bool enableDoorNoise = true;

    [SerializeField, Min(0f)]
    private float openingNoiseRadius = 5f;

    [SerializeField, Min(0f)]
    private float closingNoiseRadius = 8f;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = false;
    [SerializeField] private bool showGizmos = true;

    public void EmitOpeningNoise()
    {
        EmitNoise(openingNoiseRadius);
    }

    public void EmitClosingNoise()
    {
        EmitNoise(closingNoiseRadius);
    }

    private void EmitNoise(float radius)
    {
        if (!isActiveAndEnabled ||
            !enableDoorNoise ||
            radius <= 0f)
            return;

        Vector3 position = noisePoint != null
            ? noisePoint.position
            : transform.position;

        if (dogHearing != null)
            dogHearing.HearNoise(position, radius);

        if (showDebugLogs)
        {
            Debug.Log(
                "[DoorNoise] Bruit de porte : " + radius,
                this
            );
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (!showGizmos || !enableDoorNoise)
            return;

        Vector3 position = noisePoint != null
            ? noisePoint.position
            : transform.position;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(
            position,
            openingNoiseRadius
        );

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(
            position,
            closingNoiseRadius
        );
    }
}