using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class DogSearch : MonoBehaviour
{
    [SerializeField] private bool useRoomSearch = true;
    [SerializeField] private bool useDirectionalSearch = true;
    [SerializeField, Min(0f)] private float directionWeight = 4f;
    [SerializeField, Min(0f)] private float sameRoomBonus = 3f;
    [SerializeField, Min(0.1f)] private float sampleDistance = 0.7f;
    [SerializeField, Min(0.1f)] private float minimumSpacing = 1.2f;
    [SerializeField] private bool showDebugLogs = true;
    [SerializeField, Min(1)] private int pointsPerRoom = 2;
    [SerializeField] private bool allowRoomsOutsideRadius = true;
    private int roomPointCount;
    private NavMeshAgent agent;
    private SearchRoom[] rooms;
    private SearchRoom previousRoom;
    private Vector3 center, direction;
    private readonly List<Vector3> visited = new();
    private void Awake() => agent = GetComponent<NavMeshAgent>();

    public void Begin(Vector3 origin, Vector3 observedDirection)
    {
        center = origin;
        direction = Vector3.ProjectOnPlane(observedDirection, Vector3.up).normalized;
        visited.Clear();
        previousRoom = null;
        roomPointCount = 0;
        rooms = FindObjectsByType<SearchRoom>(FindObjectsSortMode.None);
    }

    public bool TryNext(float radius, int attempts)
    {
        if (!isActiveAndEnabled || !agent.isOnNavMesh) return false;
        NavMeshPath bestPath = null;
        Vector3 bestPoint = Vector3.zero;
        SearchRoom bestRoom = null;
        float bestScore = float.NegativeInfinity;
        if (useRoomSearch && rooms != null)
        {
            foreach (SearchRoom room in rooms)
            {
                if (room == null || !room.isActiveAndEnabled || room.SearchPoints == null) continue;
                foreach (Transform point in room.SearchPoints)
                {
                    if (point == null || !point.gameObject.activeInHierarchy) continue;
                    Evaluate(point.position, room, radius, ref bestPath, ref bestPoint, ref bestRoom, ref bestScore);
                }
            }
        }
        if (bestPath == null)
        {
            for (int i = 0; i < attempts; i++)
            {
                Vector2 offset = Random.insideUnitCircle * radius;
                Evaluate(center + new Vector3(offset.x, 0f, offset.y), null, radius, ref bestPath, ref bestPoint, ref bestRoom, ref bestScore);
            }
        }
        if (bestPath == null || !agent.SetPath(bestPath)) return false;
        agent.isStopped = false;
        visited.Add(bestPoint);
        if (bestRoom != previousRoom) roomPointCount = 0;
        previousRoom = bestRoom;
        if (bestRoom != null) roomPointCount++;
        if (showDebugLogs) Debug.Log("[DogSearch] " + (bestRoom != null ? bestRoom.name : "Recherche libre") + " : " + bestPoint, this);
        return true;
    }

    private void Evaluate(Vector3 candidate, SearchRoom room, float radius, ref NavMeshPath bestPath, ref Vector3 bestPoint, ref SearchRoom bestRoom, ref float bestScore)
    {
        var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
        if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, sampleDistance, filter)) return;
        Vector3 point = hit.position;
        if (((room == null || !allowRoomsOutsideRadius) && Vector3.Distance(center, point) > radius) || Vector3.Distance(transform.position, point) < Mathf.Max(minimumSpacing, agent.stoppingDistance + 0.5f)) return;
        foreach (Vector3 old in visited)
            if (Vector3.Distance(old, point) < minimumSpacing) return;
        NavMeshPath path = new NavMeshPath();
        if (!agent.CalculatePath(point, path) || path.status != NavMeshPathStatus.PathComplete) return;
        float length = 0f;
        Vector3[] corners = path.corners;
        for (int i = 1; i < corners.Length; i++) length += Vector3.Distance(corners[i-1], corners[i]);
        Vector3 offset = Vector3.ProjectOnPlane(point - center, Vector3.up);
        float score = -length + Random.Range(0f, 0.5f);
        if (useDirectionalSearch) score += Vector3.Dot(direction, offset.normalized) * directionWeight;
        if (room != null && previousRoom != null)
        {
            bool prefer = roomPointCount >= pointsPerRoom ? room != previousRoom : room == previousRoom;
            // Bounded secondary score: room priority always wins over distance.
            score = Mathf.Clamp(score + (room == previousRoom ? sameRoomBonus : 0f), -100f, 100f);
            if (prefer) score += 201f;
        }
        if (score <= bestScore) return;
        bestScore = score;
        bestPath = path;
        bestPoint = point;
        bestRoom = room;
    }
}
