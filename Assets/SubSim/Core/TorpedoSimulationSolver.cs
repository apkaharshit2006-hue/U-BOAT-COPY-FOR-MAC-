using Unity.Mathematics;

namespace SubSim.Core
{
    public enum TorpedoModel : byte { G7a_T1, G7e_T2, G7e_T3, T5_Zaunkonig }
    public enum GuidanceMode : byte { Straight, FAT, LUT, AcousticHoming }
    public enum PistolMode : byte { AZ_ImpactOnly, MZ_MagneticAndImpact }
    public enum PistolGen : byte { Pi1, Pi1Plus, Pi2, Pi3 }

    public struct TorpedoSpec
    {
        public float SpeedMps;
        public float MaxRangeMeters;
        public float ArmingDistanceMeters;
        public float RadiatedDB;
        public bool Wakeless;
        public bool ColdWaterSensitive;
    }

    public struct TorpedoState
    {
        public bool IsActive;
        public int EntityId;
        public TorpedoModel Model;
        public GuidanceMode Guidance;
        public PistolMode Pistol;
        public PistolGen Gen;

        public float3 Position;
        public float3 Velocity;
        public float HeadingRad;
        public float OrderedHeadingRad;
        public float TubeHeadingRad;
        public float GyroAngleRad;

        public float CurrentSpeedMps;
        public float OrderedSpeedMps;
        public float MaxRangeMeters;
        public float ArmingDistanceMeters;
        public float DistanceTraveled;
        public float ActiveTime;
        public float VerticalVelocity;

        public float OrderedDepthMeters;
        public float DepthBiasMeters;
        public float PitchRad;

        public bool IsArmed;
        public bool IsDud;
        public bool IsMotorRunning;
        public bool HasWarmed;
        public bool HasDetonated;
        public bool ColdPenaltyApplied;

        // Pattern guidance (FAT / LUT)
        public float PatternStraightDist;
        public float PatternLegDist;
        public float PatternAxisHeadingRad;
        public float PatternLegTraveled;
        public float PatternHeadingTargetRad;
        public int PatternLegIndex;
        public int PatternTurnDir;

        // Acoustic homing (T5)
        public float HomingScanRange;
        public float HomingConeDeg;
        public int HomingTargetEntityId;

        public float RadiatedDB;
    }

    public struct DetonationEvent
    {
        public bool IsValid;
        public bool IsUnderKeel;
        public bool IsPremature;
        public bool IsDud;
        public float3 Position;
        public float3 Normal;
        public float YieldTNTKg;
        public float BreachArea;
        public float SpineShockDamage;
        public int EntityId;
        public int TorpedoEntityId;
    }

    /// <summary>
    /// Sub-Domain 4: torpedo ballistics, guidance, depth PID, acoustic homing and pistol detonation.
    /// Pool of 16 value-type torpedoes; zero GC allocations per tick.
    /// </summary>
    public sealed class TorpedoSimulationSolver
    {
        public const int MaxActiveTorpedoes = 16;
        public const float Rho = 1025.0f;
        public const float DefaultYieldTNTKg = 280.0f;
        public const float DepthKp = 0.06f;
        public const float DepthKd = 0.04f;
        public const float MaxPitchRad = 15.0f * math.PI / 180.0f;

        public const float MagneticSteelMassFactor = 2.25f;
        public const float MagneticThreshold = 1.0f;

        public readonly TorpedoState[] Torpedoes = new TorpedoState[MaxActiveTorpedoes];
        public int ActiveCount;

        public TorpedoSimulationSolver()
        {
            for (int i = 0; i < MaxActiveTorpedoes; i++) Torpedoes[i] = default;
        }

