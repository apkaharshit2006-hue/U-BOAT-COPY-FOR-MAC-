using Unity.Mathematics;

namespace SubSim.Core
{
    /// <summary>
    /// Sub-Domain 2B: Type VII-C submarine mass budget, buoyancy cell layout, control surfaces,
    /// anisotropic drag, venting/blow, cavitation and crush depth. Pure C# (no UnityEngine).
    /// The Unity component evaluates world transforms and applies the returned forces to a Rigidbody.
    /// </summary>
    public sealed class SubmarineHydrodynamics
    {
        public const float Rho = 1025.0f;
        public const float G = 9.81f;

        // --- Mass & volume budget (spec 5.1) ---
        public const float DryMassKg = 769000.0f;
        public static readonly float3 DryCoMLocal = new float3(0f, -0.45f, 0f);
        public const float PressureHullVolume = 750.2439f;
        public const float MbtVolume = 91.76f;
        public const float TowerVolume = 8.0f;

        public const int PressureCellCount = 14;
        public const int MbtStart = 14;
        public const int MbtCount = 4;
        public const int TowerIndex = 18;
        public const int CellCount = 19;

        // --- Internal variable water masses ---
        public const float MaxBowTrimKg = 10000.0f;
        public const float MaxAftTrimKg = 10000.0f;
        public const float MaxNegTankKg = 12000.0f;
        public static readonly float3 NegTankLocal = new float3(0f, -0.8f, 4.0f);
        public static readonly float3 BowTrimLocal = new float3(0f, -0.5f, 24.0f);
        public static readonly float3 AftTrimLocal = new float3(0f, -0.5f, -24.0f);

        // --- Geometry ---
        public const float HullLength = 67.0f;
        public const float HullRadius = 3.1f;
        public static readonly float3 PropellerLocal = new float3(0f, -0.5f, -31.5f);
        public static readonly float3 BowPlanesLocal = new float3(0f, -0.3f, 26.0f);
        public static readonly float3 SternPlanesLocal = new float3(0f, 0.0f, -28.5f);
        public static readonly float3 RudderLocal = new float3(0f, -0.5f, -30.5f);
        public const float BowPlanesArea = 4.2f;
        public const float SternPlanesArea = 5.4f;
        public const float RudderArea = 4.8f;
        public const float BowPlanesZ = 26.0f;
        public const float SternPlanesZ = -28.5f;
        public const float RudderZ = -30.5f;

        // --- Drag reference values (spec 5.4) ---
        public const float Az = 26.0f, CdZ = 0.14f;
        public const float Ax = 240.0f, CdX = 1.10f;
        public const float Ay = 260.0f, CdY = 1.25f;
        public static readonly float3 AngularDragCoeff = new float3(1.4e8f, 1.4e8f, 1.8e6f);

        // --- Propulsion ---
        public const float DieselMaxThrustN = 145000.0f;
        public const float ElectricMaxThrustN = 36000.0f;
        public const float RPMBase = 110.0f;
        public const float ServoRateRadPerSec = 10.0f * math.PI / 180.0f;

        // --- State ---
        public readonly BuoyancyCell[] Cells = new BuoyancyCell[CellCount];

        /// <summary>1 = MBTs fully blown (air filled), 0 = fully vented (flooded).</summary>
        public float MbtAirFraction = 1.0f;
        public float NegativeTankMassKg = 0.0f;
        public float BowTrimMassKg = 0.0f;
        public float AftTrimMassKg = 0.0f;
        public float AirBottleFraction = 1.0f;
        public float HullIntegrity = 1.0f;
        public bool Imploded = false;

        // Ordered control angles (radians).
        public float BowPlaneOrderedRad = 0.0f;
        public float SternPlaneOrderedRad = 0.0f;
        public float RudderOrderedRad = 0.0f;
        // Slewed (current) control angles.
        public float BowPlaneRad = 0.0f;
        public float SternPlaneRad = 0.0f;
        public float RudderRad = 0.0f;

        public float ElectricThrottle = 0.0f; // [-1..1]
        public float DieselThrottle = 0.0f;   // [0..1]
        public bool DieselRunning = false;
        public float CurrentRPM = 0.0f;
        public bool IsCavitating = false;
        public float PropellerEfficiency = 1.0f;
        public float CurrentDepth = 0.0f;
        public float CrushStressTimer = 0.0f;
        public bool PressureWarning = false;
        public bool HullBreachEvent = false;

