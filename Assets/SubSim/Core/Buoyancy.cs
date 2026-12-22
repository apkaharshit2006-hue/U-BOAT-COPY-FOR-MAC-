using Unity.Mathematics;

namespace SubSim.Core
{
    /// <summary>Pure math buoyancy cell. Cells are never Unity colliders.</summary>
    public struct BuoyancyCell
    {
        public float3 LocalPosition;   // Offset from vessel origin (m)
        public float VerticalRadius;   // Half-height of cell volume (m)
        public float IntactVolume;     // Displaced seawater when fully submerged and dry (m^3)
        public float FloodFraction;    // [0..1] 0 = air filled, 1 = flooded/vented
        public bool IsPressureHull;    // Subject to depth compression
        public float DampingCoeff;     // Fluid linear damping (N*s/m)
    }

    public struct InternalMassPoint
    {
        public float3 LocalPos;
        public float MassKg;
    }

    public static class BuoyancyMath
    {
        public const float Rho = 1025.0f;
        public const float G = 9.81f;

        /// <summary>Normalized immersion depth t in [0,1] of a cell whose vertical extent is [y-R, y+R].</summary>
        public static float Immersion(float waveSurfaceY, float cellWorldY, float radius)
        {
            float denom = 2f * radius;
            if (denom <= 1e-5f) return cellWorldY <= waveSurfaceY ? 1f : 0f;
            return math.clamp((waveSurfaceY - (cellWorldY - radius)) / denom, 0f, 1f);
        }

        /// <summary>C1-smooth spherical volume curve that prevents popping when entering waves.</summary>
        public static float SmoothVolume(float t)
        {
            t = math.clamp(t, 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        /// <summary>Hull compression loss fraction. Small deadband keeps shallow neutrality exact.</summary>
        public const float CompressionDeadbandMeters = 10f;
        public static float CompressionLoss(float depth)
        {
            return math.min(0.02f, 3.5e-5f * math.max(0f, depth - CompressionDeadbandMeters));
        }

        /// <summary>Buoyant force vector for a single cell (pure upward).</summary>
        public static float3 BuoyantForce(float3 worldPos, float waveSurfaceY, float radius, float effectiveVolume)
        {
            float s = SmoothVolume(Immersion(waveSurfaceY, worldPos.y, radius));
            return new float3(0f, Rho * G * effectiveVolume * s, 0f);
        }

        /// <summary>Per-cell linear fluid damping opposing velocity relative to the water.</summary>
        public static float3 DampingForce(float3 relVelocity, float dampingCoeff, float immersedFraction)
        {
            return -relVelocity * (dampingCoeff * immersedFraction);
        }
    }
}