        public static TorpedoSpec GetSpec(TorpedoModel model, int g7aSpeedIndex = 1, bool coldWater = false, bool warmed = false)
        {
            TorpedoSpec s = default;
            switch (model)
            {
                case TorpedoModel.G7a_T1:
                    s.SpeedMps = g7aSpeedIndex == 0 ? 15.4f : (g7aSpeedIndex == 1 ? 20.6f : 22.6f);
                    s.MaxRangeMeters = g7aSpeedIndex == 0 ? 12000f : (g7aSpeedIndex == 1 ? 8000f : 6000f);
                    s.ArmingDistanceMeters = 180f;
                    s.RadiatedDB = 140f;
                    s.Wakeless = false;
                    s.ColdWaterSensitive = false;
                    break;
                case TorpedoModel.G7e_T2:
                    s.SpeedMps = 15.4f; s.MaxRangeMeters = 5000f; s.ArmingDistanceMeters = 180f;
                    s.RadiatedDB = 115f; s.Wakeless = true; s.ColdWaterSensitive = true;
                    break;
                case TorpedoModel.G7e_T3:
                    s.SpeedMps = 15.4f; s.MaxRangeMeters = 7500f; s.ArmingDistanceMeters = 180f;
                    s.RadiatedDB = 115f; s.Wakeless = true; s.ColdWaterSensitive = true;
                    break;
                default: // T5
                    s.SpeedMps = 12.6f; s.MaxRangeMeters = 5700f; s.ArmingDistanceMeters = 400f;
                    s.RadiatedDB = 112f; s.Wakeless = true; s.ColdWaterSensitive = true;
                    break;
            }
            if (coldWater && !warmed && s.ColdWaterSensitive)
            {
                s.SpeedMps *= 0.88f;
                s.MaxRangeMeters *= 0.75f;
            }
            return s;
        }

        public int Launch(float3 position, float tubeHeadingDeg, float gyroAngleDeg, float3 subVelocity, TorpedoModel model, GuidanceMode guidance,
            PistolMode pistol, PistolGen gen, float orderedDepthMeters, bool coldWater = false, bool warmed = false, int g7aSpeedIndex = 1,
            float depthBias = 0f)
        {
            int slot = -1;
            for (int i = 0; i < MaxActiveTorpedoes; i++)
            {
                if (!Torpedoes[i].IsActive) { slot = i; break; }
            }
            if (slot < 0) return -1;

            TorpedoSpec spec = GetSpec(model, g7aSpeedIndex, coldWater, warmed);
            float tubeRad = tubeHeadingDeg * math.PI / 180.0f;
            float3 tubeDir = new float3(math.sin(tubeRad), 0f, math.cos(tubeRad));
            float orderedHeading = Instruments.Normalize360(tubeHeadingDeg + gyroAngleDeg);

            ref TorpedoState t = ref Torpedoes[slot];
            t = default;
            t.IsActive = true;
            t.EntityId = 1000 + slot;
            t.Model = model;
            t.Guidance = guidance;
            t.Pistol = pistol;
            t.Gen = gen;
            t.Position = position;
            t.Velocity = subVelocity + tubeDir * 11.0f;
            t.TubeHeadingRad = tubeRad;
            t.OrderedHeadingRad = orderedHeading * math.PI / 180.0f;
            t.HeadingRad = tubeRad;
            t.GyroAngleRad = gyroAngleDeg * math.PI / 180.0f;
            t.CurrentSpeedMps = 11.0f;
            t.OrderedSpeedMps = spec.SpeedMps;
            t.MaxRangeMeters = spec.MaxRangeMeters;
            t.ArmingDistanceMeters = spec.ArmingDistanceMeters;
            t.RadiatedDB = spec.RadiatedDB;
            t.OrderedDepthMeters = orderedDepthMeters;
            t.DepthBiasMeters = depthBias;
            t.IsMotorRunning = true;
            t.HasWarmed = warmed;
            t.ColdPenaltyApplied = coldWater && !warmed && spec.ColdWaterSensitive;
            t.HomingScanRange = 1100f;
            t.HomingConeDeg = 60f;
            t.PatternStraightDist = 800f;
            t.PatternLegDist = 800f;
            t.PatternTurnDir = 1;
            t.PatternHeadingTargetRad = t.OrderedHeadingRad;
            ActiveCount++;
            return slot;
        }

