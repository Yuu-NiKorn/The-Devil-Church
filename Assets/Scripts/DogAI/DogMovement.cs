using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class DogMovement : MonoBehaviour
{
    [Header("Acceleration")]
    [SerializeField, Min(0.1f)]
    private float acceleration = 4f;

    [Header("Deceleration")]
    [SerializeField]
    private bool autoBraking = true;

    [Header("Rotation")]
    [SerializeField, Min(1f)]
    private float rotationSpeed = 180f;

    private NavMeshAgent agent;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();

        ApplyMovementSettings();
    }

    private void ApplyMovementSettings()
    {
        agent.acceleration = acceleration;
        agent.autoBraking = autoBraking;

        agent.angularSpeed = rotationSpeed;
        agent.updateRotation = true;
    }

    private void OnValidate()
    {
        if (!Application.isPlaying)
            return;

        if (agent == null)
            agent = GetComponent<NavMeshAgent>();

        if (agent != null)
            ApplyMovementSettings();
    }
}