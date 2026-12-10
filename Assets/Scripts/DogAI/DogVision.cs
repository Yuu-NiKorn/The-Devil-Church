using UnityEngine;

public class DogVision : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform eyePoint;
    [SerializeField] private Transform player;

    [Header("Main Vision")]
    [SerializeField, Min(0.1f)]
    private float viewDistance = 12f;

    [SerializeField, Range(0f, 360f)]
    private float viewAngle = 110f;

    [SerializeField] private LayerMask obstacleLayers;

    [Header("Peripheral Vision")]
    [SerializeField] private bool usePeripheralVision = true;

    [SerializeField, Min(0.1f)]
    private float peripheralDistance = 6f;

    [SerializeField, Range(0f, 360f)]
    private float peripheralAngle = 150f;

    [SerializeField, Min(0.01f)]
    private float peripheralDetectionTime = 3f;

    [Header("Proximity Detection")]
    [SerializeField] private bool useProximityDetection = true;

    [SerializeField, Min(0.1f)]
    private float proximityRadius = 1.5f;

    [SerializeField, Min(0.01f)]
    private float proximityDetectionTime = 0.3f;

    [Header("Distance Detection")]
    [SerializeField] private bool useDistanceDetection = true;

    [SerializeField, Range(0.1f, 1f)]
    private float closeDetectionMultiplier = 0.35f;

    [SerializeField, Min(1f)]
    private float farDetectionMultiplier = 1.3f;

    [Header("Crouch Detection")]
    [SerializeField] private bool useCrouchDetection = true;
    [SerializeField] private KeyCode crouchKey = KeyCode.LeftControl;

    [SerializeField, Range(0.1f, 1f)]
    private float crouchVisibilityMultiplier = 0.5f;

    [Header("Candle Detection")]
    [SerializeField] private bool useCandleDetection = true;
    [SerializeField] private Light candleLight;

    [SerializeField, Range(1f, 3f)]
    private float candleVisibilityMultiplier = 1.5f;

    [Header("Detection Time")]
    [SerializeField, Min(0.01f)]
    private float detectionTime = 1.5f;

    [SerializeField, Min(0.01f)]
    private float detectionLossSpeed = 1.5f;

    [Header("Debug")]
    [SerializeField] private bool showGizmos = true;
    [SerializeField] private bool showDebugLogs = false;

    [Header("Under Table Protection")]
    [SerializeField] private bool protectUnderTables = true;
    [SerializeField] private PlayerLowClearance playerLowClearance;
    [SerializeField] private bool playerUnderCover;
    private bool previousCover;
    private CharacterController playerController;
    private PlayerCrouch playerCrouch;
    private float detectionProgress;

    private void Awake()
    {
        if (player == null) return;
        playerController = player.GetComponentInParent<CharacterController>();
        playerCrouch = player.GetComponentInParent<PlayerCrouch>();
    }

    private Vector3 GetPlayerTarget()
    {
        return playerController != null ? playerController.bounds.center : player.position + Vector3.up;
    }

    public bool IsPlayerUnderCover()
    {
        if (!protectUnderTables || player == null) return false;
        if (playerLowClearance == null)
            playerLowClearance = player.GetComponentInParent<PlayerLowClearance>();
        return playerLowClearance != null && playerLowClearance.IsHidden;
    }

    public bool CanSeePlayer { get; private set; }
    public float DetectionProgress => detectionProgress;

    public enum VisionZone
    {
        None,
        Main,
        Peripheral,
        Proximity
    }

    public VisionZone CurrentVisionZone { get; private set; }

    private void Update()
    {
        VisionZone previousZone = CurrentVisionZone;

        playerUnderCover = IsPlayerUnderCover();
        if (showDebugLogs && previousCover != playerUnderCover)
            Debug.Log("[DogVision] Under cover: " + playerUnderCover, this);
        previousCover = playerUnderCover;
        if (playerUnderCover)
        {
            detectionProgress = 0f;
            CanSeePlayer = false;
            CurrentVisionZone = VisionZone.None;
            return;
        }

        CurrentVisionZone = GetVisionZone(
            out float currentDetectionTime
        );

        if (CurrentVisionZone != VisionZone.None)
        {
            detectionProgress += Time.deltaTime /
                Mathf.Max(0.01f, currentDetectionTime);
        }
        else
        {
            detectionProgress -=
                Time.deltaTime * detectionLossSpeed;
        }

        detectionProgress = Mathf.Clamp01(detectionProgress);

        CanSeePlayer = detectionProgress >= 1f;

        if (showDebugLogs &&
            previousZone != CurrentVisionZone)
        {
            Debug.Log(
                "[DogVision] Zone : " + CurrentVisionZone,
                this
            );
        }
    }

    public bool HasCurrentVisibility()
    {
        return isActiveAndEnabled && GetVisionZone(out _) != VisionZone.None;
    }

    private VisionZone GetVisionZone(
        out float currentDetectionTime)
    {
        currentDetectionTime = detectionTime;

        if (eyePoint == null || player == null || IsPlayerUnderCover())
            return VisionZone.None;

        Vector3 targetPosition = GetPlayerTarget();

        Vector3 direction =
            targetPosition - eyePoint.position;

        float distance = direction.magnitude;

        float visibilityMultiplier =
            GetVisibilityMultiplier();

        float mainRange =
            viewDistance * visibilityMultiplier;

        float peripheralRange =
            peripheralDistance * visibilityMultiplier;

        float maximumRange = mainRange;

        if (usePeripheralVision)
            maximumRange = Mathf.Max(
                maximumRange,
                peripheralRange
            );

        if (useProximityDetection)
            maximumRange = Mathf.Max(
                maximumRange,
                proximityRadius
            );

        if (distance > maximumRange)
            return VisionZone.None;

        // Aucune détection visuelle à travers les obstacles.
        if (Physics.Linecast(
            eyePoint.position,
            targetPosition,
            obstacleLayers,
            QueryTriggerInteraction.Ignore))
        {
            return VisionZone.None;
        }

        // Détection à 360 degrés.
        if (useProximityDetection &&
            distance <= proximityRadius)
        {
            currentDetectionTime = proximityDetectionTime;

            return VisionZone.Proximity;
        }

        float angle = Vector3.Angle(
            transform.forward,
            direction
        );

        // Vision principale.
        if (distance <= mainRange &&
            angle <= viewAngle * 0.5f)
        {
            currentDetectionTime = GetDetectionTime(
                detectionTime,
                distance,
                mainRange
            );

            return VisionZone.Main;
        }

        // Vision périphérique.
        if (usePeripheralVision &&
            distance <= peripheralRange &&
            angle <= peripheralAngle * 0.5f)
        {
            currentDetectionTime = GetDetectionTime(
                peripheralDetectionTime,
                distance,
                peripheralRange
            );

            return VisionZone.Peripheral;
        }

        return VisionZone.None;
    }

    private float GetDetectionTime(
        float baseTime,
        float distance,
        float maximumDistance)
    {
        if (!useDistanceDetection)
            return baseTime;

        float ratio = Mathf.Clamp01(
            distance / Mathf.Max(0.01f, maximumDistance)
        );

        float multiplier = Mathf.Lerp(
            closeDetectionMultiplier,
            farDetectionMultiplier,
            ratio
        );

        return baseTime * multiplier;
    }

    private float GetVisibilityMultiplier()
    {
        float multiplier = 1f;

        if (useCrouchDetection &&
            (playerCrouch != null ? playerCrouch.IsCrouching : Input.GetKey(crouchKey)))
        {
            multiplier *= crouchVisibilityMultiplier;
        }

        if (useCandleDetection &&
            candleLight != null &&
            candleLight.enabled &&
            candleLight.gameObject.activeInHierarchy)
        {
            multiplier *= candleVisibilityMultiplier;
        }

        return multiplier;
    }

    private void OnDisable()
    {
        detectionProgress = 0f;
        CanSeePlayer = false;
        CurrentVisionZone = VisionZone.None;
    }

    private void OnDrawGizmosSelected()
    {
        if (!showGizmos || eyePoint == null)
            return;

        float multiplier = Application.isPlaying
            ? GetVisibilityMultiplier()
            : 1f;

        if (usePeripheralVision)
        {
            Gizmos.color = Color.yellow;

            DrawVisionCone(
                peripheralAngle,
                peripheralDistance * multiplier
            );
        }

        Gizmos.color = Color.green;

        DrawVisionCone(
            viewAngle,
            viewDistance * multiplier
        );

        if (useProximityDetection)
        {
            Gizmos.color = Color.red;

            Gizmos.DrawWireSphere(
                eyePoint.position,
                proximityRadius
            );
        }

        if (Application.isPlaying &&
            CurrentVisionZone != VisionZone.None &&
            player != null)
        {
            Gizmos.color = CanSeePlayer
                ? Color.red
                : Color.cyan;

            Gizmos.DrawLine(
                eyePoint.position,
                GetPlayerTarget()
            );
        }
    }

    private void DrawVisionCone(float angle, float distance)
    {
        const int segments = 30;

        Vector3 previousPoint = eyePoint.position;

        for (int i = 0; i <= segments; i++)
        {
            float currentAngle = Mathf.Lerp(
                -angle * 0.5f,
                angle * 0.5f,
                (float)i / segments
            );

            Vector3 direction =
                Quaternion.Euler(0f, currentAngle, 0f) *
                transform.forward;

            Vector3 point =
                eyePoint.position + direction * distance;

            if (i == 0 || i == segments)
                Gizmos.DrawLine(eyePoint.position, point);

            if (i > 0)
                Gizmos.DrawLine(previousPoint, point);

            previousPoint = point;
        }
    }
}