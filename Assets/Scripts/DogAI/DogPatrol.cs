using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class DogPatrol : MonoBehaviour
{
    [Header("Patrol Settings")]
    [SerializeField, Min(0.1f)] private float patrolRadius = 12f;
    [SerializeField, Min(0.1f)] private float patrolSpeed = 2f;

    [Header("Waiting")]
    [SerializeField, Min(0f)] private float minWaitTime = 1f;
    [SerializeField, Min(0f)] private float maxWaitTime = 4f;

    [Header("Random Direction Change")]
    [SerializeField] private bool enableRandomDirectionChange = true;

    [SerializeField, Range(0f, 1f)]
    private float directionChangeChance = 0.25f;

    [SerializeField, Min(0.1f)]
    private float minDirectionChangeInterval = 3f;

    [SerializeField, Min(0.1f)]
    private float maxDirectionChangeInterval = 8f;

    [SerializeField, Min(0.1f)]
    private float minimumDestinationDistance = 1.5f;

    [Header("Navigation")]
    [SerializeField, Min(1)] private int maxAttempts = 20;
    [SerializeField, Min(0.1f)] private float sampleDistance = 2f;

    [Header("Stuck Detection")]
    [SerializeField, Min(0.1f)] private float stuckTime = 2.5f;
    [SerializeField, Min(0.01f)] private float minimumSpeed = 0.1f;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = false;

    [Header("Room Patrol")]
    [SerializeField] private bool useRoomPatrol = true;
    [SerializeField, Min(1)] private int pointsPerRoom = 2;
    [SerializeField, Min(0.1f)] private float roomSampleDistance = 0.7f;
    private SearchRoom patrolRoom;
    private int roomPointCount;
    private Transform lastRoomPoint;
    private NavMeshAgent agent;
    private Vector3 startingPosition;

    private float waitTimer;
    private float currentWaitTime;
    private float stuckTimer;
    private float directionChangeTimer;

    private bool isWaiting;

    public float PatrolSpeed => patrolSpeed;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        startingPosition = transform.position;
    }

    private void OnEnable()
    {
        if (agent == null)
            agent = GetComponent<NavMeshAgent>();

        RestartPatrol();
    }

    private void Update()
    {
        if (agent == null ||
            !agent.enabled ||
            !agent.isOnNavMesh)
            return;

        if (isWaiting)
        {
            // Attendre que le chien soit réellement arrêté.
            if (agent.velocity.magnitude > minimumSpeed)
                return;

            waitTimer += Time.deltaTime;

            if (waitTimer >= currentWaitTime)
            {
                isWaiting = false;
                ChooseNewDestination();
            }

            return;
        }

        if (agent.pathPending)
            return;

        // Aucun chemin actif.
        if (!agent.hasPath)
        {
            StartWaiting();
            return;
        }

        // Chemin inaccessible.
        if (agent.pathStatus == NavMeshPathStatus.PathInvalid ||
            agent.pathStatus == NavMeshPathStatus.PathPartial)
        {
            Log("Chemin invalide ou partiel.");
            ChooseNewDestination();
            return;
        }

        // Laisser le NavMeshAgent ralentir naturellement.
        if (agent.remainingDistance <=
            agent.stoppingDistance + 0.2f)
        {
            if (agent.velocity.magnitude <= minimumSpeed)
                StartWaiting();

            return;
        }

        // Détection de blocage.
        if (agent.velocity.magnitude < minimumSpeed)
        {
            stuckTimer += Time.deltaTime;

            if (stuckTimer >= stuckTime)
            {
                Log("Chien bloqué : nouvelle destination.");
                ChooseNewDestination();
                return;
            }
        }
        else
        {
            stuckTimer = 0f;
        }

        UpdateRandomDirectionChange();
    }

    private void UpdateRandomDirectionChange()
    {
        if (!enableRandomDirectionChange)
            return;

        directionChangeTimer -= Time.deltaTime;

        if (directionChangeTimer > 0f)
            return;

        ResetDirectionChangeTimer();

        if (Random.value > directionChangeChance)
            return;

        // Conserver le trajet actuel si aucun autre
        // point accessible n'est trouvé.
        if (TryChooseDestination(true))
        {
            Log("Changement imprévisible de direction.");
        }
    }

    private void ResetDirectionChangeTimer()
    {
        directionChangeTimer = Random.Range(
            Mathf.Min(
                minDirectionChangeInterval,
                maxDirectionChangeInterval
            ),
            Mathf.Max(
                minDirectionChangeInterval,
                maxDirectionChangeInterval
            )
        );
    }

    public void RestartPatrol()
    {
        patrolRoom = null;
        roomPointCount = 0;
        lastRoomPoint = null;
        waitTimer = 0f;
        stuckTimer = 0f;
        isWaiting = false;

        ResetDirectionChangeTimer();

        if (agent == null ||
            !agent.enabled ||
            !agent.isOnNavMesh)
            return;

        agent.isStopped = false;
        agent.speed = patrolSpeed;

        ChooseNewDestination();
    }

    private void StartWaiting()
    {
        isWaiting = true;
        waitTimer = 0f;
        stuckTimer = 0f;

        currentWaitTime = Random.Range(
            Mathf.Min(minWaitTime, maxWaitTime),
            Mathf.Max(minWaitTime, maxWaitTime)
        );

        agent.isStopped = true;

        Log("Pause de patrouille.");
    }

    private void ChooseNewDestination()
    {
        if (!agent.isOnNavMesh)
            return;

        if (TryChooseDestination(false))
            return;

        Log("Aucune destination trouvée. Nouvelle tentative.");

        StartWaiting();
    }

    private bool TryChooseDestination(bool changingDirection)
    {
        if (!agent.isOnNavMesh)
            return false;

        if (useRoomPatrol && TryRoomDestination(changingDirection)) return true;

        NavMeshPath path = new NavMeshPath();

        for (int i = 0; i < maxAttempts; i++)
        {
            Vector2 randomPoint =
                Random.insideUnitCircle * patrolRadius;

            Vector3 targetPosition = startingPosition +
                new Vector3(randomPoint.x, 0f, randomPoint.y);

            if (!NavMesh.SamplePosition(
                targetPosition,
                out NavMeshHit hit,
                sampleDistance,
                agent.areaMask))
            {
                continue;
            }

            // Éviter les destinations trop proches.
            if (Vector3.Distance(
                transform.position,
                hit.position) <
                Mathf.Max(
                    minimumDestinationDistance,
                    agent.stoppingDistance + 0.2f))
            {
                continue;
            }

            // Éviter de sélectionner presque la même cible.
            if (changingDirection &&
                Vector3.Distance(
                    agent.destination,
                    hit.position) < minimumDestinationDistance)
            {
                continue;
            }

            if (!agent.CalculatePath(hit.position, path))
                continue;

            if (path.status != NavMeshPathStatus.PathComplete)
                continue;

            if (!agent.SetPath(path))
                continue;

            agent.isStopped = false;

            stuckTimer = 0f;
            isWaiting = false;

            ResetDirectionChangeTimer();

            Log("Nouvelle destination : " + hit.position);

            return true;
        }

        return false;
    }

    private bool TryRoomDestination(bool changingDirection)
    {
        var rooms = FindObjectsByType<SearchRoom>(FindObjectsSortMode.None);
        var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
        bool switchRoom = roomPointCount >= pointsPerRoom;
        NavMeshPath best = null;
        SearchRoom chosenRoom = null;
        Transform chosenPoint = null;
        float bestScore = float.NegativeInfinity;
        foreach (var room in rooms)
        {
            if (!room.isActiveAndEnabled || room.SearchPoints == null) continue;
            foreach (var point in room.SearchPoints)
            {
                if (point == null || !point.gameObject.activeInHierarchy || point == lastRoomPoint) continue;
                if (!NavMesh.SamplePosition(point.position, out var hit, roomSampleDistance, filter)) continue;
                if (Vector3.Distance(transform.position, hit.position) < Mathf.Max(minimumDestinationDistance, agent.stoppingDistance + 0.2f)) continue;
                if (changingDirection && Vector3.Distance(agent.destination, hit.position) < minimumDestinationDistance) continue;
                var path = new NavMeshPath();
                if (!agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                float score = Random.value;
                if (patrolRoom != null && (switchRoom ? room != patrolRoom : room == patrolRoom)) score += 2f;
                if (score <= bestScore) continue;
                bestScore = score; best = path; chosenRoom = room; chosenPoint = point;
            }
        }
        if (best == null || !agent.SetPath(best)) return false;
        if (chosenRoom != patrolRoom) roomPointCount = 0;
        patrolRoom = chosenRoom;
        lastRoomPoint = chosenPoint;
        roomPointCount++;
        agent.isStopped = false;
        stuckTimer = 0f;
        isWaiting = false;
        ResetDirectionChangeTimer();
        Log("Salle : " + patrolRoom.name + " / " + chosenPoint.name);
        return true;
    }

    public void SetNewPatrolCenter(Vector3 newCenter)
    {
        startingPosition = newCenter;
        RestartPatrol();
    }

    private void Log(string message)
    {
        if (showDebugLogs)
            Debug.Log("[DogPatrol] " + message, this);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;

        Gizmos.DrawWireSphere(
            Application.isPlaying
                ? startingPosition
                : transform.position,
            patrolRadius
        );
    }
}