        public int LaunchFromSub(float3 subPos, quaternion subRot, float3 subVel, float3 tubeLocalPos, bool sternTube, float gyroAngleDeg,
            TorpedoModel model, GuidanceMode guidance, PistolMode pistol, PistolGen gen, float orderedDepthMeters, bool coldWater = false, bool warmed = false)
        {
            float3 worldPos = subPos + math.rotate(subRot, tubeLocalPos);
            float subHeadingDeg = math.atan2(math.mul(subRot, new float3(0f, 0f, 1f)).x, math.mul(subRot, new float3(0f, 0f, 1f)).z) * Instruments.Rad2Deg;
            float tubeHeading = Instruments.Normalize360(subHeadingDeg + (sternTube ? 180f : 0f));
            return Launch(worldPos, tubeHeading, gyroAngleDeg, subVel, model, guidance, pistol, gen, orderedDepthMeters, coldWater, warmed);
        }

        /// <summary>Advance one torpedo analytically by dt. Caller handles hull SphereCast hit detection and pistol evaluation.</summary>
        public bool StepTorpedo(int index, float dt, WaveSampler waves, float waveTime, AcousticEmitter[] emitters, int emitterCount, out DetonationEvent detonation)
        {
            detonation = default;
            ref TorpedoState t = ref Torpedoes[index];
            if (!t.IsActive) return false;

            t.ActiveTime += dt;
            if (t.IsMotorRunning)
            {
                // Motor spool-up from the 11 m/s launch impulse to ordered speed (smooth, ~0.8 s).
                t.CurrentSpeedMps = MathUtil.MoveTowards(t.CurrentSpeedMps, t.OrderedSpeedMps, math.max(0.1f, (t.OrderedSpeedMps - 11.0f) / 0.8f) * dt);
            }
            else
            {
                t.CurrentSpeedMps = math.max(0f, t.CurrentSpeedMps - 4.0f * dt);
            }

            // Gyro turn after straight runout (15 m).
            if (t.DistanceTraveled >= Instruments.RunoutMeters && t.IsMotorRunning)
            {
                float maxYaw = t.CurrentSpeedMps / Instruments.TurnRadiusMeters;
                if (t.Guidance == GuidanceMode.AcousticHoming && t.DistanceTraveled >= t.ArmingDistanceMeters)
                {
                    UpdateAcousticHoming(ref t, emitters, emitterCount);
                }
                else if (t.Guidance == GuidanceMode.FAT || t.Guidance == GuidanceMode.LUT)
                {
                    UpdatePatternHeading(ref t);
                }
                else
                {
                    t.PatternHeadingTargetRad = t.OrderedHeadingRad;
                }
                t.HeadingRad = TurnToward(t.HeadingRad, t.PatternHeadingTargetRad, maxYaw * dt);
            }

            // Depth-keeping PD controller (wave-coupled).
            float yWave = waves.SurfaceElevation(t.Position.x, t.Position.z, waveTime);
            float dMeas = yWave - t.Position.y + t.DepthBiasMeters;
            float e = t.OrderedDepthMeters - dMeas;
            float theta = math.clamp(DepthKp * e + DepthKd * t.VerticalVelocity, -MaxPitchRad, MaxPitchRad);
            t.PitchRad = theta;
            if (t.IsMotorRunning)
            {
                t.VerticalVelocity = -t.CurrentSpeedMps * math.sin(theta);
            }
            else
            {
                t.VerticalVelocity = -t.CurrentSpeedMps * 0.5f; // nose-down sink after end of run
            }

            float3 dir = new float3(math.sin(t.HeadingRad), 0f, math.cos(t.HeadingRad));
            t.Velocity = dir * (t.CurrentSpeedMps * math.cos(theta)) + new float3(0f, t.VerticalVelocity, 0f);
            float3 prev = t.Position;
            t.Position += t.Velocity * dt;
            float moved = math.length(t.Position - prev);
            t.DistanceTraveled += moved;
            t.PatternLegTraveled += moved;

            if (t.DistanceTraveled >= t.ArmingDistanceMeters) t.IsArmed = true;

            // End of run: motor cuts, torpedo sinks and deactivates.
            if (t.IsMotorRunning && t.DistanceTraveled >= t.MaxRangeMeters)
            {
                t.IsMotorRunning = false;
                t.IsArmed = false;
            }
            if (!t.IsMotorRunning && t.Position.y < -250f)
            {
                Deactivate(index);
                return false;
            }
            if (t.ActiveTime > 300f)
            {
                Deactivate(index);
                return false;
            }
            return true;
        }

