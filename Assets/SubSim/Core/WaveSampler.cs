using Unity.Mathematics;

namespace SubSim.Core
{
    /// <summary>One Gerstner-style wave octave. All values SI (metres, seconds, radians).</summary>
    public struct WaveOctave
    {
        public float2 Direction;   // Normalized horizontal travel vector (x, z)
        public float Wavelength;   // lambda (m)
        public float Amplitude;    // A (m)
        public float Steepness;    // Q [0..1]
        public float Wavenumber;   // k = 2*PI/lambda
        public float AngularFreq;  // omega = sqrt(g*k)
        public float CutoffDepth;  // 4.6 / k (exp(-k*d) < 0.01)
    }

    public struct WaveSample
    {
        public float SurfaceElevation; // Wave Y height at (x, z) above Y=0
        public float DepthWaveHeave;   // Attenuated wave Y displacement at sample depth
        public float3 WaterVelocity;   // Orbital water velocity (m/s)
    }

    /// <summary>
    /// Sub-Domain 1: deterministic subsurface wave field shared by ships and submarines.
    /// Zero allocations at runtime: everything is a fixed array of value types.
    /// </summary>
    public sealed class WaveSampler
    {
        public const float G = 9.81f;
        public const float Rho = 1025.0f;
        public const float P0 = 101325.0f;
        public const int MaxOctaves = 6;

        public readonly WaveOctave[] Octaves = new WaveOctave[MaxOctaves];
        public int OctaveCount = MaxOctaves;
        public int SeaState { get; private set; } = 3;

        public WaveSampler()
        {
            SetSeaState(3);
        }

        public void SetSeaState(int state)
        {
            SeaState = state < 0 ? 0 : (state > 6 ? 6 : state);
            Rebuild();
        }

        private void Rebuild()
        {
            float s = SeaState / 6.0f;
            // Octave 0: primary swell
            SetOctave(0, 0.80f, 0.60f, 160f - 50f * s, 0.10f + 3.10f * s, 0.55f);
            // Octave 1: cross swell
            SetOctave(1, 0.30f, 0.9539f, 80f - 25f * s, 0.05f + 1.55f * s, 0.45f);
            // Octaves 2-3: wind waves
            SetOctave(2, -0.50f, 0.8660f, 35f - 13f * s, 0.05f + 0.75f * s, 0.35f);
            SetOctave(3, 0.95f, -0.3122f, 26f - 8f * s, 0.04f + 0.56f * s, 0.35f);
            // Octaves 4-5: surface chop
            SetOctave(4, -0.85f, 0.5268f, 12f - 5f * s, 0.02f + 0.23f * s, 0.25f);
            SetOctave(5, 0.60f, -0.8000f, 9f - 3f * s, 0.02f + 0.18f * s, 0.25f);
        }

        private void SetOctave(int i, float dx, float dz, float lambda, float amp, float steep)
        {
            float2 d = math.normalize(new float2(dx, dz));
            float k = 2f * math.PI / lambda;
            Octaves[i] = new WaveOctave
            {
                Direction = d,
                Wavelength = lambda,
                Amplitude = amp,
                Steepness = steep,
                Wavenumber = k,
                AngularFreq = math.sqrt(G * k),
                CutoffDepth = 4.6f / k
            };
        }

        /// <summary>Full sample at a world point. Deep octaves are skipped when their energy is &lt; 1%.</summary>
        public WaveSample SampleAtPoint(float3 p, float time)
        {
            WaveSample r = default;
            float d = p.y < 0f ? -p.y : 0f;
            float2 xz = new float2(p.x, p.z);
            for (int i = 0; i < OctaveCount; i++)
            {
                ref WaveOctave o = ref Octaves[i];
                float theta = o.Wavenumber * math.dot(o.Direction, xz) - o.AngularFreq * time;
                float sin = math.sin(theta);
                r.SurfaceElevation += o.Amplitude * sin;
                if (d < o.CutoffDepth)
                {
                    float a = math.exp(-o.Wavenumber * d);
                    float cos = math.cos(theta);
                    r.DepthWaveHeave += o.Amplitude * a * sin;
                    float vy = o.Amplitude * o.AngularFreq * a * cos;
                    float vxz = o.Amplitude * o.AngularFreq * a * sin;
                    r.WaterVelocity += new float3(vxz * o.Direction.x, vy, vxz * o.Direction.y);
                }
            }
            return r;
        }

        /// <summary>Surface elevation only (no depth attenuation).</summary>
        public float SurfaceElevation(float x, float z, float time)
        {
            float sum = 0f;
            float2 xz = new float2(x, z);
            for (int i = 0; i < OctaveCount; i++)
            {
                ref WaveOctave o = ref Octaves[i];
                float theta = o.Wavenumber * math.dot(o.Direction, xz) - o.AngularFreq * time;
                sum += o.Amplitude * math.sin(theta);
            }
            return sum;
        }

        /// <summary>Sum of wave amplitudes at the surface.</summary>
        public float SurfaceAmplitude()
        {
            float sum = 0f;
            for (int i = 0; i < OctaveCount; i++) sum += Octaves[i].Amplitude;
            return sum;
        }

        /// <summary>Depth-attenuated heave amplitude at the given depth below the calm waterline.</summary>
        public float DepthAttenuatedAmplitude(float depth)
        {
            float d = depth < 0f ? 0f : depth;
            float sum = 0f;
            for (int i = 0; i < OctaveCount; i++)
            {
                ref WaveOctave o = ref Octaves[i];
                if (d < o.CutoffDepth) sum += o.Amplitude * math.exp(-o.Wavenumber * d);
            }
            return sum;
        }

        /// <summary>True when the octave's subsurface velocity is skipped for a sample at this depth.</summary>
        public bool IsOctaveCulled(int octave, float depth)
        {
            return depth >= Octaves[octave].CutoffDepth;
        }

        /// <summary>Hydrostatic absolute pressure in atm at depth d (m).</summary>
        public static float PressureAtm(float depth)
        {
            return 1.0f + math.max(0f, depth) / 10.04f;
        }
    }
}