        public const float BaseBlowRate = 0.05f;
        public const float NormalVentRate = 0.04f;
        public const float CrashVentRate = 0.07f;

        public SubmarineHydrodynamics()
        {
            Reset();
        }

        public void Reset()
        {
            float perPressure = PressureHullVolume / PressureCellCount;
            for (int i = 0; i < PressureCellCount; i++)
            {
                float z = -30.0f + 60.0f * i / (PressureCellCount - 1);
                Cells[i] = new BuoyancyCell
                {
                    LocalPosition = new float3(0f, 0f, z),
                    VerticalRadius = 2.1f,
                    IntactVolume = perPressure,
                    FloodFraction = 0f,
                    IsPressureHull = true,
                    DampingCoeff = 100000.0f
                };
            }

            float mbtEach = MbtVolume / MbtCount;
            Cells[MbtStart + 0] = MakeNonPressure(new float3(-2.3f, 0.2f, 12.0f), 1.4f, mbtEach, 60000.0f);
            Cells[MbtStart + 1] = MakeNonPressure(new float3(2.3f, 0.2f, 12.0f), 1.4f, mbtEach, 60000.0f);
            Cells[MbtStart + 2] = MakeNonPressure(new float3(-2.3f, 0.2f, -12.0f), 1.4f, mbtEach, 60000.0f);
            Cells[MbtStart + 3] = MakeNonPressure(new float3(2.3f, 0.2f, -12.0f), 1.4f, mbtEach, 60000.0f);
            Cells[TowerIndex] = MakeNonPressure(new float3(0f, 3.2f, 2.0f), 1.5f, TowerVolume, 30000.0f);

            MbtAirFraction = 1.0f;
            NegativeTankMassKg = 0f;
            BowTrimMassKg = 0f;
            AftTrimMassKg = 0f;
            AirBottleFraction = 1.0f;
            HullIntegrity = 1.0f;
            Imploded = false;
            BowPlaneOrderedRad = SternPlaneOrderedRad = RudderOrderedRad = 0f;
            BowPlaneRad = SternPlaneRad = RudderRad = 0f;
            ElectricThrottle = DieselThrottle = 0f;
            DieselRunning = false;
            CurrentRPM = 0f;
            IsCavitating = false;
            PropellerEfficiency = 1f;
            CurrentDepth = 0f;
            CrushStressTimer = 0f;
            PressureWarning = false;
            HullBreachEvent = false;
            UpdateCellFloodFractions();
        }

        private static BuoyancyCell MakeNonPressure(float3 pos, float r, float vol, float damp)
        {
            return new BuoyancyCell
            {
                LocalPosition = pos,
                VerticalRadius = r,
                IntactVolume = vol,
                FloodFraction = 0f,
                IsPressureHull = false,
                DampingCoeff = damp
            };
        }

        /// <summary>MBT cells and the free-flooding tower follow the MBT air fraction.</summary>
        public void UpdateCellFloodFractions()
        {
            float flood = 1.0f - MbtAirFraction;
            for (int i = MbtStart; i < MbtStart + MbtCount; i++) Cells[i].FloodFraction = flood;
            Cells[TowerIndex].FloodFraction = flood;
            for (int i = 0; i < PressureCellCount; i++) Cells[i].FloodFraction = 0f;
        }

        public float CellEffectiveVolume(int index, float depth)
        {
            ref BuoyancyCell c = ref Cells[index];
            float comp = c.IsPressureHull ? BuoyancyMath.CompressionLoss(depth) : 0f;
            return c.IntactVolume * (1.0f - comp) * (1.0f - c.FloodFraction);
        }

        public static float BlowRateAtDepth(float depth)
        {
            return BaseBlowRate / (1.0f + math.max(0f, depth) / 10.04f);
        }

        /// <summary>Vent MBTs toward fully flooded (normal or crash dive).</summary>
        public void VentMbt(float dt, bool crashDive = false)
        {
            float rate = crashDive ? CrashVentRate : NormalVentRate;
            MbtAirFraction = math.max(0f, MbtAirFraction - rate * dt);
            UpdateCellFloodFractions();
        }

