using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class DogChase : MonoBehaviour
{
    [Header("Prediction")]
    [SerializeField] private bool enablePrediction = true;
    [SerializeField, Min(0f)] private float predictionTime = 0.8f;
    [SerializeField, Min(0f)] private float maximumPredictionDistance = 4f;
    [SerializeField, Min(0f)] private float directChaseDistance = 2f;

    [Header("Interception")]
    [SerializeField] private bool enableInterception = true;
    [SerializeField, Range(0f, 1f)] private float interceptionChance = 0.35f;
    [SerializeField, Min(0.1f)] private float interceptionCooldown = 3f;
    [SerializeField, Min(0.1f)] private float interceptionHorizon = 2f;

    [Header("Direction Memory")]
    [SerializeField, Min(0f)] private float directionMemoryDuration = 2f;

    [Header("Navigation")]
    [SerializeField] private bool enableObstacleAvoidance = true;
    [SerializeField, Min(0.05f)] private float pathRecalculationInterval = 0.25f;
    [SerializeField, Min(0.1f)] private float sampleDistance = 1f;
    [SerializeField, Min(1)] private int maximumPathAttempts = 15;
    [SerializeField, Min(0.1f)] private float fallbackRadius = 3f;

    [Header("Debug")]
    [SerializeField] private bool showGizmos = true;
    [SerializeField] private bool showDebugLogs;

    private NavMeshAgent agent;
    private CharacterController playerController;
    private Vector3 lastPosition, lastVelocity, destination;
    private float nextPathTime, nextInterceptionTime, lastSeenTime;
    private bool interceptionActive, hasDestination, hasObservation;

    private void Awake() => agent = GetComponent<NavMeshAgent>();

    public void Begin(Transform player)
    {
        playerController = player.GetComponentInParent<CharacterController>();
        nextPathTime = 0f;
        nextInterceptionTime = 0f;
        interceptionActive = false;
        hasDestination = false;
        hasObservation = false;
        Observe(player);
    }

    public void Observe(Transform player)
    {
        lastPosition = player.position;
        lastVelocity = playerController != null ? playerController.velocity : Vector3.zero;
        lastVelocity.y = 0f;
        lastSeenTime = Time.time;
        hasObservation = true;
    }

    public void Tick(bool visible)
    {
        if (!agent.isOnNavMesh || !hasObservation || Time.time < nextPathTime)
            return;

        nextPathTime = Time.time + pathRecalculationInterval;
        Vector3 target = lastPosition;
        if (visible)
        {
            if (Time.time >= nextInterceptionTime)
            {
                interceptionActive = enableInterception && Random.value < interceptionChance;
                nextInterceptionTime = Time.time + interceptionCooldown;
            }

            if (Vector3.Distance(transform.position, lastPosition) > directChaseDistance)
            {
                if (interceptionActive && TryIntercept()) return;
                if (enablePrediction) target = Predict(predictionTime);
            }
        }
        else
        {
            interceptionActive = false;
            target = Predict(Mathf.Min(Time.time - lastSeenTime, directionMemoryDuration));
        }

        if (TryMove(target) || TryMove(lastPosition)) return;
        if (enableObstacleAvoidance && TryFallback(lastPosition)) return;

        agent.ResetPath();
        hasDestination = false;
    }

    private Vector3 Predict(float seconds)
    {
        Vector3 offset = Vector3.ClampMagnitude(lastVelocity * seconds, maximumPredictionDistance);
        if (NavMesh.SamplePosition(lastPosition, out NavMeshHit start, sampleDistance, agent.areaMask))
        {
            if (NavMesh.Raycast(start.position, start.position + offset, out NavMeshHit edge, agent.areaMask))
                return edge.position;
            return start.position + offset;
        }
        return lastPosition;
    }

    private bool TryIntercept()
    {
        if (lastVelocity.sqrMagnitude < 0.25f) return false;
        for (int i = 1; i <= 4; i++)
        {
            float seconds = interceptionHorizon * i / 4f;
            if (lastVelocity.magnitude * seconds > maximumPredictionDistance) continue;
            Vector3 candidate = Predict(seconds);
            if (Vector3.Distance(candidate, lastPosition) < lastVelocity.magnitude * seconds * 0.75f) continue;
            if (!TryPath(candidate, out NavMeshPath path, out Vector3 point)) continue;
            float length = 0f;
            Vector3[] corners = path.corners;
            for (int j = 1; j < corners.Length; j++)
                length += Vector3.Distance(corners[j - 1], corners[j]);
            if (length / Mathf.Max(0.1f, agent.speed) > seconds) continue;
            if (ApplyPath(path, point))
            {
                if (showDebugLogs) Debug.Log("[DogChase] Interception", this);
                return true;
            }
        }
        return false;
    }

    private bool TryPath(Vector3 target, out NavMeshPath path, out Vector3 point)
    {
        path = new NavMeshPath();
        point = target;
        if (!NavMesh.SamplePosition(target, out NavMeshHit hit, sampleDistance, agent.areaMask)) return false;
        point = hit.position;
        return agent.CalculatePath(point, path) && path.status == NavMeshPathStatus.PathComplete;
    }

    private bool TryMove(Vector3 target)
    {
        return TryPath(target, out NavMeshPath path, out Vector3 point) && ApplyPath(path, point);
    }

    private bool ApplyPath(NavMeshPath path, Vector3 point)
    {
        if (!agent.SetPath(path)) return false;
        agent.isStopped = false;
        destination = point;
        hasDestination = true;
        return true;
    }

    private bool TryFallback(Vector3 target)
    {
        // Priorite a la derniere extremite accessible du chemin.
        NavMeshPath partial = new NavMeshPath();
        if (NavMesh.SamplePosition(target, out NavMeshHit hit, sampleDistance, agent.areaMask))
        {
            agent.CalculatePath(hit.position, partial);
            Vector3[] corners = partial.corners;
            if (partial.status == NavMeshPathStatus.PathPartial && corners.Length > 0 && TryMove(corners[corners.Length - 1])) return true;
        }

        Vector3 best = transform.position;
        NavMeshPath bestPath = null;
        float bestDistance = float.PositiveInfinity;
        for (int i = 0; i < maximumPathAttempts; i++)
        {
            float angle = i * 137.508f * Mathf.Deg2Rad;
            float radius = fallbackRadius * Mathf.Sqrt((i + 1f) / maximumPathAttempts);
            Vector3 candidate = target + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
            if (!TryPath(candidate, out NavMeshPath path, out Vector3 point)) continue;
            float distance = Vector3.Distance(point, target);
            if (distance >= bestDistance) continue;
            bestDistance = distance;
            best = point;
            bestPath = path;
        }
        return bestPath != null && ApplyPath(bestPath, best);
    }

    public Vector3 LastObservedDirection => lastVelocity.normalized;

    public Vector3 GetSearchCenter() => hasDestination ? destination : lastPosition;

    public void End()
    {
        hasObservation = false;
        hasDestination = false;
        interceptionActive = false;
    }

    private void OnDrawGizmosSelected()
    {
        if (!showGizmos || !Application.isPlaying || !hasObservation) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawSphere(lastPosition, 0.15f);
        Gizmos.DrawRay(lastPosition, lastVelocity * predictionTime);
        if (!hasDestination) return;
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(destination, 0.3f);
        Gizmos.DrawLine(transform.position, destination);
    }
}