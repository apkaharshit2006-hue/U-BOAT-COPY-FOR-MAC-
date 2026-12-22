using Unity.Mathematics;

namespace SubSim.Core
{
    public enum HydrophoneTier : byte { StandardHull = 0, KDB = 1, GHG_Balkon = 2 }
    public enum DecoyType : byte { BOLD_Pill = 0, Sieglinde_Mobile = 1, Thetis_Radar = 2 }
    public enum RadarBand : byte { Metric_1_5m = 0, Centimetric_10cm = 1 }
    public enum RWRTier : byte { None = 0, Metox = 1, Borkum = 2, Naxos = 3 }

    public struct AcousticEmitter
    {
        public bool IsActive;
        public int EntityId;
        public float3 WorldPos;
        public float3 Velocity;
        public float SourceDB;
        public float TargetStrengthBaseDB;
        public bool HasAlberichCoating;
        public bool IsTransient;
        public float RemainingLifetimeSec;
        // Extras
        public float DecayToDB;
        public bool IsDecoy;
        public float DecoyTargetStrengthDB;
        public float RadarCrossSection;
    }

    public struct HydrophoneContact
    {
        public int EntityId;
        public float TrueBearingDeg;
        public float MeasuredBearingDeg;
        public float SNR_DB;
        public float DistanceMeters;
    }

    public struct DecoyState
    {
        public bool IsActive;
        public int EmitterIndex;
        public DecoyType Type;
        public float3 WorldPos;
        public float3 Velocity;
        public float HeadingRad;
        public float OrderedDepthMeters;
        public float RemainingLifeSec;
    }

    public struct DepthChargeState
    {
        public bool IsActive;
        public float3 WorldPos;
        public float SinkRateMps;
        public float SetDepthMeters;
        public float ExplosiveYieldTNTKg;
        public bool IsHedgehogContact;
    }

    public struct RWRState
    {
        public RWRTier Tier;
        public bool IsMastRaised;
        public bool IsPoweredOn;
        public bool IsBroken;
        public bool SignalDetectedMetric;
        public bool SignalDetectedCentimetric;
        public float StrongestSignalStrength;
        public bool IsLeakingMetoxOscillator;
    }

    /// <summary>
    /// Sub-Domain 6: physical acoustics, thermocline, hydrophone arrays, ASDIC, decoys,
    /// radar horizon / RWR and depth charge Cole shockwaves. Zero allocations per tick.
    /// </summary>
    public sealed class AcousticsAndCombatSolver
    {
        public const float Rho = 1025.0f;
        public const float G = 9.81f;
        public const float MaskIsolationDB = 48.0f;
        public const float PingSourceLevelDB = 215.0f;
        public const float ThermoclineHalfWidth = 4.0f;
        public const float ImpulsePerMPa = 150000.0f; // N*s per MPa (a 16 MPa charge at 15 m gives ~3 m/s to 769 t)

        public const int MaxEmitters = 64;
        public const int MaxDepthCharges = 48;
        public const int MaxDecoys = 16;
        public const int MaxContacts = 32;

        public readonly AcousticEmitter[] Emitters = new AcousticEmitter[MaxEmitters];
        public readonly DecoyState[] Decoys = new DecoyState[MaxDecoys];
        public readonly DepthChargeState[] DepthCharges = new DepthChargeState[MaxDepthCharges];
        public readonly HydrophoneContact[] Contacts = new HydrophoneContact[MaxContacts];
        public int ContactCount;

        public float ThermoclineDepth = 60.0f;
        public int SeaState = 3;
        public int LastEmitterIndex = -1;
        public int LastDetonationCount = 0;

        // ------------------------------------------------------------------
        // Static propagation / sensor math
        // ------------------------------------------------------------------
        public static float TransmissionLoss(float rangeMeters)
        {
            float r = math.max(1.0f, rangeMeters);
            return 20.0f * math.log10(math.min(r, 200.0f))
                 + 10.0f * math.log10(math.max(1.0f, r / 200.0f))
                 + 0.0005f * r;
        }

        public static float AmbientNoiseDB(int seaState)
        {
            return 52.0f + 4.2f * seaState;
        }