        /// <summary>Emergency blow: high-pressure air is throttled by ambient pressure.</summary>
        public float EmergencyBlow(float depth, float dt)
        {
            if (AirBottleFraction <= 0f) return 0f;
            float rate = BlowRateAtDepth(depth) * math.clamp(AirBottleFraction * 2.0f, 0.2f, 1.0f);
            float before = MbtAirFraction;
            MbtAirFraction = math.min(1f, MbtAirFraction + rate * dt);
            float added = MbtAirFraction - before;
            AirBottleFraction = math.max(0f, AirBottleFraction - added * 0.35f);
            UpdateCellFloodFractions();
            return added;
        }

        public void RefillAirBottles(float dt)
        {
            AirBottleFraction = math.min(1f, AirBottleFraction + 0.01f * dt);
        }

        /// <summary>Total mass and local CoM from dry hull, internal tanks and exported floodwater points.</summary>
        public void ComputeMassAndCoM(InternalMassPoint[] extraPoints, int extraCount, out float totalMass, out float3 coM)
        {
            float mass = DryMassKg;
            float3 moment = DryCoMLocal * DryMassKg;
            if (NegativeTankMassKg > 0f) { mass += NegativeTankMassKg; moment += NegTankLocal * NegativeTankMassKg; }
            if (BowTrimMassKg > 0f) { mass += BowTrimMassKg; moment += BowTrimLocal * BowTrimMassKg; }
            if (AftTrimMassKg > 0f) { mass += AftTrimMassKg; moment += AftTrimLocal * AftTrimMassKg; }
            for (int i = 0; i < extraCount; i++)
            {
                float m = extraPoints[i].MassKg;
                if (m <= 0f) continue;
                mass += m;
                moment += extraPoints[i].LocalPos * m;
            }
            totalMass = mass;
            coM = moment / math.max(1f, mass);
        }

        public static float3 InertiaTensorForMass(float totalMass)
        {
            float scale = totalMass / DryMassKg;
            float iRoll = 3.7e6f * scale;
            float iPitchYaw = 2.88e8f * scale;
            return new float3(iPitchYaw, iPitchYaw, iRoll);
        }

        // ------------------------------------------------------------------
        // Control surfaces (spec 5.5)
        // ------------------------------------------------------------------
        public const float StallAngleRad = 22.0f * math.PI / 180.0f;
        public const float FullStallAngleRad = 45.0f * math.PI / 180.0f;

        public static float LiftCoefficient(float alphaRad, out float inducedDragCoeff)
        {
            float a = math.abs(alphaRad);
            if (a <= StallAngleRad)
            {
                inducedDragCoeff = 0f;
                return 2.8f * math.sin(2f * alphaRad);
            }
            float clStall = 2.8f * math.sin(2f * StallAngleRad);
            float t = math.clamp((a - StallAngleRad) / (FullStallAngleRad - StallAngleRad), 0f, 1f);
            float cl = clStall + (0.4f - clStall) * t;
            inducedDragCoeff = 1.2f * math.sin(alphaRad) * math.sin(alphaRad) * t;
            return math.sign(alphaRad) * cl;
        }

        /// <summary>
        /// Lift (and induced drag) of a control surface. vLocal is fin velocity relative to water in ship-local axes.
        /// isRudder = false for horizontal dive planes (lift along +Y), true for vertical rudder (lift along +X).
        /// </summary>
        public static float3 ComputeFinForce(float3 vLocal, bool isRudder, float deflectionRad, float area, float submerged)
        {
            if (submerged <= 0f) return float3.zero;
            float vNormal = isRudder ? vLocal.x : vLocal.y;
            float vz = vLocal.z;
            float thetaFlow = math.atan2(-vNormal, math.abs(vz) + 0.01f);
            float signZ = vz >= 0f ? 1f : -1f;
            float alpha = thetaFlow + deflectionRad * signZ;
            float cl = LiftCoefficient(alpha, out float cdInduced);
            float v2 = vz * vz + vNormal * vNormal;
            float q = 0.5f * Rho * area * v2 * submerged;
            float lift = q * cl;
            float3 f = isRudder ? new float3(lift, 0f, 0f) : new float3(0f, lift, 0f);
            f.z -= q * cdInduced * signZ;
            return f;
        }

        public static float FinSubmergedFraction(float waveSurfaceY, float finWorldY, float radius = 0.9f)
        {
            return BuoyancyMath.Immersion(waveSurfaceY, finWorldY, radius);
        }