        private static float TurnToward(float current, float target, float maxStep)
        {
            float delta = Instruments.Normalize180((target - current) * Instruments.Rad2Deg) * Instruments.Deg2Rad;
            if (math.abs(delta) <= maxStep) return target;
            return current + math.sign(delta) * maxStep;
        }

        private void UpdatePatternHeading(ref TorpedoState t)
        {
            if (t.PatternLegIndex == 0)
            {
                if (t.PatternLegTraveled >= t.PatternStraightDist)
                {
                    t.PatternLegIndex = 1;
                    t.PatternLegTraveled = 0f;
                    if (t.Guidance == GuidanceMode.FAT)
                        t.PatternHeadingTargetRad = t.OrderedHeadingRad + math.PI; // 180 degree turn
                    else
                        t.PatternHeadingTargetRad = t.PatternAxisHeadingRad;
                }
                else
                {
                    t.PatternHeadingTargetRad = t.OrderedHeadingRad;
                }
                return;
            }
            // Alternate 180-degree legs.
            float headingErr = math.abs(Instruments.Normalize180((t.PatternHeadingTargetRad - t.HeadingRad) * Instruments.Rad2Deg));
            if (t.PatternLegTraveled >= t.PatternLegDist && headingErr < 5f)
            {
                t.PatternHeadingTargetRad = t.HeadingRad + math.PI;
                t.PatternLegTraveled = 0f;
            }
        }

        private void UpdateAcousticHoming(ref TorpedoState t, AcousticEmitter[] emitters, int emitterCount)
        {
            if (emitters == null) return;
            float bestLevel = float.MinValue;
            int bestEntity = -1;
            float bestBearing = t.HeadingRad;
            float forwardX = math.sin(t.HeadingRad), forwardZ = math.cos(t.HeadingRad);
            for (int i = 0; i < emitterCount; i++)
            {
                if (!emitters[i].IsActive) continue;
                float3 d = emitters[i].WorldPos - t.Position;
                float r = math.length(d);
                if (r > t.HomingScanRange) continue;
                float bearing = math.atan2(d.x, d.z);
                float rel = math.abs(Instruments.Normalize180((bearing - t.HeadingRad) * Instruments.Rad2Deg));
                if (rel > t.HomingConeDeg) continue;
                float level = emitters[i].SourceDB - 20.0f * math.log10(math.max(10f, r)) - 0.002f * r;
                if (level > bestLevel && level > 0f)
                {
                    bestLevel = level;
                    bestEntity = emitters[i].EntityId;
                    bestBearing = bearing;
                }
            }
            if (bestEntity >= 0)
            {
                t.HomingTargetEntityId = bestEntity;
                t.PatternHeadingTargetRad = bestBearing;
            }
        }

        public void Deactivate(int index)
        {
            if (!Torpedoes[index].IsActive) return;
            Torpedoes[index].IsActive = false;
            if (ActiveCount > 0) ActiveCount--;
        }

        public void ClearAll()
        {
            for (int i = 0; i < MaxActiveTorpedoes; i++) Torpedoes[i] = default;
            ActiveCount = 0;
        }