        private static float ThermoWeight(float depthMeters, float thermocline)
        {
            return math.clamp((math.max(0f, depthMeters) - thermocline + ThermoclineHalfWidth) / (2f * ThermoclineHalfWidth), 0f, 1f);
        }

        public static float ThermoPassiveLoss(float emitterDepth, float receiverDepth, float thermocline)
        {
            return 16.0f * math.abs(ThermoWeight(emitterDepth, thermocline) - ThermoWeight(receiverDepth, thermocline));
        }

        public static float ThermoActiveTwoWayLoss(float emitterDepth, float receiverDepth, float thermocline)
        {
            return 24.0f * math.abs(ThermoWeight(emitterDepth, thermocline) - ThermoWeight(receiverDepth, thermocline));
        }

        public static float BafflePenalty(HydrophoneTier tier, float bearingRelDeg, out float arrayGainDB, out float angularErrorDeg)
        {
            float a = math.abs(Instruments.Normalize180(bearingRelDeg));
            switch (tier)
            {
                case HydrophoneTier.KDB:
                    arrayGainDB = 6f; angularErrorDeg = 2.5f;
                    if (a < 12f) return -18f;
                    if (a > 152f) return -28f;
                    return 0f;
                case HydrophoneTier.GHG_Balkon:
                    arrayGainDB = 10f; angularErrorDeg = 1.5f;
                    if (a > 155f) return -25f;
                    return 0f;
                default:
                    arrayGainDB = 0f; angularErrorDeg = 6.0f;
                    if (a < 20f) return -25f;
                    if (a > 145f) return -30f;
                    return 0f;
            }
        }

        public static float OwnMaskFloor(float ownSourceDB)
        {
            return ownSourceDB - MaskIsolationDB;
        }

        /// <summary>Passive SNR for a broadband emitter (see spec 4.4).</summary>
        public static float PassiveSNR(float sourceDB, float rangeMeters, float emitterDepth, float receiverDepth, float thermoclineDepth,
            float bearingRelDeg, int seaState, float ownSourceDB, HydrophoneTier tier)
        {
            float noiseFloor = math.max(AmbientNoiseDB(seaState), OwnMaskFloor(ownSourceDB));
            float penalty = BafflePenalty(tier, bearingRelDeg, out float gain, out _);
            return sourceDB - TransmissionLoss(rangeMeters)
                 - ThermoPassiveLoss(emitterDepth, receiverDepth, thermoclineDepth)
                 - penalty + gain - noiseFloor;
        }

        public static float TargetStrength(float aspectAngleRad, bool hasAlberich)
        {
            float ts = 3.0f + 12.0f * math.abs(math.sin(aspectAngleRad));
            if (hasAlberich) ts -= 10.0f;
            return ts;
        }

        public static float ActiveEchoExcess(float pingSourceLevelDB, float rangeMeters, float aspectAngleRad, bool hasAlberich,
            float escortNoiseFloorDB, float emitterDepth, float receiverDepth, float thermoclineDepth)
        {
            return pingSourceLevelDB - 2.0f * TransmissionLoss(rangeMeters)
                 - ThermoActiveTwoWayLoss(emitterDepth, receiverDepth, thermoclineDepth)
                 + TargetStrength(aspectAngleRad, hasAlberich) - escortNoiseFloorDB;
        }

        public static float ComputeOwnSourceDB(bool silentRunning, bool dieselRunning, bool cavitating, float rpm, bool pumpActive,
            bool doorOrReload, bool emergencyBlow, bool elasticMounts)
        {
            float db = silentRunning ? 78.0f : (dieselRunning ? 128.0f : 92.0f);
            if (!dieselRunning && elasticMounts) db -= 6.0f;
            if (rpm > 0f) db += 20.0f * math.log10(math.max(1.0f, rpm / 40.0f));
            if (cavitating) db += 24.0f;
            if (pumpActive) db += 18.0f;
            if (doorOrReload) db += 12.0f;
            if (emergencyBlow) db += 35.0f;
            return db;
        }

        public static float RadarHorizonMeters(float radarHeight, float targetHeight)
        {
            return 3570.0f * (math.sqrt(math.max(0f, radarHeight)) + math.sqrt(math.max(0f, targetHeight)));
        }