        // ------------------------------------------------------------------
        // Hull drag & propulsion (spec 5.4, 5.6)
        // ------------------------------------------------------------------
        public static float3 ComputeHullDrag(float3 vLocal, float submergedFraction, bool bowDoorsOpen)
        {
            float s = math.clamp(submergedFraction, 0.25f, 1.0f);
            float cdZ = CdZ * (bowDoorsOpen ? 1.03f : 1.0f);
            float q = 0.5f * Rho * s;
            return -q * new float3(
                Ax * CdX * vLocal.x * math.abs(vLocal.x),
                Ay * CdY * vLocal.y * math.abs(vLocal.y),
                Az * cdZ * vLocal.z * math.abs(vLocal.z));
        }

        public static float3 ComputeAngularDrag(float3 angVelLocal)
        {
            return -AngularDragCoeff * angVelLocal * math.abs(angVelLocal);
        }

        public float ComputeThrust()
        {
            float raw = DieselRunning
                ? DieselMaxThrustN * math.clamp(DieselThrottle, 0f, 1f)
                : ElectricMaxThrustN * ElectricThrottle;
            return raw * PropellerEfficiency;
        }

        /// <summary>Cavitation threshold RPM at the propeller depth (m).</summary>
        public static float CavitationRpm(float propDepth)
        {
            return RPMBase * math.sqrt(1.0f + math.max(0f, propDepth) / 10.04f);
        }

        public void UpdateCavitation(float propDepth, float throttleAbs)
        {
            CurrentRPM = RPMBase * math.abs(throttleAbs) * 2.0f; // 220 rpm at full throttle
            bool wasCav = IsCavitating;
            IsCavitating = CurrentRPM > CavitationRpm(propDepth);
            PropellerEfficiency = IsCavitating ? 0.90f : 1.0f;
            if (!wasCav && IsCavitating) { /* caller may log noise event */ }
        }

        /// <summary>Update crush depth stress. Returns true on the tick structural failure starts.</summary>
        public bool UpdateCrushDepth(float depth, float dt)
        {
            CurrentDepth = math.max(0f, depth);
            PressureWarning = CurrentDepth >= 100f;
            bool failed = false;
            if (CurrentDepth >= 200f)
            {
                float was = HullIntegrity;
                float rate = 2.0e-5f * (CurrentDepth - 200f) * (CurrentDepth - 200f);
                HullIntegrity = math.max(0f, HullIntegrity - rate * dt);
                CrushStressTimer += dt;
                if (was > 0f && HullIntegrity <= 0f)
                {
                    Imploded = true;
                    failed = true;
                }
            }
            else if (CurrentDepth < 100f)
            {
                CrushStressTimer = 0f;
            }
            return failed;
        }

        /// <summary>Slew the control surfaces toward their ordered angles at servo rate.</summary>
        public void SlewControls(float dt)
        {
            float step = ServoRateRadPerSec * dt;
            BowPlaneRad = MathUtil.MoveTowards(BowPlaneRad, BowPlaneOrderedRad, step);
            SternPlaneRad = MathUtil.MoveTowards(SternPlaneRad, SternPlaneOrderedRad, step);
            RudderRad = MathUtil.MoveTowards(RudderRad, RudderOrderedRad, step);
        }

        /// <summary>Static buoyancy (kg equivalent) for a level boat with origin at originY, surface at y=0.</summary>
        public float StaticBuoyantMassKg(float originY, float mbtAir)
        {
            float saved = MbtAirFraction;
            MbtAirFraction = mbtAir;
            UpdateCellFloodFractions();
            float depth = math.max(0f, -originY);
            float kg = 0f;
            for (int i = 0; i < CellCount; i++)
            {
                float3 wp = Cells[i].LocalPosition + new float3(0f, originY, 0f);
                float s = BuoyancyMath.SmoothVolume(BuoyancyMath.Immersion(0f, wp.y, Cells[i].VerticalRadius));
                kg += CellEffectiveVolume(i, depth) * s * Rho;
            }
            MbtAirFraction = saved;
            UpdateCellFloodFractions();
            return kg;
        }

        /// <summary>Full submerged displacement mass (all cells flooded/dry as configured).</summary>
        public static float TotalSubmergedMassKg => (PressureHullVolume + MbtVolume + TowerVolume) * Rho;
    }
}
