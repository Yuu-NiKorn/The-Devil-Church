using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerNoise : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private DogHearing dogHearing;

    [Header("Noise Radius")]
    [SerializeField, Min(0f)]
    private float walkingNoiseRadius = 4f;

    [SerializeField, Min(0f)]
    private float runningNoiseRadius = 10f;

    [SerializeField, Min(0f)]
    private float crouchingNoiseRadius = 0f;

    [Header("Input")]
    [SerializeField] private KeyCode sprintKey =
        KeyCode.LeftShift;

    [SerializeField] private KeyCode crouchKey =
        KeyCode.LeftControl;

    [Header("Noise Frequency")]
    [SerializeField, Min(0.01f)]
    private float noiseInterval = 0.6f;

    [Header("Ground Detection")]
    [SerializeField] private LayerMask groundLayers;

    [SerializeField, Min(0.1f)]
    private float groundCheckDistance = 0.5f;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = false;
    [SerializeField] private bool showGizmos = true;

    private CharacterController controller;
    private PlayerCrouch playerCrouch;
    private float noiseTimer;
    private float lastNoiseRadius;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        playerCrouch = GetComponent<PlayerCrouch>();
    }

    private void Update()
    {
        Vector3 horizontalVelocity = controller.velocity;
        horizontalVelocity.y = 0f;

        bool isMoving =
            horizontalVelocity.magnitude > 0.15f;

        bool isCrouching = playerCrouch != null ? playerCrouch.IsCrouching : Input.GetKey(crouchKey);
        bool isRunning = Input.GetKey(sprintKey);

        if (!isMoving || !controller.isGrounded)
        {
            noiseTimer = 0f;
            lastNoiseRadius = 0f;
            return;
        }

        noiseTimer += Time.deltaTime;

        if (noiseTimer < noiseInterval)
            return;

        noiseTimer = 0f;

        float noiseRadius = walkingNoiseRadius;

        if (isCrouching)
            noiseRadius = crouchingNoiseRadius;
        else if (isRunning)
            noiseRadius = runningNoiseRadius;

        float surfaceMultiplier =
            GetSurfaceMultiplier();

        noiseRadius *= surfaceMultiplier;

        lastNoiseRadius = noiseRadius;

        EmitNoise(noiseRadius);
    }

    private float GetSurfaceMultiplier()
    {
        Vector3 origin = GetGroundRayOrigin();

        if (Physics.Raycast(
            origin,
            Vector3.down,
            out RaycastHit hit,
            groundCheckDistance,
            groundLayers,
            QueryTriggerInteraction.Ignore))
        {
            NoiseSurface surface =
                hit.collider.GetComponentInParent<NoiseSurface>();

            if (surface != null)
                return surface.NoiseMultiplier;
        }

        return 1f;
    }

    private Vector3 GetGroundRayOrigin()
    {
        Bounds bounds = controller.bounds;

        return new Vector3(
            bounds.center.x,
            bounds.min.y + 0.2f,
            bounds.center.z
        );
    }

    public void EmitNoise(float radius)
    {
        if (radius <= 0f)
            return;

        if (dogHearing != null)
        {
            dogHearing.HearNoise(
                transform.position,
                radius
            );
        }

        if (showDebugLogs)
        {
            Debug.Log(
                "[PlayerNoise] Rayon du bruit : " + radius,
                this
            );
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (!showGizmos)
            return;

        CharacterController currentController =
            GetComponent<CharacterController>();

        if (currentController == null)
            return;

        Bounds bounds = currentController.bounds;

        Vector3 origin = new Vector3(
            bounds.center.x,
            bounds.min.y + 0.2f,
            bounds.center.z
        );

        Gizmos.color = Color.cyan;

        Gizmos.DrawRay(
            origin,
            Vector3.down * groundCheckDistance
        );

        if (Application.isPlaying)
        {
            Gizmos.color = Color.yellow;

            Gizmos.DrawWireSphere(
                transform.position,
                lastNoiseRadius
            );
        }
    }
}