        public static float RadarRCS(bool surfaced, bool mastOnly, float highestExposedY, float waveY, int seaState)
        {
            if (highestExposedY < waveY - 0.15f) return 0f;
            float rcs = surfaced ? 30.0f : (mastOnly ? 1.0f : 0f);
            float clutter = 0.25f * seaState;
            if (rcs <= clutter) return 0f;
            return rcs;
        }

        public static void UpdateRwr(ref RWRState rwr, float subDepthMeters, bool metricSignal, bool centimetricSignal, float signalStrength)
        {
            if (rwr.Tier == RWRTier.None)
            {
                rwr.SignalDetectedMetric = rwr.SignalDetectedCentimetric = false;
                rwr.StrongestSignalStrength = 0f;
                return;
            }
            rwr.IsLeakingMetoxOscillator = rwr.Tier == RWRTier.Metox && rwr.IsPoweredOn;
            if (rwr.IsMastRaised && subDepthMeters > 15.0f)
            {
                rwr.IsBroken = true;
                rwr.IsMastRaised = false;
            }
            if (!rwr.IsPoweredOn || rwr.IsBroken)
            {
                rwr.SignalDetectedMetric = rwr.SignalDetectedCentimetric = false;
                rwr.StrongestSignalStrength = 0f;
                return;
            }
            bool metricCapable = rwr.Tier == RWRTier.Metox || rwr.Tier == RWRTier.Borkum || rwr.Tier == RWRTier.Naxos;
            bool centimetricCapable = rwr.Tier == RWRTier.Naxos;
            rwr.SignalDetectedMetric = metricSignal && metricCapable;
            rwr.SignalDetectedCentimetric = centimetricSignal && centimetricCapable;
            rwr.StrongestSignalStrength = (rwr.SignalDetectedMetric || rwr.SignalDetectedCentimetric) ? signalStrength : 0f;
        }

        // ------------------------------------------------------------------
        // Emitters & transients
        // ------------------------------------------------------------------
        public int AddEmitter(int entityId, float3 worldPos, float sourceDB, float targetStrength, bool isTransient, float lifetimeSec, float decayToDB)
        {
            for (int i = 0; i < MaxEmitters; i++)
            {
                if (Emitters[i].IsActive) continue;
                Emitters[i] = new AcousticEmitter
                {
                    IsActive = true,
                    EntityId = entityId,
                    WorldPos = worldPos,
                    Velocity = float3.zero,
                    SourceDB = sourceDB,
                    TargetStrengthBaseDB = targetStrength,
                    HasAlberichCoating = false,
                    IsTransient = isTransient,
                    RemainingLifetimeSec = lifetimeSec,
                    DecayToDB = decayToDB
                };
                LastEmitterIndex = i;
                return i;
            }
            LastEmitterIndex = -1;
            return -1;
        }

        public void UpdateEmitters(float dt)
        {
            for (int i = 0; i < MaxEmitters; i++)
            {
                ref AcousticEmitter e = ref Emitters[i];
                if (!e.IsActive) continue;
                if (e.IsTransient)
                {
                    float lifetime = math.max(0.001f, e.RemainingLifetimeSec);
                    float t = dt / lifetime;
                    e.SourceDB = math.lerp(e.DecayToDB, e.SourceDB, math.max(0f, 1f - t));
                    e.RemainingLifetimeSec -= dt;
                    if (e.RemainingLifetimeSec <= 0f)
                    {
                        e.IsActive = false;
                    }
                }
                else if (e.IsDecoy && e.RemainingLifetimeSec > 0f)
                {
                    e.RemainingLifetimeSec -= dt;
                }
            }
        }

        public void ClearAll()
        {
            for (int i = 0; i < MaxEmitters; i++) Emitters[i] = default;
            for (int i = 0; i < MaxDecoys; i++) Decoys[i] = default;
            for (int i = 0; i < MaxDepthCharges; i++) DepthCharges[i] = default;
            ContactCount = 0;
            LastEmitterIndex = -1;
        }

