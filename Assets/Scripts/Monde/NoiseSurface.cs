using UnityEngine;

public class NoiseSurface : MonoBehaviour
{
    public enum SurfaceType
    {
        Stone,
        Wood,
        Metal,
        Carpet,
        Dirt,
        Custom
    }

    [Header("Surface Settings")]
    [SerializeField] private SurfaceType surfaceType =
        SurfaceType.Stone;

    [SerializeField, Min(0f)]
    private float customMultiplier = 1f;

    public float NoiseMultiplier
    {
        get
        {
            switch (surfaceType)
            {
                case SurfaceType.Stone:
                    return 1f;

                case SurfaceType.Wood:
                    return 1.3f;

                case SurfaceType.Metal:
                    return 1.6f;

                case SurfaceType.Carpet:
                    return 0.3f;

                case SurfaceType.Dirt:
                    return 0.7f;

                case SurfaceType.Custom:
                    return customMultiplier;

                default:
                    return 1f;
            }
        }
    }
}