        public static float BaseDudProbability(PistolGen gen)
        {
            switch (gen)
            {
                case PistolGen.Pi1: return 0.25f;
                case PistolGen.Pi1Plus: return 0.14f;
                case PistolGen.Pi2: return 0.07f;
                default: return 0.03f;
            }
        }

        public static float MinimumImpactAngleRad(PistolGen gen)
        {
            switch (gen)
            {
                case PistolGen.Pi1: return 30.0f * Instruments.Deg2Rad;
                case PistolGen.Pi1Plus: return 24.0f * Instruments.Deg2Rad;
                case PistolGen.Pi2: return 18.0f * Instruments.Deg2Rad;
                default: return 18.0f * Instruments.Deg2Rad;
            }
        }

        /// <summary>6.1 Contact / impact pistol (AZ). dudRoll in [0,1) is a deterministic reliability roll.</summary>
        public static DetonationEvent EvaluateAzImpact(ref TorpedoState t, float3 hullNormal, float dudRoll, float3 hitPosition)
        {
            DetonationEvent ev = default;
            ev.Position = hitPosition;
            ev.Normal = hullNormal;
            ev.EntityId = t.HomingTargetEntityId;
            ev.TorpedoEntityId = t.EntityId;
            float3 vhat = math.normalize(t.Velocity);
            float3 nhat = math.normalize(hullNormal);
            float impactAngle = math.asin(math.clamp(math.abs(math.dot(vhat, nhat)), 0f, 1f));
            float dudP = BaseDudProbability(t.Gen) * (t.HasWarmed ? 0.25f : 1f);
            if (impactAngle < MinimumImpactAngleRad(t.Gen) || dudRoll < dudP)
            {
                ev.IsDud = true;
                ev.IsValid = false;
                t.IsDud = true;
                t.IsArmed = false;
                t.IsMotorRunning = false;
                return ev;
            }
            ev.IsValid = true;
            ev.YieldTNTKg = DefaultYieldTNTKg;
            ev.BreachArea = 6.0f;
            t.HasDetonated = true;
            return ev;
        }

        /// <summary>6.2 Magnetic pistol (MZ).</summary>
        public static DetonationEvent EvaluateMagneticPistol(ref TorpedoState t, bool underHull, float keelClearanceMeters, float pitchDeg, float geomagneticFactor, float dudRoll, float3 position)
        {
            DetonationEvent ev = default;
            ev.Position = position;
            ev.EntityId = t.HomingTargetEntityId;
            ev.TorpedoEntityId = t.EntityId;
            float clearance = math.max(0f, keelClearanceMeters);
            float flux = underHull ? MagneticSteelMassFactor / ((clearance + 0.5f) * (clearance + 0.5f)) : 0f;
            float noise = 0f;
            if (t.Gen == PistolGen.Pi1)
                noise = 0.35f * math.abs(math.sin(pitchDeg * Instruments.Deg2Rad)) * geomagneticFactor / (clearance + 1.0f);

            if (!underHull)
            {
                if (flux + noise >= MagneticThreshold)
                {
                    ev.IsValid = true;
                    ev.IsPremature = true;
                    ev.IsUnderKeel = false;
                    ev.YieldTNTKg = DefaultYieldTNTKg;
                    ev.BreachArea = 0f;
                    t.HasDetonated = true;
                }
                return ev;
            }

            float dudP = BaseDudProbability(t.Gen) * (t.HasWarmed ? 0.25f : 1f);
            if (flux < MagneticThreshold)
            {
                // Too far below the keel: no detonation.
                return ev;
            }
            if (dudRoll < dudP)
            {
                ev.IsDud = true;
                t.IsDud = true;
                t.IsMotorRunning = false;
                return ev;
            }
            ev.IsValid = true;
            ev.IsUnderKeel = true;
            ev.YieldTNTKg = DefaultYieldTNTKg;
            ev.SpineShockDamage = 0.65f;
            ev.BreachArea = 4.0f;
            t.HasDetonated = true;
            return ev;
        }
    }
}