        // ------------------------------------------------------------------
        // Decoys (spec 6)
        // ------------------------------------------------------------------
        public int DeployDecoy(DecoyType type, float3 worldPos, float headingRad, float orderedDepthMeters, int entityId)
        {
            int slot = -1;
            for (int i = 0; i < MaxDecoys; i++) if (!Decoys[i].IsActive) { slot = i; break; }
            if (slot < 0) return -1;

            int emitterIndex = -1;
            if (type == DecoyType.BOLD_Pill)
            {
                emitterIndex = AddEmitter(entityId, worldPos, 124f, 10f, true, 720f, 85f);
                if (emitterIndex >= 0)
                {
                    Emitters[emitterIndex].IsDecoy = true;
                    Emitters[emitterIndex].DecoyTargetStrengthDB = 10f;
                }
                Decoys[slot] = new DecoyState
                {
                    IsActive = true,
                    EmitterIndex = emitterIndex,
                    Type = type,
                    WorldPos = worldPos,
                    Velocity = float3.zero,
                    HeadingRad = headingRad,
                    OrderedDepthMeters = orderedDepthMeters,
                    RemainingLifeSec = 720f
                };
            }
            else if (type == DecoyType.Sieglinde_Mobile)
            {
                float3 v = new float3(math.sin(headingRad), 0f, math.cos(headingRad)) * 3.1f;
                emitterIndex = AddEmitter(entityId, worldPos, 134f, 6f, false, 1500f, 134f);
                if (emitterIndex >= 0)
                {
                    Emitters[emitterIndex].Velocity = v;
                    Emitters[emitterIndex].IsDecoy = true;
                    Emitters[emitterIndex].DecoyTargetStrengthDB = 6f;
                    Emitters[emitterIndex].RemainingLifetimeSec = 1500f;
                }
                Decoys[slot] = new DecoyState
                {
                    IsActive = true,
                    EmitterIndex = emitterIndex,
                    Type = type,
                    WorldPos = worldPos,
                    Velocity = v,
                    HeadingRad = headingRad,
                    OrderedDepthMeters = orderedDepthMeters,
                    RemainingLifeSec = 1500f
                };
            }
            else
            {
                emitterIndex = AddEmitter(entityId, worldPos, 0f, 0f, false, 1800f, 0f);
                if (emitterIndex >= 0)
                {
                    Emitters[emitterIndex].IsDecoy = true;
                    Emitters[emitterIndex].RadarCrossSection = 20f;
                    Emitters[emitterIndex].RemainingLifetimeSec = 1800f;
                }
                Decoys[slot] = new DecoyState
                {
                    IsActive = true,
                    EmitterIndex = emitterIndex,
                    Type = type,
                    WorldPos = worldPos,
                    Velocity = float3.zero,
                    HeadingRad = headingRad,
                    OrderedDepthMeters = 0f,
                    RemainingLifeSec = 1800f
                };
            }
            return slot;
        }

        public void StepDecoys(float dt, WaveSampler waves, float waveTime)
        {
            for (int i = 0; i < MaxDecoys; i++)
            {
                ref DecoyState d = ref Decoys[i];
                if (!d.IsActive) continue;
                d.RemainingLifeSec -= dt;
                switch (d.Type)
                {
                    case DecoyType.BOLD_Pill:
                        d.Velocity = float3.zero;
                        d.WorldPos.y += 0.15f * dt;
                        if (d.WorldPos.y >= 0f || d.RemainingLifeSec <= 0f)
                        {
                            DeactivateDecoy(i);
                            continue;
                        }
                        break;
                    case DecoyType.Sieglinde_Mobile:
                        d.WorldPos += d.Velocity * dt;
                        d.WorldPos.y = -d.OrderedDepthMeters;
                        if (d.RemainingLifeSec <= 0f)
                        {
                            DeactivateDecoy(i);
                            continue;
                        }
                        break;
                    case DecoyType.Thetis_Radar:
                        d.WorldPos.y = waves.SurfaceElevation(d.WorldPos.x, d.WorldPos.z, waveTime);
                        if (d.RemainingLifeSec <= 0f)
                        {
                            DeactivateDecoy(i);
                            continue;
                        }
                        break;
                }

                if (d.EmitterIndex >= 0 && d.EmitterIndex < MaxEmitters)
                {
                    ref AcousticEmitter e = ref Emitters[d.EmitterIndex];
                    e.WorldPos = d.WorldPos;
                    e.Velocity = d.Velocity;
                    if (d.Type == DecoyType.BOLD_Pill)
                    {
                        float life = math.max(0f, d.RemainingLifeSec);
                        e.SourceDB = life > 240f ? 124f : 85f + 39f * (life / 240f);
                        e.RemainingLifetimeSec = life;
                        e.DecayToDB = e.SourceDB;
                    }
                    else if (d.Type == DecoyType.Sieglinde_Mobile)
                    {
                        e.RemainingLifetimeSec = math.max(0f, d.RemainingLifeSec);
                    }
                }
            }
        }

        private void DeactivateDecoy(int i)
        {
            if (Decoys[i].EmitterIndex >= 0 && Decoys[i].EmitterIndex < MaxEmitters)
                Emitters[Decoys[i].EmitterIndex].IsActive = false;
            Decoys[i].IsActive = false;
        }

        // ------------------------------------------------------------------
        // Depth charges & Cole shockwave (spec 8)
        // ------------------------------------------------------------------
        public int DropDepthCharge(float3 worldPos, float sinkRate, float setDepthMeters, float yieldTntKg, bool isHedgehog)
        {
            for (int i = 0; i < MaxDepthCharges; i++)
            {
                if (DepthCharges[i].IsActive) continue;
                DepthCharges[i] = new DepthChargeState
                {
                    IsActive = true,
                    WorldPos = worldPos,
                    SinkRateMps = sinkRate,
                    SetDepthMeters = setDepthMeters,
                    ExplosiveYieldTNTKg = yieldTntKg,
                    IsHedgehogContact = isHedgehog
                };
                return i;
            }
            return -1;
        }

        public static float ColePeakPressureMPa(float tntKg, float distanceMeters)
        {
            float r = math.max(1.0f, distanceMeters);
            return 52.4f * math.pow(math.pow(math.max(0.01f, tntKg), 1.0f / 3.0f) / r, 1.13f);
        }

        public static float EffectivePressureMPa(float peakMPa, float subDepthMeters)
        {
            return peakMPa * (1.0f + math.max(0f, subDepthMeters) / 200.0f);
        }

        /// <summary>
        /// 50 Hz sinking and detonation. Applies breach/structural damage into the submarine solver and
        /// returns the accumulated world impulse on the submarine.
        /// </summary>
        public float3 StepDepthCharges(float dt, WaveSampler waves, float waveTime, float3 subPos, quaternion subRot, float subDepthMeters,
            InternalSystemsSolver sub, SubmarineHydrodynamics hydro)
        {
            float3 totalImpulse = float3.zero;
            LastDetonationCount = 0;

            float3 stern = subPos + math.rotate(subRot, new float3(0f, 0f, -32f));
            float3 bow = subPos + math.rotate(subRot, new float3(0f, 0f, 32f));
            float3 ab = bow - stern;
            float abLenSq = math.max(1e-4f, math.dot(ab, ab));

            for (int i = 0; i < MaxDepthCharges; i++)
            {
                ref DepthChargeState dc = ref DepthCharges[i];
                if (!dc.IsActive) continue;
                dc.WorldPos.y -= dc.SinkRateMps * dt;

                float t = math.clamp(math.dot(dc.WorldPos - stern, ab) / abLenSq, 0f, 1f);
                float3 closest = stern + ab * t;
                float r = math.length(closest - dc.WorldPos);

                bool detonate = dc.IsHedgehogContact ? (r <= 8f) : (-dc.WorldPos.y >= dc.SetDepthMeters);
                if (!detonate) continue;
                dc.IsActive = false;
                LastDetonationCount++;

                float localZ = -32f + 64f * t;
                float pPeak = ColePeakPressureMPa(dc.ExplosiveYieldTNTKg, r);
                float pEff = EffectivePressureMPa(pPeak, subDepthMeters);

                if (sub != null)
                {
                    int comp = sub.CompartmentAtLocalZ(localZ);
                    float3 localBreach = new float3(0f, -1.0f, localZ);
                    if (pEff >= 4.0f && pEff < 10.0f)
                    {
                        sub.AddLeak(comp, localBreach, 0.005f);
                        WarpAdjacentBulkheads(sub, comp, 0.05f);
                    }
                    else if (pEff >= 10.0f && pEff < 25.0f)
                    {
                        sub.AddLeak(comp, localBreach, 0.03f);
                        sub.AddLeak(comp, localBreach + new float3(0.3f, -0.4f, -0.5f), 0.03f);
                        WarpAdjacentBulkheads(sub, comp, 0.25f);
                        if (sub.Comps[1].HasBatteryBank && (comp == 1 || comp == 0 || comp == 2))
                            sub.Comps[1].BatteryIntegrity = math.max(0f, sub.Comps[1].BatteryIntegrity - 0.15f);
                        if (sub.Comps[3].HasBatteryBank && (comp == 3 || comp == 2 || comp == 4))
                            sub.Comps[3].BatteryIntegrity = math.max(0f, sub.Comps[3].BatteryIntegrity - 0.15f);
                        sub.HullIntegrity = math.max(0f, sub.HullIntegrity - 0.15f);
                    }
                    else if (pEff >= 25.0f)
                    {
                        sub.AddLeak(comp, localBreach, 0.20f);
                        sub.HullIntegrity = math.max(0f, sub.HullIntegrity - 0.50f);
                    }
                }
                if (hydro != null)
                {
                    float seaDepth = pEff >= 25f ? 0.4f : 0.15f;
                    hydro.HullIntegrity = math.max(0f, hydro.HullIntegrity - seaDepth * (1f - pEff / 100f));
                }

                float3 radial = closest - dc.WorldPos;
                float rl = math.length(radial);
                radial = rl > 1e-4f ? radial / rl : new float3(0f, 1f, 0f);
                totalImpulse += ImpulsePerMPa * pPeak * radial;

                // Lingering bubble-curtain masking emitter: 205 dB decaying to 90 dB over 15 s.
                AddEmitter(-1, dc.WorldPos, 205f, 0f, true, 15f, 90f);
            }
            return totalImpulse;
        }

        private static void WarpAdjacentBulkheads(InternalSystemsSolver sub, int comp, float amount)
        {
            for (int e = 0; e < InternalSystemsSolver.HatchCount; e++)
            {
                ref BulkheadHatch h = ref sub.Hatches[e];
                if (h.CompA != comp && h.CompB != comp) continue;
                h.BulkheadIntegrity = math.max(0f, h.BulkheadIntegrity - amount);
            }
        }

        // ------------------------------------------------------------------
        // Hydrophone contacts
        // ------------------------------------------------------------------
        public int BuildContacts(float3 subPos, float3 subForward, HydrophoneTier tier, float receiverDepth, int seaState,
            float ownSourceDB, float subHeadingDeg, float noiseOffset01)
        {
            ContactCount = 0;
            float penalty = 0f;
            for (int i = 0; i < MaxEmitters && ContactCount < MaxContacts; i++)
            {
                ref AcousticEmitter e = ref Emitters[i];
                if (!e.IsActive) continue;
                float3 d = e.WorldPos - subPos;
                float r = math.length(d);
                if (r < 1f) continue;
                float bearing = Instruments.Normalize360(math.atan2(d.x, d.z) * Instruments.Rad2Deg);
                float rel = Instruments.Normalize180(bearing - subHeadingDeg);
                float snr = PassiveSNR(e.SourceDB, r, -e.WorldPos.y, receiverDepth, ThermoclineDepth, rel, seaState, ownSourceDB, tier);
                if (snr <= 0f) continue;
                BafflePenalty(tier, rel, out _, out float errDeg);
                float measured = Instruments.Normalize360(bearing + (noiseOffset01 * 2f - 1f) * errDeg);
                Contacts[ContactCount++] = new HydrophoneContact
                {
                    EntityId = e.EntityId,
                    TrueBearingDeg = bearing,
                    MeasuredBearingDeg = measured,
                    SNR_DB = snr,
                    DistanceMeters = r
                };
            }
            return ContactCount;
        }
    }
}
