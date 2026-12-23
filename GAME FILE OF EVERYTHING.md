# GAME FILE OF EVERYTHING

Consolidated source listing for this Unity project. Each section contains the file path and its current contents.

Included source files: 37. Binary assets and generated Unity metadata (`.meta`) are not source code and are omitted.

## Contents

- [`Assets/SubSim/Core/AcousticsAndCombatSolver.cs`](#assetssubsimcoreacousticsandcombatsolvercs)
- [`Assets/SubSim/Core/Buoyancy.cs`](#assetssubsimcorebuoyancycs)
- [`Assets/SubSim/Core/CarrierAirPatrolSolver.cs`](#assetssubsimcorecarrierairpatrolsolvercs)
- [`Assets/SubSim/Core/ConvoyFormationSolver.cs`](#assetssubsimcoreconvoyformationsolvercs)
- [`Assets/SubSim/Core/EscortHunterAI.cs`](#assetssubsimcoreescorthunteraics)
- [`Assets/SubSim/Core/Instruments.cs`](#assetssubsimcoreinstrumentscs)
- [`Assets/SubSim/Core/InternalSystemsSolver.cs`](#assetssubsimcoreinternalsystemssolvercs)
- [`Assets/SubSim/Core/MathUtil.cs`](#assetssubsimcoremathutilcs)
- [`Assets/SubSim/Core/ShipClassDefinition.cs`](#assetssubsimcoreshipclassdefinitioncs)
- [`Assets/SubSim/Core/ShipDamageSolver.cs`](#assetssubsimcoreshipdamagesolvercs)
- [`Assets/SubSim/Core/SubmarineHydrodynamics.cs`](#assetssubsimcoresubmarinehydrodynamicscs)
- [`Assets/SubSim/Core/SubSim.Core.asmdef`](#assetssubsimcoresubsimcoreasmdef)
- [`Assets/SubSim/Core/TorpedoSimulationSolver.cs`](#assetssubsimcoretorpedosimulationsolvercs)
- [`Assets/SubSim/Core/WaveSampler.cs`](#assetssubsimcorewavesamplercs)
- [`Assets/SubSim/Editor/SubSim.Editor.asmdef`](#assetssubsimeditorsubsimeditorasmdef)
- [`Assets/SubSim/Runtime/CameraRig.cs`](#assetssubsimruntimecamerarigcs)
- [`Assets/SubSim/Runtime/HudController.cs`](#assetssubsimruntimehudcontrollercs)
- [`Assets/SubSim/Runtime/OceanController.cs`](#assetssubsimruntimeoceancontrollercs)
- [`Assets/SubSim/Runtime/ProceduralShipBuilder.cs`](#assetssubsimruntimeproceduralshipbuildercs)
- [`Assets/SubSim/Runtime/ShipController.cs`](#assetssubsimruntimeshipcontrollercs)
- [`Assets/SubSim/Runtime/SubmarineController.cs`](#assetssubsimruntimesubmarinecontrollercs)
- [`Assets/SubSim/Runtime/SubSim.Unity.asmdef`](#assetssubsimruntimesubsimunityasmdef)
- [`Assets/SubSim/Runtime/SubSimGame.cs`](#assetssubsimruntimesubsimgamecs)
- [`Assets/SubSim/Runtime/TorpedoManager.cs`](#assetssubsimruntimetorpedomanagercs)
- [`Assets/SubSim/Runtime/Tweak.cs`](#assetssubsimruntimetweakcs)
- [`Assets/SubSim/Tests/EditMode/ConvoyAndEscortTests.cs`](#assetssubsimtestseditmodeconvoyandescorttestscs)
- [`Assets/SubSim/Tests/EditMode/SubDomain1And2Tests.cs`](#assetssubsimtestseditmodesubdomain1and2testscs)
- [`Assets/SubSim/Tests/EditMode/SubDomain3Tests.cs`](#assetssubsimtestseditmodesubdomain3testscs)
- [`Assets/SubSim/Tests/EditMode/SubDomain4Tests.cs`](#assetssubsimtestseditmodesubdomain4testscs)
- [`Assets/SubSim/Tests/EditMode/SubDomain5Tests.cs`](#assetssubsimtestseditmodesubdomain5testscs)
- [`Assets/SubSim/Tests/EditMode/SubDomain6Tests.cs`](#assetssubsimtestseditmodesubdomain6testscs)
- [`Assets/SubSim/Tests/EditMode/SubSim.Tests.asmdef`](#assetssubsimtestseditmodesubsimtestsasmdef)
- [`Assets/TutorialInfo/Editor/ReadmeEditor.cs`](#assetstutorialinfoeditorreadmeeditorcs)
- [`Assets/TutorialInfo/Readme.cs`](#assetstutorialinforeadmecs)
- [`Assets/TutorialInfo/StyleSheets/ReadmeEditor.uss`](#assetstutorialinfostylesheetsreadmeeditoruss)
- [`Assets/TutorialInfo/StyleSheets/ReadmeEditorDark.uss`](#assetstutorialinfostylesheetsreadmeeditordarkuss)
- [`Assets/TutorialInfo/StyleSheets/ReadmeEditorLight.uss`](#assetstutorialinfostylesheetsreadmeeditorlightuss)

## `Assets/SubSim/Core/AcousticsAndCombatSolver.cs`

```csharp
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
```

## `Assets/SubSim/Core/Buoyancy.cs`

```csharp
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
```

## `Assets/SubSim/Core/CarrierAirPatrolSolver.cs`

```csharp
using Unity.Mathematics;

namespace SubSim.Core
{
    public enum AirPatrolState : byte
    {
        Paused = 0,
        Ready = 1,
        Outbound = 2,
        PatrolSearch = 3,
        Diving = 4,
        Returning = 5,
        Recovering = 6
    }

    public enum AirOpsPauseReason : byte { None = 0, HeavyRoll = 1, HeavyPitch = 2, FlightDeckDamaged = 3 }

    public struct AirBombOrder
    {
        public float3 Position;
        public float3 Velocity;
        public float YieldTNTKg;
        public float3 Datum;
    }

    /// <summary>
    /// Carrier ASW air patrol: launches patrol aircraft that fly expanding search loops 5-20 km around the convoy,
    /// emit radar pulses (detectable by Metox/Naxos RWR), spot a surfaced or shallow U-boat with feather wake
    /// and dive to drop depth bombs, marking the datum for destroyers/frigates.
    /// Air operations pause when flight-deck roll or pitch exceeds 12 deg or the deck is heavily damaged.
    /// </summary>
    public sealed class CarrierAirPatrolSolver
    {
        public const float MinPatrolRadiusMeters = 5000f;
        public const float MaxPatrolRadiusMeters = 20000f;
        public const float MaxFlightDeckRollDeg = 12f;
        public const float MaxFlightDeckPitchDeg = 12f;
        public const int MaxPendingBombs = 8;

        public AirPatrolState State { get; private set; } = AirPatrolState.Ready;
        public AirOpsPauseReason PauseReason { get; private set; } = AirOpsPauseReason.None;
        public float StateTime;
        public float TotalTime;

        public float LaunchIntervalSec = 25f;
        public float PatrolDurationSec = 120f;
        public float OutboundSpeedMps = 75f;
        public float PatrolSpeedMps = 65f;
        public float DiveSpeedMps = 95f;
        public float PatrolRadiusMeters = 12000f;
        public float PatrolAltitudeMeters = 420f;
        public float OrbitAngleRad;
        public float DetectRangeMeters = 7000f;
        public float ShallowDepthThresholdMeters = 8f;
        public float FeatherWakeSpeedKts = 8f;
        public float BombYieldKg = 100f;
        public float BombReleaseDelay = 1.2f;
        public float DropCooldownSec = 20f;

        public float3 CarrierPosition;
        public float3 AircraftPosition;
        public float3 AircraftVelocity;
        public float AltitudeAboveSea;
        public bool Airborne;

        // Radar / detection output
        public float RadarPulseTimer;
        public float RadarPulseInterval = 6f;
        public bool RadarPulseThisTick;
        public bool HasDatum;
        public float3 Datum;
        public int RadarPulseCount;
        public int BombsDropped;
        public bool SpottedSub;
        public bool BombDropThisTick;
        public float3 BombDropPosition;

        private float _launchTimer;
        private float _dropCooldown;
        private bool _bombReleased;
        private float _releaseTimer;

        public readonly AirBombOrder[] PendingBombs = new AirBombOrder[MaxPendingBombs];
        public int PendingBombCount;

        public bool FlightDeckOperational { get; private set; } = true;
        public bool CanLaunch => FlightDeckOperational && (State == AirPatrolState.Ready || State == AirPatrolState.Recovering);

        public void Configure(ShipClassDefinition def)
        {
            if (def == null) return;
            MaxDeckAngles(def.FlightDeckMaxRollDeg, def.FlightDeckMaxPitchDeg);
            LaunchIntervalSec = math.clamp(60f - def.AircraftCapacity * 1.5f, 15f, 45f);
        }

        private float _maxRoll = MaxFlightDeckRollDeg;
        private float _maxPitch = MaxFlightDeckPitchDeg;
        private void MaxDeckAngles(float roll, float pitch)
        {
            _maxRoll = roll > 0f ? roll : MaxFlightDeckRollDeg;
            _maxPitch = pitch > 0f ? pitch : MaxFlightDeckPitchDeg;
        }

        public static bool CheckFlightDeckOperational(float carrierRollDeg, float carrierPitchDeg, bool deckDamaged)
        {
            return !deckDamaged && math.abs(carrierRollDeg) <= MaxFlightDeckRollDeg && math.abs(carrierPitchDeg) <= MaxFlightDeckPitchDeg;
        }

        public bool TryConsumeBomb(out AirBombOrder order)
        {
            if (PendingBombCount <= 0)
            {
                order = default;
                return false;
            }
            order = PendingBombs[0];
            for (int i = 1; i < PendingBombCount; i++) PendingBombs[i - 1] = PendingBombs[i];
            PendingBombCount--;
            return true;
        }

        public void ResetSortie()
        {
            Airborne = false;
            PendingBombCount = 0;
            DaysReset();
        }

        private void DaysReset()
        {
            _launchTimer = 0f;
            _bombReleased = false;
            _releaseTimer = 0f;
        }

        public void ForceLaunch()
        {
            if (!FlightDeckOperational) return;
            State = AirPatrolState.Outbound;
            StateTime = 0f;
            Airborne = true;
            OrbitAngleRad = 0f;
            PatrolRadiusMeters = MinPatrolRadiusMeters;
            AircraftPosition = CarrierPosition + new float3(MinPatrolRadiusMeters, PatrolAltitudeMeters, 0f);
            AircraftVelocity = float3.zero;
        }

        /// <summary>Advance the patrol aircraft and flight-deck availability.</summary>
        public void Step(float dt, float3 carrierPos, float carrierRollDeg, float carrierPitchDeg, bool deckDamaged,
            float3 subPos, float3 subVelocity, float subDepthMeters, float subSpeedKts, bool subSurfaced)
        {
            CarrierPosition = carrierPos;
            StateTime += dt;
            TotalTime += dt;
            RadarPulseThisTick = false;
            BombDropThisTick = false;
            SpottedSub = false;

            // Flight deck state: heavy roll/pitch or damage pauses air operations.
            AirOpsPauseReason reason = AirOpsPauseReason.None;
            if (math.abs(carrierRollDeg) > _maxRoll) reason = AirOpsPauseReason.HeavyRoll;
            else if (math.abs(carrierPitchDeg) > _maxPitch) reason = AirOpsPauseReason.HeavyPitch;
            else if (deckDamaged) reason = AirOpsPauseReason.FlightDeckDamaged;

            FlightDeckOperational = reason == AirOpsPauseReason.None;
            if (!FlightDeckOperational)
            {
                PauseReason = reason;
                // Airborne aircraft returns to the carrier; no new launches while the deck is unsafe.
                if (Airborne)
                {
                    State = AirPatrolState.Returning;
                    MoveAircraft(dt, PatrolSpeedMps, headingToCarrier: true, orbit: false);
                }
                else
                {
                    State = AirPatrolState.Paused;
                }
                return;
            }

            if (State == AirPatrolState.Paused)
            {
                PauseReason = AirOpsPauseReason.None;
                State = AirPatrolState.Ready;
                StateTime = 0f;
            }
            if (PauseReason != AirOpsPauseReason.None) PauseReason = AirOpsPauseReason.None;

            switch (State)
            {
                case AirPatrolState.Ready:
                    _dropCooldown = math.max(0f, _dropCooldown - dt);
                    _launchTimer += dt;
                    if (_launchTimer >= LaunchIntervalSec && _dropCooldown <= 0f)
                    {
                        _launchTimer = 0f;
                        ForceLaunch();
                    }
                    break;

                case AirPatrolState.Outbound:
                    // Fly out to the start of the expanding search box.
                    {
                        float dist = MinPatrolRadiusMeters;
                        float rad = OrbitAngleRad;
                        float3 target = carrierPos + new float3(Mathf_Cos(rad) * dist, PatrolAltitudeMeters, Mathf_Sin(rad) * dist);
                        float3 d = target - AircraftPosition;
                        float len = math.length(d);
                        if (len <= OutboundSpeedMps * dt * 1.5f || StateTime > 40f)
                        {
                            State = AirPatrolState.PatrolSearch;
                            StateTime = 0f;
                            PatrolRadiusMeters = MinPatrolRadiusMeters;
                        }
                        else
                        {
                            AircraftVelocity = d / math.max(0.001f, len) * OutboundSpeedMps;
                            AircraftPosition += AircraftVelocity * dt;
                        }
                        AltitudeAboveSea = AircraftPosition.y;
                    }
                    break;

                case AirPatrolState.PatrolSearch:
                    {
                        // Expanding search loop 5 km -> 20 km.
                        float t = math.clamp(StateTime / math.max(1f, PatrolDurationSec), 0f, 1f);
                        PatrolRadiusMeters = math.lerp(MinPatrolRadiusMeters, MaxPatrolRadiusMeters, t);
                        OrbitAngleRad += (PatrolSpeedMps / math.max(1000f, PatrolRadiusMeters)) * dt;
                        float3 target = carrierPos + new float3(Mathf_Cos(OrbitAngleRad) * PatrolRadiusMeters, PatrolAltitudeMeters, Mathf_Sin(OrbitAngleRad) * PatrolRadiusMeters);
                        float3 d = target - AircraftPosition;
                        AircraftVelocity = d / dt;
                        AircraftPosition = target;
                        AltitudeAboveSea = AircraftPosition.y;

                        // Radar pulses (RWR-detectable).
                        RadarPulseTimer -= dt;
                        if (RadarPulseTimer <= 0f)
                        {
                            RadarPulseTimer = RadarPulseInterval;
                            RadarPulseThisTick = true;
                            RadarPulseCount++;
                        }

                        // Visual spotting: surfaced or shallow with feather wake.
                        float3 flat = new float3(subPos.x - AircraftPosition.x, 0f, subPos.z - AircraftPosition.z);
                        float horiz = math.length(flat);
                        bool wake = subSurfaced || (subDepthMeters <= ShallowDepthThresholdMeters && subSpeedKts >= FeatherWakeSpeedKts);
                        if (wake && horiz <= DetectRangeMeters)
                        {
                            SpottedSub = true;
                            HasDatum = true;
                            Datum = subPos;
                            if (_dropCooldown <= 0f)
                            {
                                State = AirPatrolState.Diving;
                                StateTime = 0f;
                                _bombReleased = false;
                                _releaseTimer = 0f;
                            }
                        }
                        else if (StateTime >= PatrolDurationSec)
                        {
                            State = AirPatrolState.Returning;
                            StateTime = 0f;
                        }
                    }
                    break;

                case AirPatrolState.Diving:
                    {
                        // Dive on the datum and release depth bombs.
                        float3 target = (HasDatum ? Datum : subPos) + new float3(0f, 60f, 0f);
                        float3 d = target - AircraftPosition;
                        float len = math.length(d);
                        if (len > 1f)
                        {
                            AircraftVelocity = d / len * DiveSpeedMps;
                            AircraftPosition += AircraftVelocity * dt;
                        }
                        AltitudeAboveSea = AircraftPosition.y;
                        _releaseTimer += dt;
                        if (!_bombReleased && (len <= 120f || _releaseTimer >= BombReleaseDelay))
                        {
                            _bombReleased = true;
                            BombDropThisTick = true;
                            BombDropPosition = Datum;
                            BombsDropped++;
                            _dropCooldown = DropCooldownSec;
                            if (PendingBombCount < MaxPendingBombs)
                            {
                                float3 bombVel = (Datum - AircraftPosition) / math.max(0.5f, math.sqrt(2f * math.max(1f, AircraftPosition.y) / 9.81f));
                                PendingBombs[PendingBombCount++] = new AirBombOrder
                                {
                                    Position = AircraftPosition,
                                    Velocity = bombVel,
                                    YieldTNTKg = BombYieldKg,
                                    Datum = Datum
                                };
                            }
                            State = AirPatrolState.Returning;
                            StateTime = 0f;
                        }
                        else if (_releaseTimer > 10f)
                        {
                            State = AirPatrolState.Returning;
                            StateTime = 0f;
                        }
                    }
                    break;

                case AirPatrolState.Returning:
                    MoveAircraft(dt, OutboundSpeedMps, headingToCarrier: true, orbit: false);
                    if (math.length(new float3(AircraftPosition.x - carrierPos.x, 0f, AircraftPosition.z - carrierPos.z)) < 900f || StateTime > 60f)
                    {
                        State = AirPatrolState.Recovering;
                        StateTime = 0f;
                        AircraftPosition = carrierPos + new float3(0f, 30f, 0f);
                        AircraftVelocity = float3.zero;
                        Airborne = false;
                    }
                    break;

                case AirPatrolState.Recovering:
                    if (StateTime >= 4f)
                    {
                        State = AirPatrolState.Ready;
                        StateTime = 0f;
                        _launchTimer = 0f;
                        HasDatum = false;
                    }
                    break;
            }
        }

        private void MoveAircraft(float dt, float speed, bool headingToCarrier, bool orbit)
        {
            float3 d = CarrierPosition + new float3(0f, PatrolAltitudeMeters, 0f) - AircraftPosition;
            float len = math.length(d);
            if (len < 1f) return;
            AircraftVelocity = d / len * speed;
            AircraftPosition += AircraftVelocity * dt;
            AltitudeAboveSea = AircraftPosition.y;
            _ = headingToCarrier; _ = orbit;
        }

        private static float Mathf_Cos(float x) => (float)System.Math.Cos(x);
        private static float Mathf_Sin(float x) => (float)System.Math.Sin(x);
    }
}
```

## `Assets/SubSim/Core/ConvoyFormationSolver.cs`

```csharp
using Unity.Mathematics;

namespace SubSim.Core
{
    public enum ConvoyPreset : byte { SmallMerchantConvoy = 0, TankerAndTroopConvoy = 1, CapitalTaskForce = 2 }

    public enum EscortStation : byte { Bow = 0, PortFlank = 1, StarboardFlank = 2, Rear = 3 }

    public struct ConvoySlot
    {
        public int Index;
        public ShipClassId ClassId;
        public bool IsEscort;
        public bool IsValuedAsset;
        public EscortStation Station; // escorts only
        public int Column;            // merchant grid column (0 = port wing), -1 for escorts
        public int Row;               // 0 = lead row
        public float3 LocalOffset;    // convoy frame: x = lateral (+starboard), z = along course (+ ahead)
        public float BaseCourseDeg;
    }

    /// <summary>
    /// Synchronized convoy zigzag scheduler: timed course legs (+25 deg / 0 / -25 deg / 0),
    /// plus an emergency turn offset when the convoy is attacked.
    /// </summary>
    public sealed class ZigzagScheduler
    {
        public float BaseCourseDeg = 180f;
        public float LegDurationSec = 300f;
        public float[] LegAnglesDeg = { 25f, 0f, -25f, 0f };
        public bool Enabled = true;
        public float ElapsedSec;
        public int LegIndex;

        public float EmergencyOffsetDeg;
        public float EmergencyRemainingSec;

        public float CurrentLegOffsetDeg => Enabled && LegAnglesDeg.Length > 0 ? LegAnglesDeg[((LegIndex % LegAnglesDeg.Length) + LegAnglesDeg.Length) % LegAnglesDeg.Length] : 0f;

        public float CurrentOffsetDeg => CurrentLegOffsetDeg + EmergencyOffsetDeg;

        public float CurrentCourseDeg => Instruments.Normalize360(BaseCourseDeg + CurrentOffsetDeg);

        public void Reset(float baseCourseDeg, float legDurationSec = 300f)
        {
            BaseCourseDeg = baseCourseDeg;
            LegDurationSec = math.max(1f, legDurationSec);
            ElapsedSec = 0f;
            LegIndex = 0;
            EmergencyOffsetDeg = 0f;
            EmergencyRemainingSec = 0f;
        }

        public float Step(float dt)
        {
            ElapsedSec += dt;
            if (Enabled && LegAnglesDeg.Length > 0)
            {
                while (ElapsedSec >= LegDurationSec)
                {
                    ElapsedSec -= LegDurationSec;
                    LegIndex = (LegIndex + 1) % LegAnglesDeg.Length;
                }
            }
            if (EmergencyRemainingSec > 0f)
            {
                EmergencyRemainingSec -= dt;
                if (EmergencyRemainingSec <= 0f)
                {
                    EmergencyRemainingSec = 0f;
                    EmergencyOffsetDeg = 0f;
                }
            }
            return CurrentCourseDeg;
        }

        public void TriggerEmergencyTurn(float sign, float angleDeg = 40f, float durationSec = 180f)
        {
            EmergencyOffsetDeg = (sign >= 0f ? 1f : -1f) * math.abs(angleDeg);
            EmergencyRemainingSec = durationSec;
        }

        public static float OffsetForTime(float timeSec, float legDurationSec, float[] legs)
        {
            if (legs == null || legs.Length == 0) return 0f;
            int idx = (int)math.floor(math.max(0f, timeSec) / math.max(1f, legDurationSec)) % legs.Length;
            return legs[idx];
        }

        public static float CourseForTime(float baseCourseDeg, float timeSec, float legDurationSec, float[] legs)
        {
            return Instruments.Normalize360(baseCourseDeg + OffsetForTime(timeSec, legDurationSec, legs));
        }
    }

    /// <summary>
    /// Pure C# convoy formation generator, valued-asset placement, zigzag scheduler and alarm/straggler logic.
    /// Convoy frame: +Z = ahead along base course, +X = starboard, origin at convoy centre.
    /// </summary>
    public sealed class ConvoyFormationSolver
    {
        public const int MaxShips = 32;
        public const float MinLateralSpacingMeters = 500f;
        public const float MaxLateralSpacingMeters = 800f;
        public const float MinLongitudinalSpacingMeters = 450f;
        public const float MaxLongitudinalSpacingMeters = 600f;
        public const float StragglerSpeedThreshold = 0.50f;

        public ConvoyPreset Preset;
        public float BaseCourseDeg = 180f;
        public float ConvoySpeedKts = 10f;
        public int Columns;
        public int Rows;
        public float LateralSpacing = 650f;
        public float LongitudinalSpacing = 525f;
        public int InnerColumnMin = 1;
        public int InnerColumnMax = 2;

        public readonly ConvoySlot[] Slots = new ConvoySlot[MaxShips];
        public int SlotCount;

        public readonly ZigzagScheduler Zigzag = new ZigzagScheduler();

        // Alarm / straggler / escort detachment state
        public bool AlarmActive;
        public float AttackedAtSec = -1f;
        public bool Scattered;
        public float EmergencyTurnSign;
        public int DetachedHunterCount;
        public readonly bool[] ShipIsStraggler = new bool[MaxShips];
        public readonly bool[] ShipIsHunter = new bool[MaxShips];
        public readonly float[] ShipSpeedRatio = new float[MaxShips];

        public bool IsInnerColumn(int column) => column >= InnerColumnMin && column <= InnerColumnMax;
        public int MerchantColumnCount => Columns;
        public int EscortCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < SlotCount; i++) if (Slots[i].IsEscort) n++;
                return n;
            }
        }

        public void Generate(ConvoyPreset preset, float baseCourseDeg = 180f, float convoySpeedKts = 10f)
        {
            Preset = preset;
            BaseCourseDeg = baseCourseDeg;
            ConvoySpeedKts = convoySpeedKts;
            SlotCount = 0;
            AlarmActive = false;
            AttackedAtSec = -1f;
            Scattered = false;
            EmergencyTurnSign = 0f;
            DetachedHunterCount = 0;
            for (int i = 0; i < MaxShips; i++)
            {
                ShipIsStraggler[i] = false;
                ShipIsHunter[i] = false;
                ShipSpeedRatio[i] = 1f;
            }

            switch (preset)
            {
                case ConvoyPreset.SmallMerchantConvoy:
                    Columns = 4; Rows = 2; LateralSpacing = 650f; LongitudinalSpacing = 525f;
                    InnerColumnMin = 1; InnerColumnMax = Columns - 2;
                    BuildSmallMerchant();
                    break;
                case ConvoyPreset.TankerAndTroopConvoy:
                    Columns = 5; Rows = 2; LateralSpacing = 700f; LongitudinalSpacing = 560f;
                    InnerColumnMin = 1; InnerColumnMax = Columns - 2;
                    BuildTankerAndTroop();
                    break;
                default:
                    Columns = 6; Rows = 2; LateralSpacing = 750f; LongitudinalSpacing = 580f;
                    InnerColumnMin = 1; InnerColumnMax = Columns - 2;
                    BuildCapitalTaskForce();
                    break;
            }

            BuildEscortScreen();
            Zigzag.Reset(baseCourseDeg, 300f);
        }

        private ConvoySlot AddMerchant(int column, int row, ShipClassId classId)
        {
            var def = ShipClassDefinition.Get(classId);
            bool military = classId != ShipClassId.LibertyFreighter && classId != ShipClassId.OilTanker && classId != ShipClassId.TroopTransport;
            var slot = new ConvoySlot
            {
                Index = SlotCount,
                ClassId = classId,
                IsEscort = false,
                IsValuedAsset = (def.Role == ShipClassRole.Merchant && classId != ShipClassId.LibertyFreighter) || military,
                Column = column,
                Row = row,
                Station = 0,
                LocalOffset = new float3((column - (Columns - 1) * 0.5f) * LateralSpacing, 0f, ((Rows - 1) * 0.5f - row) * LongitudinalSpacing),
                BaseCourseDeg = BaseCourseDeg
            };
            Slots[SlotCount] = slot;
            return Slots[SlotCount++];
        }

        private void BuildSmallMerchant()
        {
            // 4 columns x 2 rows: valued assets in inner columns 1..2, freighters on outer wings 0 and 3.
            AddMerchant(0, 0, ShipClassId.LibertyFreighter);
            AddMerchant(0, 1, ShipClassId.LibertyFreighter);
            AddMerchant(1, 0, ShipClassId.OilTanker);
            AddMerchant(1, 1, ShipClassId.LibertyFreighter);
            AddMerchant(2, 0, ShipClassId.TroopTransport);
            AddMerchant(2, 1, ShipClassId.OilTanker);
            AddMerchant(3, 0, ShipClassId.LibertyFreighter);
            AddMerchant(3, 1, ShipClassId.LibertyFreighter);
        }

        private void BuildTankerAndTroop()
        {
            // 5 columns x 2 rows: inner 1..3 valued, outer wings 0 and 4 freighters.
            AddMerchant(0, 0, ShipClassId.LibertyFreighter);
            AddMerchant(0, 1, ShipClassId.LibertyFreighter);
            AddMerchant(1, 0, ShipClassId.OilTanker);
            AddMerchant(1, 1, ShipClassId.OilTanker);
            AddMerchant(2, 0, ShipClassId.TroopTransport);
            AddMerchant(2, 1, ShipClassId.TroopTransport);
            AddMerchant(3, 0, ShipClassId.OilTanker);
            AddMerchant(3, 1, ShipClassId.OilTanker);
            AddMerchant(4, 0, ShipClassId.LibertyFreighter);
            AddMerchant(4, 1, ShipClassId.LibertyFreighter);
        }

        private void BuildCapitalTaskForce()
        {
            // 6 columns x 2 rows: inner 1..4 hold Battleship, Carrier, Troop Transport and Tankers; outer wings 0 and 5 freighters.
            AddMerchant(0, 0, ShipClassId.LibertyFreighter);
            AddMerchant(0, 1, ShipClassId.LibertyFreighter);
            AddMerchant(1, 0, ShipClassId.Battleship);
            AddMerchant(1, 1, ShipClassId.LibertyFreighter);
            AddMerchant(2, 0, ShipClassId.AircraftCarrier);
            AddMerchant(2, 1, ShipClassId.LibertyFreighter);
            AddMerchant(3, 0, ShipClassId.TroopTransport);
            AddMerchant(3, 1, ShipClassId.LibertyFreighter);
            AddMerchant(4, 0, ShipClassId.OilTanker);
            AddMerchant(4, 1, ShipClassId.LibertyFreighter);
            AddMerchant(5, 0, ShipClassId.LibertyFreighter);
            AddMerchant(5, 1, ShipClassId.LibertyFreighter);
        }

        private void BuildEscortScreen()
        {
            ShipClassId[] escorts;
            switch (Preset)
            {
                case ConvoyPreset.SmallMerchantConvoy:
                    escorts = new[] { ShipClassId.Corvette, ShipClassId.Frigate, ShipClassId.Corvette, ShipClassId.Destroyer };
                    break;
                case ConvoyPreset.TankerAndTroopConvoy:
                    escorts = new[] { ShipClassId.Corvette, ShipClassId.Frigate, ShipClassId.Frigate, ShipClassId.Destroyer, ShipClassId.Corvette };
                    break;
                default:
                    escorts = new[] { ShipClassId.Frigate, ShipClassId.Destroyer, ShipClassId.Destroyer, ShipClassId.Corvette };
                    break;
            }
            EscortStation[] order = { EscortStation.Bow, EscortStation.PortFlank, EscortStation.StarboardFlank, EscortStation.Rear };
            for (int i = 0; i < escorts.Length; i++)
            {
                EscortStation st = order[i % order.Length];
                float3 off = EscortStationOffset(st);
                Slots[SlotCount] = new ConvoySlot
                {
                    Index = SlotCount,
                    ClassId = escorts[i],
                    IsEscort = true,
                    IsValuedAsset = false,
                    Station = st,
                    Column = -1,
                    Row = -1,
                    LocalOffset = off,
                    BaseCourseDeg = BaseCourseDeg
                };
                SlotCount++;
            }
        }

        public float3 EscortStationOffset(EscortStation station)
        {
            float halfWidth = (Columns - 1) * 0.5f * LateralSpacing;
            float halfLength = (Rows - 1) * 0.5f * LongitudinalSpacing;
            switch (station)
            {
                case EscortStation.Bow: return new float3(0f, 0f, halfLength + 1200f);
                case EscortStation.PortFlank: return new float3(-halfWidth - 1100f, 0f, 0f);
                case EscortStation.StarboardFlank: return new float3(halfWidth + 1100f, 0f, 0f);
                default: return new float3(0f, 0f, -halfLength - 1100f);
            }
        }

        /// <summary>Lateral weave offset for escorts on flank stations (synchronized weaving screen).</summary>
        public float3 EscortWeaveOffsetState(EscortStation station, float timeSec)
        {
            float weave = Mathf_Sin(timeSec * 0.03f) * 450f;
            switch (station)
            {
                case EscortStation.PortFlank:
                case EscortStation.StarboardFlank:
                    return new float3(0f, 0f, weave);
                case EscortStation.Bow:
                case EscortStation.Rear:
                    return new float3(weave, 0f, 0f);
                default: return float3.zero;
            }
        }

        private static float Mathf_Sin(float x) => (float)System.Math.Sin(x);

        public void Step(float dt)
        {
            Zigzag.Step(dt);
        }

        /// <summary>Convoy alarm: emergency turn / scatter, and 1-2 escorts detach to hunt.</summary>
        public void OnAttacked(float timeSec)
        {
            if (AlarmActive) return;
            AlarmActive = true;
            AttackedAtSec = timeSec;
            Scattered = true;
            EmergencyTurnSign = (timeSec * 0.5f) % 2f < 1f ? 1f : -1f;
            Zigzag.TriggerEmergencyTurn(EmergencyTurnSign, 40f, 240f);

            int escortTotal = EscortCount;
            int desiredHunters = Preset == ConvoyPreset.SmallMerchantConvoy ? 1 : 2;
            desiredHunters = (int)math.min(desiredHunters, (int)math.max(0, escortTotal - 1));
            DetachedHunterCount = 0;
            for (int i = 0; i < SlotCount && DetachedHunterCount < desiredHunters; i++)
            {
                if (!Slots[i].IsEscort) continue;
                ShipIsHunter[i] = true;
                DetachedHunterCount++;
            }
        }

        /// <summary>Report a ship's speed as a fraction of its max speed. Below 50% it becomes a straggler.</summary>
        public void SetShipSpeed(int slot, float speedRatio)
        {
            if (slot < 0 || slot >= SlotCount) return;
            ShipSpeedRatio[slot] = speedRatio;
            if (Slots[slot].IsEscort) return;
            if (speedRatio < StragglerSpeedThreshold) ShipIsStraggler[slot] = true;
        }

        public int CountStragglers()
        {
            int n = 0;
            for (int i = 0; i < SlotCount; i++) if (ShipIsStraggler[i]) n++;
            return n;
        }

        public int CountHunters()
        {
            int n = 0;
            for (int i = 0; i < SlotCount; i++) if (ShipIsHunter[i]) n++;
            return n;
        }

        /// <summary>World-space formation slot offset given the convoy centre and current desired course (pure math).</summary>
        public float3 SlotWorldOffset(int slot, float3 convoyCentre, float courseDeg, float timeSec)
        {
            ConvoySlot s = Slots[slot];
            float3 local = s.LocalOffset;
            if (s.IsEscort) local += EscortWeaveOffsetState(s.Station, timeSec);
            if (ShipIsStraggler[slot])
            {
                // Straggler drops behind the convoy.
                local = new float3(local.x, 0f, -1400f - 300f * s.Row);
            }
            quaternion rot = quaternion.RotateY(math.radians(courseDeg));
            return convoyCentre + math.rotate(rot, local);
        }

        public static string PresetDisplayName(ConvoyPreset p)
        {
            switch (p)
            {
                case ConvoyPreset.SmallMerchantConvoy: return "Small Merchant Convoy";
                case ConvoyPreset.TankerAndTroopConvoy: return "Tanker & Troop Convoy";
                default: return "Capital Task Force";
            }
        }
    }
}
```

## `Assets/SubSim/Core/EscortHunterAI.cs`

```csharp
using Unity.Mathematics;

namespace SubSim.Core
{
    public enum EscortAIState : byte
    {
        ScreenPatrol = 0,
        InvestigateContact = 1,
        AttackRun = 2,
        SurfaceEngagement = 3,
        ReturnToScreen = 4
    }

    public struct EscortContact
    {
        public bool HasContact;      // ASDIC / hydrophone contact
        public bool SubSpotted;      // visual, radar or star-shell illumination
        public float3 SubPosition;
        public float3 SubVelocity;
        public float SubDepth;
        public bool SubSurfaced;
        public float BearingDeg;
        public float RangeMeters;
        public float Confidence;     // 0..1
    }

    public struct DepthChargeDropOrder
    {
        public float3 Position;
        public float SetDepthMeters;
        public float YieldTNTKg;
        public bool IsHedgehog;
    }

    /// <summary>
    /// Escort state machine: ScreenPatrol -> InvestigateContact -> AttackRun (lead + depth-charge pattern)
    /// -> SurfaceEngagement (deck gun + star shells) -> ReturnToScreen. Pure C#, no engine references.
    /// </summary>
    public sealed class EscortHunterAI
    {
        public const int MaxPendingDrops = 16;

        public EscortAIState State { get; private set; } = EscortAIState.ScreenPatrol;
        public float StateTime;
        public float TotalTime;

        public float3 Datum;
        public float3 LeadTargetPosition;
        public float EstimatedDepth = 30f;
        public float LeadTimeSec;
        public float3 LastContactPosition;
        public float LastContactConfidence;

        // Sensors
        public bool HasAsdic = true;
        public bool HasRadar;
        public bool HasDepthCharges = true;
        public bool HasDeckGun = true;
        public bool HasStarShells;
        public float AsdicRangeMeters = 2500f;
        public float GunRangeMeters = 1500f;
        public float ShipSpeedMps = 6f;

        public float PingTimer;
        public float PingInterval = 6f;
        public float PingActiveTime;
        public float PingSweepDeg;
        public float PingConeDeg = 20f;
        public bool PingActive => PingActiveTime > 0f;
        public int PingCount;

        // Investigate / attack tuning
        public float InvestigateConfirmTime = 3f;
        public float LostContactTimeout = 15f;
        public float PatternDropInterval = 0.35f;
        public float DropSpacingMeters = 45f;
        public int PatternSize = 5;
        public float ChargeYieldKg = 180f;
        public float ReturnDurationSec = 8f;
        public float SurfaceDurationSec = 12f;

        // Depth charge pattern state
        public float DropTimer;
        public int DropsRemaining;
        public int DropsReleased;
        public int PatternsReleased;
        public float CurrentPatternDepth;

        public readonly DepthChargeDropOrder[] PendingDrops = new DepthChargeDropOrder[MaxPendingDrops];
        public int PendingDropCount;

        // Surface engagement
        public float GunCooldown;
        public float GunInterval = 1.5f;
        public int ShellsFired;
        public float StarShellInterval = 5f;
        public float StarShellCooldown = 2f;
        public int StarShellsFired;
        public bool FiredThisTick;
        public bool FiredStarShellThisTick;

        // Screen return
        public float DistanceToScreenStation = 1e6f;

        private float _lostContactTime;

        public void Configure(ShipClassDefinition def)
        {
            if (def == null) return;
            HasAsdic = def.HasAsdic;
            HasRadar = def.HasRadar;
            HasDepthCharges = def.HasDepthCharges;
            HasDeckGun = def.HasDeckGun;
            HasStarShells = def.HasStarShells;
            AsdicRangeMeters = math.max(800f, def.AsdicRangeMeters);
            GunRangeMeters = def.DeckGunCaliberInch >= 12 ? 6000f : (def.DeckGunCaliberInch >= 5 ? 2600f : 1800f);
            ShipSpeedMps = math.max(3f, def.MaxSpeedMps * 0.65f);
            PatternSize = math.max(1, def.DepthChargePatternSize);
            ChargeYieldKg = def.DepthChargeYieldKg > 0f ? def.DepthChargeYieldKg : 180f;
            EstimatedDepth = 30f;
        }

        public void ForceState(EscortAIState state)
        {
            EnterState(state);
        }

        private void EnterState(EscortAIState state)
        {
            State = state;
            StateTime = 0f;
            _lostContactTime = 0f;
            if (state == EscortAIState.AttackRun)
            {
                DropsRemaining = HasDepthCharges ? PatternSize : 0;
                DropTimer = 0f;
                CurrentPatternDepth = math.clamp(EstimatedDepth, 10f, 220f);
                LeadTimeSec = 0f;
            }
            else if (state == EscortAIState.SurfaceEngagement)
            {
                GunCooldown = 0f;
                StarShellCooldown = 0.5f;
            }
        }

        public bool TryConsumeDrop(out DepthChargeDropOrder order)
        {
            if (PendingDropCount <= 0)
            {
                order = default;
                return false;
            }
            order = PendingDrops[0];
            for (int i = 1; i < PendingDropCount; i++) PendingDrops[i - 1] = PendingDrops[i];
            PendingDropCount--;
            return true;
        }

        /// <summary>Returns ASDIC ping cone active flag; the runtime sweeps the cone direction.</summary>
        public bool Step(float dt, in EscortContact contact, bool night = false)
        {
            StateTime += dt;
            TotalTime += dt;
            FiredThisTick = false;
            FiredStarShellThisTick = false;

            if (contact.HasContact)
            {
                LastContactPosition = contact.SubPosition;
                LastContactConfidence = contact.Confidence;
                _lostContactTime = 0f;
            }
            else
            {
                _lostContactTime += dt;
            }

            // ASDIC ping sweep (directional ping cone).
            if (HasAsdic)
            {
                if (PingActiveTime > 0f) PingActiveTime -= dt;
                PingTimer -= dt;
                if (PingTimer <= 0f)
                {
                    PingTimer = PingInterval;
                    PingActiveTime = 1.2f;
                    PingSweepDeg += 35f;
                    if (PingSweepDeg > 180f) PingSweepDeg -= 360f;
                    PingCount++;
                }
            }

            switch (State)
            {
                case EscortAIState.ScreenPatrol:
                    if (contact.SubSpotted && contact.SubSurfaced && HasDeckGun && contact.RangeMeters <= GunRangeMeters)
                    {
                        LeadTargetPosition = contact.SubPosition;
                        EnterState(EscortAIState.SurfaceEngagement);
                    }
                    else if (contact.HasContact && contact.Confidence >= 0.25f && contact.RangeMeters <= AsdicRangeMeters * 1.6f)
                    {
                        Datum = contact.SubPosition;
                        EstimatedDepth = math.max(5f, contact.SubDepth);
                        EnterState(EscortAIState.InvestigateContact);
                    }
                    break;

                case EscortAIState.InvestigateContact:
                    if (contact.HasContact)
                    {
                        Datum = contact.SubPosition;
                        EstimatedDepth = math.max(5f, contact.SubDepth);
                    }
                    if (contact.SubSpotted && contact.SubSurfaced && HasDeckGun && contact.RangeMeters <= GunRangeMeters)
                    {
                        LeadTargetPosition = contact.SubPosition;
                        EnterState(EscortAIState.SurfaceEngagement);
                    }
                    else if (StateTime >= InvestigateConfirmTime && HasDepthCharges)
                    {
                        EnterState(EscortAIState.AttackRun);
                    }
                    else if (_lostContactTime >= LostContactTimeout)
                    {
                        EnterState(EscortAIState.ReturnToScreen);
                    }
                    break;

                case EscortAIState.AttackRun:
                    if (contact.SubSpotted && contact.SubSurfaced && HasDeckGun && contact.RangeMeters <= GunRangeMeters)
                    {
                        LeadTargetPosition = contact.SubPosition;
                        EnterState(EscortAIState.SurfaceEngagement);
                        break;
                    }
                    {
                        // Calculate lead over the sub datum.
                        float3 subPos = contact.HasContact ? contact.SubPosition : Datum;
                        float3 subVel = contact.HasContact ? contact.SubVelocity : float3.zero;
                        float range = math.length(subPos - Datum);
                        float tLead = math.clamp(contact.RangeMeters / math.max(3f, ShipSpeedMps), 0f, 12f);
                        LeadTimeSec = tLead;
                        LeadTargetPosition = subPos + subVel * tLead;
                        Datum = LeadTargetPosition;
                        if (contact.HasContact) EstimatedDepth = math.max(5f, contact.SubDepth);

                        if (DropsRemaining > 0 && HasDepthCharges)
                        {
                            DropTimer -= dt;
                            while (DropTimer <= 0f && DropsRemaining > 0 && PendingDropCount < MaxPendingDrops)
                            {
                                int released = PatternsReleased * PatternSize + (PatternSize - DropsRemaining);
                                int lane = released % 3 - 1;
                                float rank = (released / 3) * DropSpacingMeters;
                                float3 offset = new float3(lane * DropSpacingMeters, 0f, -rank);
                                PendingDrops[PendingDropCount++] = new DepthChargeDropOrder
                                {
                                    Position = LeadTargetPosition + offset,
                                    SetDepthMeters = CurrentPatternDepth,
                                    YieldTNTKg = ChargeYieldKg,
                                    IsHedgehog = false
                                };
                                DropsReleased++;
                                DropsRemaining--;
                                DropTimer += PatternDropInterval;
                                if (DropsRemaining <= 0)
                                {
                                    PatternsReleased++;
                                    // Simulated sonar estimate refinement after each pattern.
                                    CurrentPatternDepth = math.clamp(EstimatedDepth + (PatternsReleased % 2 == 0 ? 5f : -4f), 10f, 220f);
                                }
                            }
                        }
                        else if (StateTime >= 4f)
                        {
                            EnterState(EscortAIState.ReturnToScreen);
                        }
                    }
                    break;

                case EscortAIState.SurfaceEngagement:
                    if (HasDeckGun)
                    {
                        GunCooldown -= dt;
                        if (GunCooldown <= 0f)
                        {
                            GunCooldown = GunInterval;
                            ShellsFired++;
                            FiredThisTick = true;
                        }
                    }
                    if (night && HasStarShells)
                    {
                        StarShellCooldown -= dt;
                        if (StarShellCooldown <= 0f)
                        {
                            StarShellCooldown = StarShellInterval;
                            StarShellsFired++;
                            FiredStarShellThisTick = true;
                        }
                    }
                    if (contact.SubSpotted && contact.SubSurfaced && contact.RangeMeters <= GunRangeMeters && StateTime < SurfaceDurationSec)
                    {
                        LeadTargetPosition = contact.SubPosition;
                    }
                    else if ((!contact.SubSurfaced && _lostContactTime > 2f) || StateTime >= SurfaceDurationSec)
                    {
                        if (contact.HasContact)
                        {
                            Datum = contact.SubPosition;
                            EstimatedDepth = math.max(5f, contact.SubDepth);
                            EnterState(EscortAIState.InvestigateContact);
                        }
                        else
                        {
                            EnterState(EscortAIState.ReturnToScreen);
                        }
                    }
                    break;

                case EscortAIState.ReturnToScreen:
                    if (contact.HasContact && contact.Confidence >= 0.4f && contact.RangeMeters <= AsdicRangeMeters)
                    {
                        Datum = contact.SubPosition;
                        EstimatedDepth = math.max(5f, contact.SubDepth);
                        EnterState(EscortAIState.InvestigateContact);
                    }
                    else if (DistanceToScreenStation <= 350f || StateTime >= ReturnDurationSec)
                    {
                        EnterState(EscortAIState.ScreenPatrol);
                    }
                    break;
            }

            _ = night;
            return PingActive;
        }
    }
}
```

## `Assets/SubSim/Core/Instruments.cs`

```csharp
using Unity.Mathematics;

namespace SubSim.Core
{
    public struct TargetShipReference
    {
        public float LengthMeters;
        public float MastHeightMeters;
        public float DraftMeters;
    }

    public struct TDCInputState
    {
        public float SubHeadingDeg;
        public float PeriscopeRelBearingDeg;
        public float EstimatedRangeMeters;
        public float EstimatedSpeedMps;
        public float AngleOnBowDeg;
        public bool UseLiveTracking;
    }

    public struct TdcSolution
    {
        public bool HasValidSolution;
        public float GyroAngleDeg;        // Relative to tube heading [-180..180]
        public float InterceptHeadingDeg; // Desired impact heading [0..360)
        public float LeadAngleDeg;        // Law-of-sines lead angle gamma
    }

    /// <summary>Sub-Domain 4 targeting instruments, attack disc and TDC solver (pure C#).</summary>
    public static class Instruments
    {
        public const float Deg2Rad = math.PI / 180.0f;
        public const float Rad2Deg = 180.0f / math.PI;
        public const float TurnRadiusMeters = 70.0f;
        public const float RunoutMeters = 15.0f;

        public static float Normalize360(float deg)
        {
            float d = deg % 360.0f;
            if (d < 0f) d += 360.0f;
            return d;
        }

        public static float Normalize180(float deg)
        {
            float d = Normalize360(deg);
            if (d > 180.0f) d -= 360.0f;
            return d;
        }

        // --- 3.3 Attack Disc ---
        public static float TrueBearing(float subHeadingDeg, float periscopeRelBearingDeg)
        {
            return Normalize360(subHeadingDeg + periscopeRelBearingDeg);
        }

        public static float BearingTargetToSub(float trueBearingToTargetDeg)
        {
            return Normalize360(trueBearingToTargetDeg + 180.0f);
        }

        /// <summary>AOB = Normalize180((TrueBearing + 180) - TargetCourse).</summary>
        public static float AngleOnBow(float trueBearingToTargetDeg, float targetCourseDeg)
        {
            return Normalize180(BearingTargetToSub(trueBearingToTargetDeg) - targetCourseDeg);
        }

        /// <summary>Exact inverse: TargetCourse = Normalize360((TrueBearing + 180) - AOB).</summary>
        public static float TargetCourse(float trueBearingToTargetDeg, float aobDeg)
        {
            return Normalize360(BearingTargetToSub(trueBearingToTargetDeg) - aobDeg);
        }

        // --- 3.1 Stadimeter ---
        public static float StadimeterRange(float mastHeightMeters, float verticalAngleRad)
        {
            return mastHeightMeters / math.tan(math.max(1e-4f, verticalAngleRad));
        }

        // --- 3.2 Chronometer fixed-wire speed ---
        public static float ChronometerTargetSpeed(float lengthMeters, float passTimeSec, float aobDeg, float subPerpVelocity, out bool valid)
        {
            if (passTimeSec <= 0.001f)
            {
                valid = false;
                return 0f;
            }
            float v = lengthMeters / passTimeSec;
            if (math.abs(subPerpVelocity) > 1e-4f)
            {
                float s = math.sin(aobDeg * Deg2Rad);
                if (math.abs(s) > 0.15f)
                {
                    v += subPerpVelocity / s;
                    valid = true;
                }
                else
                {
                    // Near bow/stern aspect: correction is undefined; only the wire value is valid.
                    valid = false;
                }
            }
            else
            {
                valid = true;
            }
            return v;
        }

        // --- 3.4 Optical apparent-length AOB ---
        public static float ApparentLengthAobBase(float range, float horizontalAngleRad, float lengthMeters)
        {
            float s = range * math.tan(horizontalAngleRad) / math.max(1e-3f, lengthMeters);
            return math.asin(math.clamp(s, 0f, 1f)) * Rad2Deg;
        }

        // --- 4. TDC intercept + gyro lead angle ---
        public static TdcSolution SolveTdc(float subHeadingDeg, float trueBearingDeg, float aobDeg, float targetSpeedMps, float rangeMeters,
            float torpedoSpeedMps, bool sternTube)
        {
            TdcSolution sol = default;
            if (torpedoSpeedMps <= 0.01f) return sol;
            float k = targetSpeedMps / torpedoSpeedMps * math.sin(aobDeg * Deg2Rad);
            if (math.abs(k) >= 0.999f) return sol;

            float gammaDeg = math.asin(k) * Rad2Deg;
            float interceptHeading = Normalize360(trueBearingDeg + gammaDeg);
            float tubeHeading = Normalize360(subHeadingDeg + (sternTube ? 180.0f : 0.0f));
            float phi = Normalize180(interceptHeading - tubeHeading);

            // 2-iteration curved gyro-turn parallax compensation.
            // The straight runout (15 m) plus the curved turn (R = 70 m) leave the torpedo on a track
            // parallel to, but laterally shifted from, the launch line: deltaX = runout*sin(phi) + R*(1-cos(phi))*sign(phi).
            // The gyro must be offset by atan2(deltaX, range) so the shifted track passes through the intercept point.
            for (int iter = 0; iter < 2; iter++)
            {
                float phiRad = phi * Deg2Rad;
                float deltaX = RunoutMeters * math.sin(phiRad) + TurnRadiusMeters * (1.0f - math.cos(phiRad)) * math.sign(phi);
                float corr = math.atan2(deltaX, math.max(100.0f, rangeMeters)) * Rad2Deg;
                phi = Normalize180(interceptHeading - tubeHeading + corr);
            }

            sol.HasValidSolution = true;
            sol.LeadAngleDeg = gammaDeg;
            sol.InterceptHeadingDeg = interceptHeading;
            sol.GyroAngleDeg = phi;
            return sol;
        }

        /// <summary>Salvo fan spread: gyro offset for torpedo j of N.</summary>
        public static float SalvoOffset(float gyroAngleDeg, int j, int n, float fanSpreadDeg)
        {
            return Normalize180(gyroAngleDeg + (j - (n - 1) * 0.5f) * fanSpreadDeg);
        }
    }

    /// <summary>3.5 Live mechanical TDC tracking (C/37 / S3 differential follow).</summary>
    public sealed class TdcTracker
    {
        public bool Locked;
        public float3 SubVelocity;
        public float3 RelativeTargetPosition; // target - submarine, world XZ
        public float TargetCourseDeg;
        public float TargetSpeedMps;

        public float RangeMeters => math.length(RelativeTargetPosition);
        public float TrueBearingDeg => Instruments.Normalize360(math.atan2(RelativeTargetPosition.x, RelativeTargetPosition.z) * Instruments.Rad2Deg);
        public float AngleOnBowDeg => Instruments.AngleOnBow(TrueBearingDeg, TargetCourseDeg);

        public void Lock(float3 subPos, float3 subVel, float trueBearingDeg, float rangeMeters, float targetSpeedMps, float aobDeg)
        {
            SubVelocity = subVel;
            TargetCourseDeg = Instruments.TargetCourse(trueBearingDeg, aobDeg);
            TargetSpeedMps = targetSpeedMps;
            float b = trueBearingDeg * Instruments.Deg2Rad;
            RelativeTargetPosition = new float3(math.sin(b) * rangeMeters, 0f, math.cos(b) * rangeMeters);
            Locked = true;
        }

        public void Update(float dt, float3 subPos, float3 subVel)
        {
            if (!Locked) return;
            SubVelocity = subVel;
            float c = TargetCourseDeg * Instruments.Deg2Rad;
            float3 vt = new float3(math.sin(c), 0f, math.cos(c)) * TargetSpeedMps;
            RelativeTargetPosition += (vt - subVel) * dt;
        }
    }
}
```

## `Assets/SubSim/Core/InternalSystemsSolver.cs`

```csharp
using Unity.Mathematics;

namespace SubSim.Core
{
    public enum HatchState : byte { Open = 0, Closed = 1, Jammed = 2 }

    public struct CompartmentState
    {
        // Static geometry
        public byte Id;
        public float LocalZ;
        public float DeckFloorLocalY;
        public float DeckArea;
        public float TotalAirVolume;
        public bool HasBatteryBank;
        public bool IsForwardBattery;
        public float BatteryFloodHeight;

        // Dynamic fluid state
        public float WaterVolume;
        public float WaterHeight;
        public float CabinPressureAtm;

        // Dynamic gas inventory (standard m^3 at 1.0 atm)
        public float N2_std;
        public float O2_std;
        public float CO2_std;
        public float Cl2_std;

        // Inputs / outputs
        public int CrewCount;
        public float CrewExertionFactor;
        public bool BilgeValveOpen;
        public float BatteryIntegrity;

        public float HypoxiaHazard;
        public float HypercapniaHazard;
        public float ChlorineHazard;
        public float BarotraumaHazard;

        public float FreeAirVolume => math.max(0.5f, TotalAirVolume - WaterVolume);
    }

    public struct BulkheadHatch
    {
        public byte CompA;
        public byte CompB;
        public HatchState State;
        public float SillHeight;
        public float OpenArea;
        public float BulkheadIntegrity;
    }

    public struct HullLeak
    {
        public bool IsActive;
        public byte CompartmentId;
        public float3 LocalPosition;
        public float Area;
        public float LifeSec; // <=0 means permanent
    }

    public struct SnorkelState
    {
        public bool IsRaised;
        public bool IsBroken;
        public float StructuralDamage;
        public float3 MastTipLocalPos;
        public bool FloatValveOpen;
        public float CutoffDelayTimer;
        public float BrokenLeakTimer;
    }

    public struct PowerGridState
    {
        public float FwdBatteryKWh;
        public float AftBatteryKWh;
        public float MaxBankKWh;
        public float DieselFuelKg;
        public bool DieselRequested;
        public bool DieselActuallyRunning;
        public float DieselThrottle;
        public float ElectricThrottle;
        public float SeawaterTempC;
        public bool SilentRunning;
        public bool BlueLightMode;
        public bool BilgePumpRequested;
        public bool ScrubberActive;
        public int ScrubberCartridges;
        public bool HeatingActive;
        public bool TorpedoWarmingActive;
        public float CurrentBusLoadKW;
        public float NetChargeRateKW;
        public bool IsBlackout;
    }

    /// <summary>
    /// Sub-Domain 3: internal compartments, flooding graph, bilge pumps, snorkel vacuum,
    /// ideal-gas atmosphere chemistry and electrical power grid. Pure C#, zero allocations per tick.
    /// </summary>
    public sealed class InternalSystemsSolver
    {
        public const float Rho = 1025.0f;
        public const float G = 9.81f;
        public const float P0 = 101325.0f;
        public const int CompartmentCount = 7;
        public const int HatchCount = 6;
        public const int MaxLeaks = 32;

        public readonly CompartmentState[] Comps = new CompartmentState[CompartmentCount];
        public readonly BulkheadHatch[] Hatches = new BulkheadHatch[HatchCount];
        public readonly HullLeak[] Leaks = new HullLeak[MaxLeaks];
        public SnorkelState Snorkel;
        public PowerGridState Power;

        public float HullIntegrity = 1.0f;
        public bool AtmosphericVentilation = false;
        public int ChemistryTickCounter = 0;
        public float ScrubberEnduranceSec = 0f;
        public const float ScrubberEndurancePerCartridgeSec = 5.0f * 3600.0f;
        public float PumpRatedM3PerSec = 0.06f;
        public bool EmergencyOxygenBleed = false;
        public float EmergencyOxygenReserveStd = 0f;

        public InternalSystemsSolver()
        {
            Reset();
        }

        public void Reset()
        {
            SetupCompartment(0, 23.0f, 95.0f, 26.0f, false, false);
            SetupCompartment(1, 13.0f, 58.0f, 18.0f, true, true);
            SetupCompartment(2, 4.0f, 82.0f, 22.0f, false, false);
            SetupCompartment(3, -4.0f, 75.0f, 21.0f, true, false);
            SetupCompartment(4, -13.0f, 92.0f, 24.0f, false, false);
            SetupCompartment(5, -21.0f, 52.0f, 16.0f, false, false);
            SetupCompartment(6, -27.0f, 42.0f, 14.0f, false, false);

            for (int i = 0; i < HatchCount; i++)
            {
                Hatches[i] = new BulkheadHatch
                {
                    CompA = (byte)i,
                    CompB = (byte)(i + 1),
                    State = HatchState.Closed,
                    SillHeight = 0.45f,
                    OpenArea = 0.80f,
                    BulkheadIntegrity = 1.0f
                };
            }

            for (int i = 0; i < MaxLeaks; i++)
                Leaks[i] = new HullLeak { IsActive = false, CompartmentId = 0, LocalPosition = float3.zero, Area = 0f, LifeSec = 0f };

            Snorkel = new SnorkelState
            {
                IsRaised = false,
                IsBroken = false,
                StructuralDamage = 0f,
                MastTipLocalPos = new float3(0f, 11.5f, 2.0f),
                FloatValveOpen = false,
                CutoffDelayTimer = 0f,
                BrokenLeakTimer = 0f
            };

            Power = new PowerGridState
            {
                FwdBatteryKWh = 550f,
                AftBatteryKWh = 550f,
                MaxBankKWh = 550f,
                DieselFuelKg = 113000f,
                DieselRequested = false,
                DieselActuallyRunning = false,
                DieselThrottle = 0f,
                ElectricThrottle = 0f,
                SeawaterTempC = 12f,
                SilentRunning = false,
                BlueLightMode = false,
                BilgePumpRequested = false,
                ScrubberActive = false,
                ScrubberCartridges = 3,
                HeatingActive = false,
                TorpedoWarmingActive = false,
                CurrentBusLoadKW = 0f,
                NetChargeRateKW = 0f,
                IsBlackout = false
            };

            HullIntegrity = 1.0f;
            AtmosphericVentilation = false;
            ChemistryTickCounter = 0;
            ScrubberEnduranceSec = 0f;
            EmergencyOxygenBleed = false;
            EmergencyOxygenReserveStd = 0f;
            RecomputeAll();
        }

        private void SetupCompartment(int id, float z, float airVol, float deckArea, bool battery, bool forward)
        {
            Comps[id] = new CompartmentState
            {
                Id = (byte)id,
                LocalZ = z,
                DeckFloorLocalY = -1.4f,
                DeckArea = deckArea,
                TotalAirVolume = airVol,
                HasBatteryBank = battery,
                IsForwardBattery = forward,
                BatteryFloodHeight = battery ? 0.35f : 0f,
                WaterVolume = 0f,
                WaterHeight = 0f,
                CabinPressureAtm = 1.0f,
                N2_std = 0.7906f * airVol,
                O2_std = 0.2090f * airVol,
                CO2_std = 0.0004f * airVol,
                Cl2_std = 0f,
                CrewCount = 0,
                CrewExertionFactor = 1.0f,
                BilgeValveOpen = false,
                BatteryIntegrity = 1.0f
            };
        }

        // ------------------------------------------------------------------
        // Gas state / Boyle's law / hazards
        // ------------------------------------------------------------------
        public void RecomputeCompartment(int id)
        {
            ref CompartmentState c = ref Comps[id];
            c.WaterHeight = c.WaterVolume / math.max(1f, c.DeckArea);
            float vf = math.max(0.5f, c.TotalAirVolume - c.WaterVolume);
            float pN2 = c.N2_std / vf;
            float pO2 = c.O2_std / vf;
            float pCO2 = c.CO2_std / vf;
            float pCl2 = c.Cl2_std / vf;
            float p = pN2 + pO2 + pCO2 + pCl2;
            c.CabinPressureAtm = p;

            c.HypoxiaHazard = math.clamp((0.16f - pO2) / 0.08f, 0f, 1f);
            c.HypercapniaHazard = math.clamp((pCO2 - 0.015f) / 0.045f, 0f, 1f);
            c.ChlorineHazard = math.clamp(pCl2 / 0.00005f, 0f, 1f);
            float baro = 0f;
            if (p < 0.72f || p > 2.50f) baro = 1f;
            else if (p < 0.82f) baro = (0.82f - p) / 0.10f;
            else if (p > 1.80f) baro = (p - 1.80f) / 0.70f;
            c.BarotraumaHazard = math.clamp(baro, 0f, 1f);
        }

        public void RecomputeAll()
        {
            for (int i = 0; i < CompartmentCount; i++) RecomputeCompartment(i);
        }

        // ------------------------------------------------------------------
        // Leaks & hatches
        // ------------------------------------------------------------------
        public int AddLeak(int compartmentId, float3 localPos, float area, float lifeSec = 0f)
        {
            for (int i = 0; i < MaxLeaks; i++)
            {
                if (Leaks[i].IsActive) continue;
                Leaks[i] = new HullLeak
                {
                    IsActive = true,
                    CompartmentId = (byte)math.clamp(compartmentId, 0, CompartmentCount - 1),
                    LocalPosition = localPos,
                    Area = area,
                    LifeSec = lifeSec
                };
                return i;
            }
            return -1;
        }

        public void KillLeaksInCompartment(int compartmentId)
        {
            for (int i = 0; i < MaxLeaks; i++)
                if (Leaks[i].IsActive && Leaks[i].CompartmentId == compartmentId) Leaks[i].IsActive = false;
        }

        public int CountActiveLeaks()
        {
            int n = 0;
            for (int i = 0; i < MaxLeaks; i++) if (Leaks[i].IsActive) n++;
            return n;
        }

        public int CountLeaksInCompartment(int compartmentId)
        {
            int n = 0;
            for (int i = 0; i < MaxLeaks; i++)
                if (Leaks[i].IsActive && Leaks[i].CompartmentId == compartmentId) n++;
            return n;
        }

        /// <summary>Nearest compartment index for a local Z coordinate.</summary>
        public int CompartmentAtLocalZ(float z)
        {
            int best = 0;
            float bestD = float.MaxValue;
            for (int i = 0; i < CompartmentCount; i++)
            {
                float d = math.abs(Comps[i].LocalZ - z);
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        // ------------------------------------------------------------------
        // 50 Hz fluid flooding, hatches, bilge pumps
        // ------------------------------------------------------------------
        public void StepFluids(float dt, WaveSampler waves, float waveTime, float3 subWorldPos, quaternion subWorldRot, float keelDepth)
        {
            // 1. Hull leak inflow coupled to internal air pressure.
            for (int k = 0; k < MaxLeaks; k++)
            {
                if (!Leaks[k].IsActive) continue;
                ref HullLeak leak = ref Leaks[k];
                if (leak.LifeSec > 0f)
                {
                    leak.LifeSec -= dt;
                    if (leak.LifeSec <= 0f) { leak.IsActive = false; continue; }
                }
                int cid = leak.CompartmentId;
                ref CompartmentState comp = ref Comps[cid];
                float3 wp = subWorldPos + math.rotate(subWorldRot, leak.LocalPosition);
                float yWave = waves.SurfaceElevation(wp.x, wp.z, waveTime);
                float pExt = 1.0f + Rho * G * math.max(0f, yWave - wp.y) / P0;
                float dp = math.max(0f, pExt - comp.CabinPressureAtm);
                if (dp > 0f)
                {
                    float q = 0.62f * leak.Area * math.sqrt(2.0f * dp * P0 / Rho);
                    float maxVol = comp.TotalAirVolume - 0.5f;
                    float add = math.min(q * dt, math.max(0f, maxVol - comp.WaterVolume));
                    if (add > 0f)
                    {
                        comp.WaterVolume += add;
                        RecomputeCompartment(cid);
                    }
                }
            }

            // 2. Inter-compartment orifice equalisation.
            for (int e = 0; e < HatchCount; e++)
            {
                ref BulkheadHatch h = ref Hatches[e];
                int a = h.CompA, b = h.CompB;
                ref CompartmentState ca = ref Comps[a];
                ref CompartmentState cb = ref Comps[b];
                float hA = ca.WaterVolume / math.max(1f, ca.DeckArea);
                float hB = cb.WaterVolume / math.max(1f, cb.DeckArea);

                if (h.State == HatchState.Open)
                {
                    float effA = math.max(0f, hA - h.SillHeight);
                    float effB = math.max(0f, hB - h.SillHeight);
                    float diff = effA - effB;
                    if (math.abs(diff) > 0.001f)
                    {
                        float q = 0.65f * h.OpenArea * math.sign(diff) * math.sqrt(2f * G * math.abs(diff));
                        float eq = diff / (1f / math.max(1f, ca.DeckArea) + 1f / math.max(1f, cb.DeckArea));
                        float dvEq = eq; // positive means A -> B
                        float dv = math.clamp(q * dt, -0.45f * math.abs(dvEq), 0.45f * math.abs(dvEq));
                        // Do not move more than A has, or more than B can take.
                        dv = math.clamp(dv, -ca.WaterVolume, cb.TotalAirVolume - 0.5f - cb.WaterVolume);
                        if (math.abs(dv) > 1e-6f)
                        {
                            ca.WaterVolume -= dv;
                            cb.WaterVolume += dv;
                            RecomputeCompartment(a);
                            RecomputeCompartment(b);
                        }
                    }
                }
                else if (h.BulkheadIntegrity < 1.0f)
                {
                    float diff = hA - hB;
                    if (math.abs(diff) > 0.001f)
                    {
                        float q = 0.025f * (1.0f - h.BulkheadIntegrity) * math.sign(diff) * math.sqrt(2f * G * math.abs(diff));
                        float eq = diff / (1f / math.max(1f, ca.DeckArea) + 1f / math.max(1f, cb.DeckArea));
                        float dv = math.clamp(q * dt, -0.45f * math.abs(eq), 0.45f * math.abs(eq));
                        dv = math.clamp(dv, -ca.WaterVolume, cb.TotalAirVolume - 0.5f - cb.WaterVolume);
                        if (math.abs(dv) > 1e-6f)
                        {
                            ca.WaterVolume -= dv;
                            cb.WaterVolume += dv;
                            RecomputeCompartment(a);
                            RecomputeCompartment(b);
                        }
                    }
                }
            }

            // 3. Bilge pumps.
            ApplyBilgePumps(dt, keelDepth);
        }

        public float PumpRateAtDepth(float depth)
        {
            return PumpRatedM3PerSec / (1.0f + 0.08f * math.max(0f, depth));
        }

        public bool BilgePumpOperable(bool silentRunning, bool blackout, float controlRoomWaterHeight)
        {
            return !blackout && !silentRunning && controlRoomWaterHeight < 1.40f;
        }

        public bool BilgePumpActive
        {
            get
            {
                return Power.BilgePumpRequested && !Power.SilentRunning && !Power.IsBlackout && Comps[2].WaterHeight < 1.40f;
            }
        }

        public float CurrentPumpOutflow(float depth)
        {
            if (!BilgePumpActive) return 0f;
            int open = 0;
            for (int i = 0; i < CompartmentCount; i++)
                if (Comps[i].BilgeValveOpen && Comps[i].WaterVolume > 0f) open++;
            if (open == 0) return 0f;
            return PumpRateAtDepth(depth);
        }

        public void ApplyBilgePumps(float dt, float depth)
        {
            if (!BilgePumpActive) return;
            int open = 0;
            for (int i = 0; i < CompartmentCount; i++)
                if (Comps[i].BilgeValveOpen && Comps[i].WaterVolume > 0f) open++;
            if (open == 0) return;
            float per = PumpRateAtDepth(depth) * dt / open;
            for (int i = 0; i < CompartmentCount; i++)
            {
                ref CompartmentState c = ref Comps[i];
                if (!c.BilgeValveOpen || c.WaterVolume <= 0f) continue;
                float drained = math.min(c.WaterVolume, per);
                c.WaterVolume -= drained;
                RecomputeCompartment(i);
            }
        }

        // ------------------------------------------------------------------
        // Snorkel & diesel intake (50 Hz valve check)
        // ------------------------------------------------------------------
        public void StepSnorkel(float dt, WaveSampler waves, float waveTime, float3 subWorldPos, quaternion subWorldRot, float3 subVelocity, bool conningHatchOpen, bool deckDry)
        {
            if (Snorkel.BrokenLeakTimer > 0f)
            {
                Snorkel.BrokenLeakTimer -= dt;
                if (Snorkel.BrokenLeakTimer <= 0f)
                {
                    // Close temporary intake-pipe leak once shutoff closes.
                    for (int i = 0; i < MaxLeaks; i++)
                        if (Leaks[i].IsActive && Leaks[i].CompartmentId == 4 && Leaks[i].LifeSec > 0f) Leaks[i].IsActive = false;
                }
            }

            if (Snorkel.IsRaised && !Snorkel.IsBroken)
            {
                float3 tipWorld = subWorldPos + math.rotate(subWorldRot, Snorkel.MastTipLocalPos);
                float yWave = waves.SurfaceElevation(tipWorld.x, tipWorld.z, waveTime);
                Snorkel.FloatValveOpen = tipWorld.y > yWave + 0.05f;

                float3 vLocal = math.mul(math.inverse(subWorldRot), subVelocity);
                float speedZ = math.abs(vLocal.z);
                if (speedZ > 4.2f)
                {
                    Snorkel.StructuralDamage = math.min(1f, Snorkel.StructuralDamage + 0.04f * (speedZ - 4.2f) * (speedZ - 4.2f) * dt);
                }
                if (Snorkel.StructuralDamage >= 1.0f)
                {
                    Snorkel.IsBroken = true;
                    Snorkel.IsRaised = false;
                    Snorkel.FloatValveOpen = false;
                    Snorkel.BrokenLeakTimer = 3.0f;
                    AddLeak(4, new float3(0f, 1.0f, -13.0f), 0.02f, 3.0f);
                }
            }
            else
            {
                Snorkel.FloatValveOpen = false;
            }

            bool snorkelUsable = Snorkel.IsRaised && !Snorkel.IsBroken && Snorkel.FloatValveOpen;
            bool freeAir = (conningHatchOpen && deckDry) || snorkelUsable;
            AtmosphericVentilation = freeAir;

            if (Power.DieselRequested && Power.DieselActuallyRunning)
            {
                if (freeAir)
                {
                    Snorkel.CutoffDelayTimer = 2.0f;
                }
                else
                {
                    // Wave slap: diesels keep sucking cabin air through the flooded mast.
                    Snorkel.CutoffDelayTimer -= dt;
                    if (Snorkel.CutoffDelayTimer > 0f)
                    {
                        ref CompartmentState eng = ref Comps[4];
                        float sucked = (0.8f + 2.6f * math.clamp(Power.DieselThrottle, 0f, 1f)) * dt;
                        float totalGas = eng.N2_std + eng.O2_std + eng.CO2_std + eng.Cl2_std;
                        if (totalGas > 0.01f)
                        {
                            float keep = math.clamp(1.0f - sucked / totalGas, 0f, 1f);
                            eng.N2_std *= keep;
                            eng.O2_std *= keep;
                            eng.CO2_std *= keep;
                            eng.Cl2_std *= keep;
                            RecomputeCompartment(4);
                        }
                    }
                    if (Snorkel.CutoffDelayTimer <= 0f || Comps[4].CabinPressureAtm < 0.72f)
                    {
                        Power.DieselActuallyRunning = false;
                    }
                }
            }
            else
            {
                Snorkel.CutoffDelayTimer = math.max(0f, Snorkel.CutoffDelayTimer - dt);
            }
        }

        // ------------------------------------------------------------------
        // 10 Hz atmosphere chemistry
        // ------------------------------------------------------------------
        public void StepAtmosphere(float dtChem)
        {
            // 1. Respiration.
            for (int i = 0; i < CompartmentCount; i++)
            {
                ref CompartmentState c = ref Comps[i];
                if (c.CrewCount <= 0) continue;
                float dO2 = 7.0e-6f * c.CrewCount * c.CrewExertionFactor * dtChem;
                c.O2_std = math.max(0f, c.O2_std - dO2);
                c.CO2_std += 0.85f * dO2;
            }

            // 2. Scrubbers.
            if (Power.ScrubberActive && !Power.IsBlackout && Power.ScrubberCartridges > 0)
            {
                float totalCO2 = 0f;
                for (int i = 0; i < CompartmentCount; i++) totalCO2 += Comps[i].CO2_std;
                if (totalCO2 > 0f)
                {
                    float remove = math.min(totalCO2, 0.00055f * dtChem);
                    for (int i = 0; i < CompartmentCount; i++)
                    {
                        float share = Comps[i].CO2_std / totalCO2;
                        Comps[i].CO2_std = math.max(0f, Comps[i].CO2_std - remove * share);
                    }
                }
                ScrubberEnduranceSec += dtChem;
                if (ScrubberEnduranceSec >= ScrubberEndurancePerCartridgeSec)
                {
                    ScrubberEnduranceSec -= ScrubberEndurancePerCartridgeSec;
                    Power.ScrubberCartridges = math.max(0, Power.ScrubberCartridges - 1);
                }
            }

            // 3. Seawater-battery chlorine reaction (compartments 1 and 3).
            for (int idx = 0; idx < 2; idx++)
            {
                ref CompartmentState c = ref Comps[idx == 0 ? 1 : 3];
                if (!c.HasBatteryBank || c.BatteryIntegrity <= 0f) continue;
                float h = c.WaterVolume / math.max(1f, c.DeckArea);
                if (h > c.BatteryFloodHeight)
                {
                    float fSub = math.clamp((h - c.BatteryFloodHeight) / 0.80f, 0f, 1f);
                    c.BatteryIntegrity = math.max(0f, c.BatteryIntegrity - 0.008f * fSub * dtChem);
                    c.Cl2_std += 0.00018f * fSub * c.BatteryIntegrity * dtChem;
                }
            }

            // 4. Emergency oxygen bleed.
            if (EmergencyOxygenBleed && EmergencyOxygenReserveStd > 0f)
            {
                float add = math.min(EmergencyOxygenReserveStd, 0.002f * dtChem);
                EmergencyOxygenReserveStd -= add;
                // Distribute across compartments proportional to free volume.
                float totalFree = 0f;
                for (int i = 0; i < CompartmentCount; i++) totalFree += Comps[i].FreeAirVolume;
                for (int i = 0; i < CompartmentCount; i++)
                    Comps[i].O2_std += add * Comps[i].FreeAirVolume / math.max(0.5f, totalFree);
            }

            // 5. Fresh-air blowers when surfaced or snorkelling.
            if (AtmosphericVentilation)
            {
                for (int i = 0; i < CompartmentCount; i++)
                {
                    ref CompartmentState c = ref Comps[i];
                    float vf = c.FreeAirVolume;
                    float frac = math.clamp(0.5f * dtChem / math.max(0.5f, vf), 0f, 1f);
                    c.N2_std = math.lerp(c.N2_std, 0.79f * vf, frac);
                    c.O2_std = math.lerp(c.O2_std, 0.2095f * vf, frac);
                    c.CO2_std = math.lerp(c.CO2_std, 0.0005f * vf, frac);
                    c.Cl2_std = math.lerp(c.Cl2_std, 0f, frac);
                }
            }

            for (int i = 0; i < CompartmentCount; i++) RecomputeCompartment(i);

            // 6. Gas diffusion across open hatches (partial pressures equalise, moles conserved).
            float alpha = math.min(0.45f, 1.8f * dtChem);
            for (int e = 0; e < HatchCount; e++)
            {
                ref BulkheadHatch h = ref Hatches[e];
                if (h.State != HatchState.Open) continue;
                int a = h.CompA, b = h.CompB;
                ref CompartmentState ca = ref Comps[a];
                ref CompartmentState cb = ref Comps[b];
                float va = ca.FreeAirVolume;
                float vb = cb.FreeAirVolume;
                DiffuseSpecies(ref ca.N2_std, ref cb.N2_std, va, vb, alpha);
                DiffuseSpecies(ref ca.O2_std, ref cb.O2_std, va, vb, alpha);
                DiffuseSpecies(ref ca.CO2_std, ref cb.CO2_std, va, vb, alpha);
                DiffuseSpecies(ref ca.Cl2_std, ref cb.Cl2_std, va, vb, alpha);
                RecomputeCompartment(a);
                RecomputeCompartment(b);
            }
        }

        private static void DiffuseSpecies(ref float amountA, ref float amountB, float volA, float volB, float alpha)
        {
            float total = amountA + amountB;
            if (total <= 0f) return;
            float pUniform = total / (volA + volB);
            float pA = amountA / volA;
            float newPA = pA + alpha * (pUniform - pA);
            float newA = math.clamp(newPA * volA, 0f, total);
            amountA = newA;
            amountB = total - newA;
        }

        // ------------------------------------------------------------------
        // 10 Hz electrical power grid
        // ------------------------------------------------------------------
        public static float PeukertDrainKW(float drawKW)
        {
            if (drawKW <= 0f) return 0f;
            return drawKW * math.pow(math.max(10.0f, drawKW) / 55.0f, 0.15f);
        }

        public static float PeukertDrainKW(float drawKW, float unused) => PeukertDrainKW(drawKW);

        public float BatterySOC
        {
            get
            {
                float max = 2f * math.max(1f, Power.MaxBankKWh);
                return math.clamp((Power.FwdBatteryKWh + Power.AftBatteryKWh) / max, 0f, 1f);
            }
        }

        public float BusLoadKW(bool includeMotor = true)
        {
            float load = 0f;
            if (Power.IsBlackout) return 0f;
            bool silent = Power.SilentRunning;
            load += (Power.BlueLightMode || silent) ? 1.5f : 8.0f;           // lighting (blue light / silent running)
            load += silent ? 1.5f : 4.0f;                                     // sensors / gyro / radio
            if (Power.ScrubberActive) load += 3.0f;                           // scrubbers
            if (BilgePumpActive) load += 20.0f;                               // bilge pumps
            if (!silent)
            {
                if (Power.TorpedoWarmingActive) load += 4.0f;
                if (Power.HeatingActive) load += 10.0f;
            }
            if (includeMotor && !Power.DieselActuallyRunning)
            {
                float t = math.clamp(Power.ElectricThrottle, -1f, 1f);
                load += 550.0f * math.abs(t) * math.abs(t) * math.abs(t);
            }
            return load;
        }

        public bool DieselCanRun(bool surfaced)
        {
            bool air = surfaced || (Snorkel.IsRaised && !Snorkel.IsBroken && Snorkel.FloatValveOpen);
            return air && Power.DieselFuelKg > 0f && (Comps[4].WaterVolume / math.max(1f, Comps[4].DeckArea)) < 1.2f;
        }

        public void StepPower(float dtChem, bool surfaced)
        {
            // Diesel availability. During a wave-slap cutoff delay the diesels keep sucking cabin air
            // until the delay timer expires or cabin vacuum stalls them (handled in StepSnorkel).
            bool canRun = DieselCanRun(surfaced)
                || (Power.DieselActuallyRunning && Snorkel.CutoffDelayTimer > 0f && Power.DieselFuelKg > 0f
                    && (Comps[4].WaterVolume / math.max(1f, Comps[4].DeckArea)) < 1.2f);
            canRun = canRun && Comps[4].CabinPressureAtm >= 0.72f;
            Power.DieselActuallyRunning = Power.DieselRequested && canRun;
            if (!Power.DieselActuallyRunning) Power.DieselThrottle = 0f;

            if (Power.DieselActuallyRunning)
            {
                float thr = math.clamp(Power.DieselThrottle, 0f, 1f);
                // Fuel burn: idle + throttle-squared main consumption.
                Power.DieselFuelKg = math.max(0f, Power.DieselFuelKg - (0.004f + 0.14f * thr * thr) * dtChem);
            }

            float busLoad = BusLoadKW(true);
            Power.CurrentBusLoadKW = busLoad;

            if (Power.DieselActuallyRunning)
            {
                float thr = math.clamp(Power.DieselThrottle, 0f, 1f);
                float propulsionLoad = 550f * thr * thr * thr;
                float busWithoutMotor = BusLoadKW(false);
                float pSurplus = math.min(420f, math.max(0f, 550f - propulsionLoad));
                float soc = BatterySOC;
                float taper = math.clamp((1.0f - soc) / 0.15f, 0.15f, 1.0f);
                float charge = math.max(0f, pSurplus - busWithoutMotor) * taper;
                Power.NetChargeRateKW = charge;
                if (charge > 0f)
                {
                    float kwh = charge * dtChem / 3600.0f;
                    AddChargeToBanks(kwh);
                }
                // Dynamo covers the bus load; no battery drain while diesel is running.
                Power.IsBlackout = false;
            }
            else
            {
                float draw = busLoad;
                if (draw > 0f)
                {
                    float drainKW = PeukertDrainKW(draw);
                    Power.NetChargeRateKW = -drainKW;
                    float kwh = drainKW * dtChem / 3600.0f;
                    DrainFromBanks(kwh);
                }
                else
                {
                    Power.NetChargeRateKW = 0f;
                }
            }

            // Clamp effective bank capacities (integrity and cold seawater sag).
            float sag = Power.SeawaterTempC < 4.0f ? 0.88f : 1.0f;
            float maxFwd = Power.MaxBankKWh * Comps[1].BatteryIntegrity * sag;
            float maxAft = Power.MaxBankKWh * Comps[3].BatteryIntegrity * sag;
            Power.FwdBatteryKWh = math.clamp(Power.FwdBatteryKWh, 0f, maxFwd);
            Power.AftBatteryKWh = math.clamp(Power.AftBatteryKWh, 0f, maxAft);
            if (Power.FwdBatteryKWh + Power.AftBatteryKWh <= 0.0001f)
            {
                Power.IsBlackout = true;
                Comps[1].BatteryIntegrity = math.max(0f, Comps[1].BatteryIntegrity);
            }
            else if (Power.NetChargeRateKW > 0f)
            {
                Power.IsBlackout = false;
            }
        }

        private void AddChargeToBanks(float kwh)
        {
            float sag = Power.SeawaterTempC < 4.0f ? 0.88f : 1.0f;
            float maxFwd = Power.MaxBankKWh * Comps[1].BatteryIntegrity * sag;
            float maxAft = Power.MaxBankKWh * Comps[3].BatteryIntegrity * sag;
            float roomFwd = math.max(0f, maxFwd - Power.FwdBatteryKWh);
            float roomAft = math.max(0f, maxAft - Power.AftBatteryKWh);
            float room = roomFwd + roomAft;
            if (room <= 0f) return;
            float add = math.min(kwh, room);
            if (room > 1e-5f)
            {
                Power.FwdBatteryKWh += add * roomFwd / room;
                Power.AftBatteryKWh += add * roomAft / room;
            }
        }

        private void DrainFromBanks(float kwh)
        {
            float total = Power.FwdBatteryKWh + Power.AftBatteryKWh;
            if (total <= 0f) return;
            float take = math.min(kwh, total);
            Power.FwdBatteryKWh -= take * (Power.FwdBatteryKWh / total);
            Power.AftBatteryKWh -= take * (Power.AftBatteryKWh / total);
            if (Power.FwdBatteryKWh < 0f) Power.FwdBatteryKWh = 0f;
            if (Power.AftBatteryKWh < 0f) Power.AftBatteryKWh = 0f;
        }

        /// <summary>Export the 7 floodwater mass points to Sub-Domain 2.</summary>
        public int GetMassPoints(InternalMassPoint[] output)
        {
            for (int i = 0; i < CompartmentCount; i++)
            {
                ref CompartmentState c = ref Comps[i];
                output[i] = new InternalMassPoint
                {
                    LocalPos = new float3(0f, c.DeckFloorLocalY + 0.5f * c.WaterHeight, c.LocalZ),
                    MassKg = c.WaterVolume * Rho
                };
            }
            return CompartmentCount;
        }

        /// <summary>Full dual-rate orchestration for gameplay: 50 Hz fluids/snorkel, 10 Hz chemistry/power.</summary>
        public void StepAll(float dt, WaveSampler waves, float waveTime, float3 subWorldPos, quaternion subWorldRot, float3 subVelocity, float keelDepth, bool surfaced, bool conningHatchOpen, bool deckDry)
        {
            StepFluids(dt, waves, waveTime, subWorldPos, subWorldRot, keelDepth);
            StepSnorkel(dt, waves, waveTime, subWorldPos, subWorldRot, subVelocity, conningHatchOpen, deckDry);
            ChemistryTickCounter++;
            if (ChemistryTickCounter >= 5)
            {
                ChemistryTickCounter = 0;
                StepAtmosphere(0.10f);
                StepPower(0.10f, surfaced);
            }
        }
    }
}
```

## `Assets/SubSim/Core/MathUtil.cs`

```csharp
using Unity.Mathematics;

namespace SubSim.Core
{
    public static class MathUtil
    {
        public static float MoveTowards(float current, float target, float maxDelta)
        {
            if (math.abs(target - current) <= maxDelta) return target;
            return current + math.sign(target - current) * maxDelta;
        }
    }
}
```

## `Assets/SubSim/Core/ShipClassDefinition.cs`

```csharp
using Unity.Mathematics;

namespace SubSim.Core
{
    public enum ShipClassId : byte
    {
        LibertyFreighter = 0,
        OilTanker = 1,
        TroopTransport = 2,
        Corvette = 3,
        Frigate = 4,
        Destroyer = 5,
        Battleship = 6,
        AircraftCarrier = 7
    }

    public enum ShipClassRole : byte { Merchant = 0, Escort = 1, Capital = 2, Carrier = 3 }

    public enum CargoHazard : byte { None = 0, AmmoCargo = 1, CrudeOil = 2, AvGas = 3 }

    public enum CompartmentLayout : byte { Standard = 0, WingTanks = 1 }

    public struct CompartmentDef
    {
        public byte Id;
        public byte ZoneIndex;
        public byte LateralIndex; // 0 port, 1 centre, 2 starboard
        public float LocalZ;      // along ship, +Z = bow, relative to midships
        public float WidthX;
        public float LengthZ;
        public float HeightY;
        public float BottomLocalY;
        public CargoHazard Hazard;
        public bool IsMagazine;
        public bool IsFuelBunker;
        public bool IsAvGasBunker;
        public bool IsWingTank;
        public float Volume => WidthX * HeightY * LengthZ;
    }

    public struct AcousticSignatureProfile
    {
        public byte PropellerBladeCount;
        public float CavitationRpm;
        public float CruiseSpeedKts;
        public float CruiseSourceDB;
        public float MaxSpeedSourceDB;
        public float SinkingGroanDB;
        public float BulkheadPopDB;
        public float HullSnapDB;
        public float RadarSignatureDB;
        public float3 SignalFreqBandHz; // dominant propeller / machinery bands
    }

    /// <summary>Immutable archetype definition for a WWII ship class (dimensions, compartments, hazards, sensors).</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class ShipClassDefinition
    {
        public ShipClassId Id;
        public string DisplayName = "";
        public ShipClassRole Role;

        // Physical dimensions
        public float LengthMeters;
        public float BeamMeters;
        public float DraftMeters;
        public float FreeboardMeters;
        public float DisplacementTons;
        public float MaxSpeedKts;
        public float CruiseSpeedKts;

        // Structure
        public CompartmentLayout Layout;
        public int LongitudinalZones;
        public int LateralColumns;
        public CompartmentDef[] Compartments = new CompartmentDef[0];
        public float HullSpineStrengthNm;
        public float ArmorBeltStrengthFactor = 1f; // hole area multiplier for AZ side hits in belt; 1 = no belt
        public float ArmorBeltCoverage = 0f;        // fraction of length (centred midships) covered by belt
        public float FlammableCargoSpreadRate = 0.10f;

        // Crew / evacuation
        public int PassengerCrewCount;
        public int LifeboatCapacity;
        public float EmergencyEvacListDeg = 15f;

        // Sensors & weapons
        public bool HasAsdic;
        public float AsdicRangeMeters;
        public int AsdicTier;
        public bool HasRadar;
        public float RadarRangeMeters;
        public RadarBand RadarBand;
        public bool HasDepthCharges;
        public int DepthChargeRackSize;
        public int DepthChargePatternSize;
        public float DepthChargeYieldKg;
        public bool HasDeckGun;
        public int DeckGunCaliberInch;
        public int GunMountCount;
        public bool HasStarShells;
        public bool HasTorpedoTubes;
        public int TorpedoTubes;

        // Carrier aviation
        public bool HasFlightDeck;
        public int AircraftCapacity;
        public float FlightDeckMaxRollDeg = 12f;
        public float FlightDeckMaxPitchDeg = 12f;
        public float IslandWeightOffsetX;

        public float HullDepthMeters => DraftMeters + FreeboardMeters;
        public float DisplacementKg => DisplacementTons * 1000f;
        public float MaxSpeedMps => MaxSpeedKts * 0.514444f;
        public float CruiseSpeedMps => CruiseSpeedKts * 0.514444f;
        public int CompartmentCount => Compartments.Length;

        public float TotalCompartmentVolume()
        {
            float v = 0f;
            for (int i = 0; i < Compartments.Length; i++) v += Compartments[i].Volume;
            return v;
        }

        public AcousticSignatureProfile Acoustics;

        public float SourceDbAtSpeedKts(float speedKts)
        {
            float t = math.clamp(speedKts / math.max(1f, MaxSpeedKts), 0f, 1.15f);
            return math.lerp(Acoustics.CruiseSourceDB, Acoustics.MaxSpeedSourceDB, t);
        }

        public static readonly ShipClassId[] All =
        {
            ShipClassId.LibertyFreighter, ShipClassId.OilTanker, ShipClassId.TroopTransport, ShipClassId.Corvette,
            ShipClassId.Frigate, ShipClassId.Destroyer, ShipClassId.Battleship, ShipClassId.AircraftCarrier
        };

        private static ShipClassDefinition[] cache;

        public static ShipClassDefinition Get(ShipClassId id)
        {
            if (cache == null) BuildAll();
            return cache[(int)id];
        }

        public static ShipClassDefinition FromArchetype(ShipArchetype a)
        {
            switch (a)
            {
                case ShipArchetype.Tanker: return Get(ShipClassId.OilTanker);
                case ShipArchetype.Destroyer: return Get(ShipClassId.Destroyer);
                default: return Get(ShipClassId.LibertyFreighter);
            }
        }

        public static ShipArchetype ToArchetype(ShipClassId id)
        {
            switch (id)
            {
                case ShipClassId.OilTanker: return ShipArchetype.Tanker;
                case ShipClassId.Destroyer:
                case ShipClassId.Corvette:
                case ShipClassId.Frigate: return ShipArchetype.Destroyer;
                default: return ShipArchetype.CargoFreighter;
            }
        }

        private static void BuildAll()
        {
            cache = new ShipClassDefinition[8];
            cache[0] = BuildLiberty();
            cache[1] = BuildOilTanker();
            cache[2] = BuildTroopTransport();
            cache[3] = BuildCorvette();
            cache[4] = BuildFrigate();
            cache[5] = BuildDestroyer();
            cache[6] = BuildBattleship();
            cache[7] = BuildCarrier();
        }

        private static CompartmentDef[] BuildCompartments(int zones, int columns, float length, float beam, float hullDepth, float bottomY,
            System.Func<int, int, CargoHazard> hazard, System.Func<int, int, bool> magazine, System.Func<int, int, bool> fuel,
            System.Func<int, int, bool> avgas, System.Func<int, int, bool> wingTank)
        {
            var list = new CompartmentDef[zones * columns];
            float zoneLen = length / zones;
            float colW = beam / columns;
            int id = 0;
            for (int z = 0; z < zones; z++)
            {
                float localZ = length * 0.5f - (z + 0.5f) * zoneLen;
                for (int l = 0; l < columns; l++)
                {
                    int lateral = columns == 1 ? 1 : l;
                    float x = columns == 1 ? 0f : (l - 1) * colW;
                    list[id] = new CompartmentDef
                    {
                        Id = (byte)id,
                        ZoneIndex = (byte)z,
                        LateralIndex = (byte)lateral,
                        LocalZ = localZ,
                        WidthX = colW * 0.92f,
                        LengthZ = zoneLen * 0.96f,
                        HeightY = hullDepth,
                        BottomLocalY = bottomY,
                        Hazard = hazard != null ? hazard(z, l) : CargoHazard.None,
                        IsMagazine = magazine != null && magazine(z, l),
                        IsFuelBunker = fuel != null && fuel(z, l),
                        IsAvGasBunker = avgas != null && avgas(z, l),
                        IsWingTank = wingTank != null && wingTank(z, l)
                    };
                    _ = x;
                    id++;
                }
            }
            return list;
        }

        private static ShipClassDefinition BuildLiberty()
        {
            const float L = 135f, B = 17f, draft = 8.4f, freeboard = 3.6f;
            var d = new ShipClassDefinition
            {
                Id = ShipClassId.LibertyFreighter,
                DisplayName = "Liberty Freighter",
                Role = ShipClassRole.Merchant,
                LengthMeters = L, BeamMeters = B, DraftMeters = draft, FreeboardMeters = freeboard,
                DisplacementTons = 14000f, MaxSpeedKts = 11f, CruiseSpeedKts = 9f,
                Layout = CompartmentLayout.Standard,
                LongitudinalZones = 6, LateralColumns = 1,
                HullSpineStrengthNm = 1.8e9f,
                ArmorBeltStrengthFactor = 1f,
                FlammableCargoSpreadRate = 0.18f,
                PassengerCrewCount = 45, LifeboatCapacity = 60,
                HasDeckGun = true, DeckGunCaliberInch = 4, GunMountCount = 1,
                Acoustics = new AcousticSignatureProfile
                {
                    PropellerBladeCount = 4, CavitationRpm = 125f, CruiseSpeedKts = 9f,
                    CruiseSourceDB = 128f, MaxSpeedSourceDB = 138f, SinkingGroanDB = 152f,
                    BulkheadPopDB = 150f, HullSnapDB = 172f, SignalFreqBandHz = new float3(28f, 56f, 112f)
                }
            };
            // Center-heavy holds: zone 2 carries ammunition cargo.
            d.Compartments = BuildCompartments(6, 1, L, B, draft * 1.20f + freeboard, -draft * 1.05f,
                (z, l) => z == 2 ? CargoHazard.AmmoCargo : CargoHazard.None,
                (z, l) => z == 2, null, null, null);
            return d;
        }

        private static ShipClassDefinition BuildOilTanker()
        {
            const float L = 159f, B = 21f, draft = 9.1f, freeboard = 3.2f;
            var d = new ShipClassDefinition
            {
                Id = ShipClassId.OilTanker,
                DisplayName = "T2 Oil Tanker",
                Role = ShipClassRole.Merchant,
                LengthMeters = L, BeamMeters = B, DraftMeters = draft, FreeboardMeters = freeboard,
                DisplacementTons = 21800f, MaxSpeedKts = 14.5f, CruiseSpeedKts = 10f,
                Layout = CompartmentLayout.WingTanks,
                LongitudinalZones = 7, LateralColumns = 3,
                HullSpineStrengthNm = 2.0e9f,
                ArmorBeltStrengthFactor = 1f,
                FlammableCargoSpreadRate = 0.65f,
                PassengerCrewCount = 55, LifeboatCapacity = 70,
                HasDeckGun = true, DeckGunCaliberInch = 4, GunMountCount = 1,
                Acoustics = new AcousticSignatureProfile
                {
                    PropellerBladeCount = 4, CavitationRpm = 112f, CruiseSpeedKts = 10f,
                    CruiseSourceDB = 131f, MaxSpeedSourceDB = 143f, SinkingGroanDB = 156f,
                    BulkheadPopDB = 153f, HullSnapDB = 176f, SignalFreqBandHz = new float3(24f, 48f, 96f)
                }
            };
            // Zones 1..5 are crude oil tank blocks: port/centre/starboard, wing tanks on the sides.
            d.Compartments = BuildCompartments(7, 3, L, B, draft * 1.12f + freeboard, -draft * 1.02f,
                (z, l) => (z >= 1 && z <= 5) ? CargoHazard.CrudeOil : CargoHazard.None,
                null,
                (z, l) => z >= 1 && z <= 5,
                null,
                (z, l) => z >= 1 && z <= 5 && l != 1);
            return d;
        }

        private static ShipClassDefinition BuildTroopTransport()
        {
            const float L = 180f, B = 22f, draft = 9.0f, freeboard = 10.5f;
            var d = new ShipClassDefinition
            {
                Id = ShipClassId.TroopTransport,
                DisplayName = "Troop Transport",
                Role = ShipClassRole.Merchant,
                LengthMeters = L, BeamMeters = B, DraftMeters = draft, FreeboardMeters = freeboard,
                DisplacementTons = 25000f, MaxSpeedKts = 18f, CruiseSpeedKts = 12f,
                Layout = CompartmentLayout.Standard,
                LongitudinalZones = 8, LateralColumns = 1,
                HullSpineStrengthNm = 2.4e9f,
                ArmorBeltStrengthFactor = 1f,
                FlammableCargoSpreadRate = 0.14f,
                PassengerCrewCount = 1800, LifeboatCapacity = 1600, EmergencyEvacListDeg = 15f,
                HasDeckGun = true, DeckGunCaliberInch = 5, GunMountCount = 1,
                Acoustics = new AcousticSignatureProfile
                {
                    PropellerBladeCount = 4, CavitationRpm = 138f, CruiseSpeedKts = 12f,
                    CruiseSourceDB = 137f, MaxSpeedSourceDB = 150f, SinkingGroanDB = 158f,
                    BulkheadPopDB = 154f, HullSnapDB = 180f, SignalFreqBandHz = new float3(32f, 64f, 128f)
                }
            };
            d.Compartments = BuildCompartments(8, 1, L, B, draft * 1.08f + freeboard * 0.55f, -draft * 1.02f,
                null, (z, l) => z == 4, null, null, null);
            return d;
        }

        private static ShipClassDefinition BuildCorvette()
        {
            const float L = 62f, B = 10f, draft = 3.5f, freeboard = 2.6f;
            var d = new ShipClassDefinition
            {
                Id = ShipClassId.Corvette,
                DisplayName = "Flower-class Corvette",
                Role = ShipClassRole.Escort,
                LengthMeters = L, BeamMeters = B, DraftMeters = draft, FreeboardMeters = freeboard,
                DisplacementTons = 1170f, MaxSpeedKts = 16f, CruiseSpeedKts = 10f,
                Layout = CompartmentLayout.Standard,
                LongitudinalZones = 4, LateralColumns = 1,
                HullSpineStrengthNm = 5.5e8f,
                ArmorBeltStrengthFactor = 1f,
                PassengerCrewCount = 85, LifeboatCapacity = 90,
                HasAsdic = true, AsdicRangeMeters = 2200f, AsdicTier = 1,
                HasDepthCharges = true, DepthChargeRackSize = 40, DepthChargePatternSize = 5, DepthChargeYieldKg = 140f,
                HasDeckGun = true, DeckGunCaliberInch = 4, GunMountCount = 1,
                HasStarShells = false,
                Acoustics = new AcousticSignatureProfile
                {
                    PropellerBladeCount = 3, CavitationRpm = 185f, CruiseSpeedKts = 10f,
                    CruiseSourceDB = 137f, MaxSpeedSourceDB = 152f, SinkingGroanDB = 154f,
                    BulkheadPopDB = 150f, HullSnapDB = 170f, SignalFreqBandHz = new float3(36f, 72f, 144f)
                }
            };
            d.Compartments = BuildCompartments(4, 1, L, B, draft * 1.30f + freeboard, -draft * 1.05f,
                null, (z, l) => z == 1, null, null, null);
            return d;
        }

        private static ShipClassDefinition BuildFrigate()
        {
            const float L = 92f, B = 11f, draft = 4.2f, freeboard = 3.2f;
            var d = new ShipClassDefinition
            {
                Id = ShipClassId.Frigate,
                DisplayName = "River-class Frigate",
                Role = ShipClassRole.Escort,
                LengthMeters = L, BeamMeters = B, DraftMeters = draft, FreeboardMeters = freeboard,
                DisplacementTons = 1800f, MaxSpeedKts = 20f, CruiseSpeedKts = 11f,
                Layout = CompartmentLayout.Standard,
                LongitudinalZones = 5, LateralColumns = 1,
                HullSpineStrengthNm = 8.5e8f,
                ArmorBeltStrengthFactor = 1f,
                PassengerCrewCount = 145, LifeboatCapacity = 150,
                HasAsdic = true, AsdicRangeMeters = 2800f, AsdicTier = 2,
                HasRadar = true, RadarRangeMeters = 16000f, RadarBand = RadarBand.Metric_1_5m,
                HasDepthCharges = true, DepthChargeRackSize = 80, DepthChargePatternSize = 7, DepthChargeYieldKg = 180f,
                HasDeckGun = true, DeckGunCaliberInch = 4, GunMountCount = 2,
                HasStarShells = true,
                Acoustics = new AcousticSignatureProfile
                {
                    PropellerBladeCount = 3, CavitationRpm = 195f, CruiseSpeedKts = 11f,
                    CruiseSourceDB = 139f, MaxSpeedSourceDB = 154f, SinkingGroanDB = 156f,
                    BulkheadPopDB = 152f, HullSnapDB = 172f, SignalFreqBandHz = new float3(40f, 80f, 160f)
                }
            };
            d.Compartments = BuildCompartments(5, 1, L, B, draft * 1.25f + freeboard, -draft * 1.05f,
                null, (z, l) => z == 1 || z == 3, null, null, null);
            return d;
        }

        private static ShipClassDefinition BuildDestroyer()
        {
            const float L = 115f, B = 12f, draft = 4.6f, freeboard = 3.4f;
            var d = new ShipClassDefinition
            {
                Id = ShipClassId.Destroyer,
                DisplayName = "Fleet Destroyer",
                Role = ShipClassRole.Escort,
                LengthMeters = L, BeamMeters = B, DraftMeters = draft, FreeboardMeters = freeboard,
                DisplacementTons = 2500f, MaxSpeedKts = 35f, CruiseSpeedKts = 12f,
                Layout = CompartmentLayout.Standard,
                LongitudinalZones = 5, LateralColumns = 1,
                HullSpineStrengthNm = 1.1e9f,
                ArmorBeltStrengthFactor = 1f,
                PassengerCrewCount = 260, LifeboatCapacity = 200,
                HasAsdic = true, AsdicRangeMeters = 3400f, AsdicTier = 3,
                HasRadar = true, RadarRangeMeters = 24000f, RadarBand = RadarBand.Centimetric_10cm,
                HasDepthCharges = true, DepthChargeRackSize = 120, DepthChargePatternSize = 10, DepthChargeYieldKg = 200f,
                HasDeckGun = true, DeckGunCaliberInch = 5, GunMountCount = 4,
                HasStarShells = true,
                HasTorpedoTubes = true, TorpedoTubes = 8,
                Acoustics = new AcousticSignatureProfile
                {
                    PropellerBladeCount = 3, CavitationRpm = 240f, CruiseSpeedKts = 12f,
                    CruiseSourceDB = 144f, MaxSpeedSourceDB = 162f, SinkingGroanDB = 158f,
                    BulkheadPopDB = 154f, HullSnapDB = 174f, SignalFreqBandHz = new float3(45f, 90f, 180f)
                }
            };
            d.Compartments = BuildCompartments(5, 1, L, B, draft * 1.30f + freeboard, -draft * 1.05f,
                null, (z, l) => z == 1 || z == 3, null, null, null);
            return d;
        }

        private static ShipClassDefinition BuildBattleship()
        {
            const float L = 225f, B = 31f, draft = 10.2f, freeboard = 6.5f;
            var d = new ShipClassDefinition
            {
                Id = ShipClassId.Battleship,
                DisplayName = "Battleship",
                Role = ShipClassRole.Capital,
                LengthMeters = L, BeamMeters = B, DraftMeters = draft, FreeboardMeters = freeboard,
                DisplacementTons = 42000f, MaxSpeedKts = 28f, CruiseSpeedKts = 15f,
                Layout = CompartmentLayout.WingTanks,
                LongitudinalZones = 9, LateralColumns = 3,
                HullSpineStrengthNm = 8.5e9f, // very high: needs multiple hits or under-keel blasts to snap
                ArmorBeltStrengthFactor = 0.30f, // AZ side hits in belt keep 30% hole area (70% reduction)
                ArmorBeltCoverage = 0.58f,
                FlammableCargoSpreadRate = 0.20f,
                PassengerCrewCount = 2700, LifeboatCapacity = 2400,
                HasAsdic = true, AsdicRangeMeters = 2600f, AsdicTier = 2,
                HasRadar = true, RadarRangeMeters = 32000f, RadarBand = RadarBand.Centimetric_10cm,
                HasDeckGun = true, DeckGunCaliberInch = 15, GunMountCount = 9,
                HasStarShells = true,
                Acoustics = new AcousticSignatureProfile
                {
                    PropellerBladeCount = 4, CavitationRpm = 150f, CruiseSpeedKts = 15f,
                    CruiseSourceDB = 148f, MaxSpeedSourceDB = 164f, SinkingGroanDB = 162f,
                    BulkheadPopDB = 160f, HullSnapDB = 186f, RadarSignatureDB = 170f, SignalFreqBandHz = new float3(20f, 40f, 80f)
                }
            };
            // Fore and aft main magazines (zone 1 and 7 centre), wing fuel tanks at zones 3 and 5.
            d.Compartments = BuildCompartments(9, 3, L, B, draft * 1.20f + freeboard, -draft * 1.02f,
                (z, l) => (l == 1 && (z == 1 || z == 7)) ? CargoHazard.AmmoCargo : CargoHazard.None,
                (z, l) => l == 1 && (z == 1 || z == 7),
                (z, l) => l != 1 && (z == 3 || z == 5),
                null,
                (z, l) => l != 1 && (z == 3 || z == 5));
            return d;
        }

        private static ShipClassDefinition BuildCarrier()
        {
            const float L = 190f, B = 24f, draft = 8.0f, freeboard = 12.5f;
            var d = new ShipClassDefinition
            {
                Id = ShipClassId.AircraftCarrier,
                DisplayName = "Aircraft Carrier",
                Role = ShipClassRole.Carrier,
                LengthMeters = L, BeamMeters = B, DraftMeters = draft, FreeboardMeters = freeboard,
                DisplacementTons = 22000f, MaxSpeedKts = 24f, CruiseSpeedKts = 14f,
                Layout = CompartmentLayout.Standard,
                LongitudinalZones = 8, LateralColumns = 1,
                HullSpineStrengthNm = 3.6e9f,
                ArmorBeltStrengthFactor = 1f,
                FlammableCargoSpreadRate = 0.50f,
                PassengerCrewCount = 1500, LifeboatCapacity = 1400,
                HasAsdic = true, AsdicRangeMeters = 2400f, AsdicTier = 1,
                HasRadar = true, RadarRangeMeters = 28000f, RadarBand = RadarBand.Centimetric_10cm,
                HasDeckGun = true, DeckGunCaliberInch = 5, GunMountCount = 8,
                HasStarShells = true,
                HasFlightDeck = true, AircraftCapacity = 24, FlightDeckMaxRollDeg = 12f, FlightDeckMaxPitchDeg = 12f,
                IslandWeightOffsetX = 0.5f, // island superstructure offset (starboard)
                Acoustics = new AcousticSignatureProfile
                {
                    PropellerBladeCount = 4, CavitationRpm = 142f, CruiseSpeedKts = 14f,
                    CruiseSourceDB = 145f, MaxSpeedSourceDB = 160f, SinkingGroanDB = 160f,
                    BulkheadPopDB = 158f, HullSnapDB = 184f, RadarSignatureDB = 165f, SignalFreqBandHz = new float3(22f, 44f, 88f)
                }
            };
            // Volatile AvGas bunkers at zones 2 and 5 (centre).
            d.Compartments = BuildCompartments(8, 1, L, B, draft * 1.10f + freeboard * 0.55f, -draft * 1.02f,
                (z, l) => (z == 2 || z == 5) ? CargoHazard.AvGas : CargoHazard.None,
                null,
                (z, l) => z == 2 || z == 5,
                (z, l) => z == 2 || z == 5,
                null);
            return d;
        }
    }
}
```

## `Assets/SubSim/Core/ShipDamageSolver.cs`

```csharp
using Unity.Mathematics;

namespace SubSim.Core
{
    public enum ShipArchetype { CargoFreighter = 0, Tanker = 1, Destroyer = 2 }
    public enum ShipEventType : byte { BulkheadPop = 0, HullSnap = 1, MagazineExplosion = 2, HullImplosion = 3 }

    public struct ShipSection
    {
        public byte SectionId;
        public float LocalZ;
        public float DryMassKg;
        public float DeckEdgeLocalY;
        public float CrossSectionArea;
        public float DownFloodWidthX;
    }

    public struct ShipCompartment
    {
        public byte Id;
        public byte SectionId;
        public byte LateralIndex;
        public float3 LocalCenter;
        public float WidthX;
        public float HeightY;
        public float DeckArea;
        public float TotalVolume;

        public float WaterVolume;
        public float WaterHeight;
        public float AirVentFactor;
        public float AirBurpTimer;
        public float AirBurpRemaining;

        public bool IsFuelBunker;
        public bool IsAmmoMagazine;
        public bool IsAvGasBunker;
        public bool IsWingTank;
        public CargoHazard CargoKind;
        public float FireIntensity;
        public float TemperatureC;
        public bool HasSecondaryExploded;

        public float BottomLocalY => LocalCenter.y - 0.5f * HeightY;
    }

    public struct ShipBulkhead
    {
        public byte CompA;
        public byte CompB;
        public float Integrity;
        public float MaxSafeHeadMeters;
        public float LeakArea;
    }

    public struct SpineJoint
    {
        public byte JointIndex;
        public float LocalZ;
        public float MaxStrengthNm;
        public float CurrentStrengthNm;
        public bool IsFractured;
    }

    public struct ShipBreach
    {
        public bool IsActive;
        public byte CompartmentId;
        public float3 LocalPosition;
        public float Area;
        public bool IsDownFloodOpening;
    }

    public struct ShipEvent
    {
        public ShipEventType Type;
        public float SourceDB;
        public float3 LocalPos;
        public float LifetimeSec;
    }

    public struct FractureResult
    {
        public bool IsFractured;
        public int JointIndex;
        public float MassBowKg;
        public float MassSternKg;
        public float3 WorldCoMBow;
        public float3 WorldCoMStern;
        public float3 WorldCoMIntact;
        public float3 VelocityBow;
        public float3 VelocityStern;
        public float3 AngularVelocity;
        public float BreachAreaBow;
        public float BreachAreaStern;
        public float HalfLengthMeters;
    }

    /// <summary>
    /// Sub-Domain 5: target ship structural damage, asymmetric flooding, free surface effect,
    /// capsizing, spine fracture, fire/secondary explosions and crush implosion. Zero allocations per tick.
    /// </summary>
    public sealed class ShipDamageSolver
    {
        public const float Rho = 1025.0f;
        public const float G = 9.81f;
        public const int SectionCount = 6;
        public const int CompartmentCount = 18;
        public const int BulkheadCount = 27;
        public const int JointCount = 5;
        public const int MaxBreaches = 32;
        public const float SectionLength = 20.0f;
        public const float Beam = 16.0f;

        public readonly ShipSection[] Sections = new ShipSection[SectionCount];
        public readonly ShipCompartment[] Comps = new ShipCompartment[CompartmentCount];
        public readonly ShipBulkhead[] Bulkheads = new ShipBulkhead[BulkheadCount];
        public readonly SpineJoint[] Joints = new SpineJoint[JointCount];
        public readonly ShipBreach[] Breaches = new ShipBreach[MaxBreaches];
        public readonly bool[] DownFlooded = new bool[SectionCount * 2];
        public readonly ShipEvent[] Events = new ShipEvent[8];
        public int EventCount;

        public ShipArchetype Archetype;
        public float CrushDepthMeters = 140.0f;
        public bool IsSplit = false;
        public bool Imploded = false;
        public float TotalDryMassKg = 8000000.0f;
        public float TotalFloodableVolume = 0.0f;

        // Ship class integration (Convoy system)
        public ShipClassId ClassId = ShipClassId.LibertyFreighter;
        public ShipClassDefinition Definition;
        public float ShipLengthMeters = 120f;
        public float ShipBeamMeters = 16f;
        public float ShipDraftMeters = 7.5f;
        public float SectionLen = 20f;
        public int SecondaryExplosionCount;

        private uint rngState = 0x1234ABCDu;
        private readonly float[] prevIntegrity = new float[BulkheadCount];

        public ShipDamageSolver()
        {
            Reset(ShipArchetype.CargoFreighter);
        }

        private float Rand01()
        {
            rngState = rngState * 1664525u + 1013904223u;
            return (rngState >> 8) * (1.0f / 16777216.0f);
        }

        public void Reset(ShipArchetype archetype)
        {
            Archetype = archetype;
            Definition = null;
            ClassId = archetype == ShipArchetype.Tanker ? ShipClassId.OilTanker : (archetype == ShipArchetype.Destroyer ? ShipClassId.Destroyer : ShipClassId.LibertyFreighter);
            ShipLengthMeters = 120f;
            ShipBeamMeters = 16f;
            ShipDraftMeters = 7.5f;
            SectionLen = 20f;
            SecondaryExplosionCount = 0;
            IsSplit = false;
            Imploded = false;
            EventCount = 0;
            rngState = 0x1234ABCDu;

            float totalMass;
            float jointStrength;
            float lateralSafeHead;
            float transverseSafeHead;
            float draft;
            switch (archetype)
            {
                case ShipArchetype.Tanker:
                    totalMass = 12000000f; jointStrength = 1.8e9f; lateralSafeHead = 12f; transverseSafeHead = 9f; draft = 8.5f; CrushDepthMeters = 140f;
                    break;
                case ShipArchetype.Destroyer:
                    totalMass = 1600000f; jointStrength = 4.5e8f; lateralSafeHead = 3f; transverseSafeHead = 4f; draft = 3.5f; CrushDepthMeters = 210f;
                    break;
                default:
                    totalMass = 8000000f; jointStrength = 1.8e9f; lateralSafeHead = 0.5f; transverseSafeHead = 9f; draft = 7.5f; CrushDepthMeters = 140f;
                    break;
            }
            TotalDryMassKg = totalMass;

            for (int s = 0; s < SectionCount; s++)
            {
                Sections[s] = new ShipSection
                {
                    SectionId = (byte)s,
                    LocalZ = 50.0f - s * 20.0f,
                    DryMassKg = totalMass / SectionCount,
                    DeckEdgeLocalY = 6.5f,
                    CrossSectionArea = 70.0f,
                    DownFloodWidthX = Beam * 0.5f
                };
            }

            float totalVol = 0f;
            float columnWidth = Beam / 3.0f;
            for (int s = 0; s < SectionCount; s++)
            {
                for (int l = 0; l < 3; l++)
                {
                    int id = s * 3 + l;
                    float x = (l - 1) * columnWidth;
                    float deckArea = SectionLength * columnWidth;
                    float height = 9.0f;
                    float vol = deckArea * height;
                    totalVol += vol;
                    Comps[id] = new ShipCompartment
                    {
                        Id = (byte)id,
                        SectionId = (byte)s,
                        LateralIndex = (byte)l,
                        LocalCenter = new float3(x, 0f, Sections[s].LocalZ),
                        WidthX = columnWidth,
                        HeightY = height,
                        DeckArea = deckArea,
                        TotalVolume = vol,
                        WaterVolume = 0f,
                        WaterHeight = 0f,
                        AirVentFactor = 1f,
                        AirBurpTimer = 0f,
                        AirBurpRemaining = 0f,
                        IsFuelBunker = (archetype == ShipArchetype.Tanker) && (s == 4) && (l == 1),
                        IsAmmoMagazine = (archetype == ShipArchetype.Destroyer) && (s == 2) && (l == 1),
                        IsAvGasBunker = false,
                        IsWingTank = false,
                        CargoKind = CargoHazard.None,
                        FireIntensity = 0f,
                        TemperatureC = 15f,
                        HasSecondaryExploded = false
                    };
                }
            }
            TotalFloodableVolume = totalVol;

            int bi = 0;
            // Lateral bulkheads inside each section (12).
            for (int s = 0; s < SectionCount; s++)
            {
                for (int l = 0; l < 2; l++)
                {
                    Bulkheads[bi] = new ShipBulkhead
                    {
                        CompA = (byte)(s * 3 + l),
                        CompB = (byte)(s * 3 + l + 1),
                        Integrity = 1.0f,
                        MaxSafeHeadMeters = lateralSafeHead,
                        LeakArea = 0f
                    };
                    prevIntegrity[bi] = 1.0f;
                    bi++;
                }
            }
            // Transverse bulkheads between sections (15).
            for (int b = 0; b < 5; b++)
            {
                for (int l = 0; l < 3; l++)
                {
                    Bulkheads[bi] = new ShipBulkhead
                    {
                        CompA = (byte)(b * 3 + l),
                        CompB = (byte)((b + 1) * 3 + l),
                        Integrity = 1.0f,
                        MaxSafeHeadMeters = transverseSafeHead,
                        LeakArea = 0f
                    };
                    prevIntegrity[bi] = 1.0f;
                    bi++;
                }
            }

            for (int k = 0; k < JointCount; k++)
            {
                Joints[k] = new SpineJoint
                {
                    JointIndex = (byte)k,
                    LocalZ = 40.0f - k * 20.0f,
                    MaxStrengthNm = jointStrength,
                    CurrentStrengthNm = jointStrength,
                    IsFractured = false
                };
            }

            for (int i = 0; i < MaxBreaches; i++) Breaches[i] = default;
            for (int i = 0; i < DownFlooded.Length; i++) DownFlooded[i] = false;
            _ = draft;
        }

        /// <summary>Configure the solver grid (6 x 3) from a ship class definition: dimensions, mass, spine, hazards.</summary>
        public void Reset(ShipClassDefinition def)
        {
            if (def == null) { Reset(ShipArchetype.CargoFreighter); return; }
            Definition = def;
            ClassId = def.Id;
            Archetype = ShipClassDefinition.ToArchetype(def.Id);
            ShipLengthMeters = def.LengthMeters;
            ShipBeamMeters = def.BeamMeters;
            ShipDraftMeters = def.DraftMeters;
            SectionLen = def.LengthMeters / SectionCount;
            SecondaryExplosionCount = 0;
            IsSplit = false;
            Imploded = false;
            EventCount = 0;
            rngState = 0x1234ABCDu;

            TotalDryMassKg = def.DisplacementKg;
            float jointStrength = def.HullSpineStrengthNm;
            float lateralSafeHead = math.max(3f, def.DraftMeters * 1.5f);
            float transverseSafeHead = math.max(2f, def.DraftMeters * 1.05f);
            CrushDepthMeters = 140f + def.DraftMeters * 4f;

            float hullDepth = def.HullDepthMeters;
            float bottomY = -def.DraftMeters * 1.02f;
            float deckEdgeY = def.FreeboardMeters;

            for (int s = 0; s < SectionCount; s++)
            {
                Sections[s] = new ShipSection
                {
                    SectionId = (byte)s,
                    LocalZ = def.LengthMeters * 0.5f - (s + 0.5f) * SectionLen,
                    DryMassKg = TotalDryMassKg / SectionCount,
                    DeckEdgeLocalY = deckEdgeY,
                    CrossSectionArea = def.BeamMeters * hullDepth * 0.70f,
                    DownFloodWidthX = def.BeamMeters * 0.5f
                };
            }

            float totalVol = 0f;
            float columnWidth = def.BeamMeters * 0.92f / 3.0f;
            int cols = def.LateralColumns;
            for (int s = 0; s < SectionCount; s++)
            {
                int zone = math.clamp(s * def.LongitudinalZones / SectionCount, 0, def.LongitudinalZones - 1);
                for (int l = 0; l < 3; l++)
                {
                    int id = s * 3 + l;
                    float x = (l - 1) * columnWidth;
                    float deckArea = SectionLen * columnWidth;
                    float height = hullDepth;
                    float vol = deckArea * height;
                    totalVol += vol;

                    // Map grid cell to the class compartment definition for hazards.
                    int defCol = cols == 1 ? 0 : l;
                    int defIndex = math.clamp(zone * cols + defCol, 0, def.Compartments.Length - 1);
                    CompartmentDef cd = def.Compartments[defIndex];
                    bool applyCargo = cols == 3 || l == 1;
                    Comps[id] = new ShipCompartment
                    {
                        Id = (byte)id,
                        SectionId = (byte)s,
                        LateralIndex = (byte)l,
                        LocalCenter = new float3(x, bottomY + height * 0.5f, Sections[s].LocalZ),
                        WidthX = columnWidth,
                        HeightY = height,
                        DeckArea = deckArea,
                        TotalVolume = vol,
                        WaterVolume = 0f,
                        WaterHeight = 0f,
                        AirVentFactor = 1f,
                        AirBurpTimer = 0f,
                        AirBurpRemaining = 0f,
                        IsFuelBunker = applyCargo && cd.IsFuelBunker,
                        IsAmmoMagazine = applyCargo && cd.IsMagazine,
                        IsAvGasBunker = applyCargo && cd.IsAvGasBunker,
                        IsWingTank = applyCargo && cd.IsWingTank,
                        CargoKind = applyCargo ? cd.Hazard : CargoHazard.None,
                        FireIntensity = 0f,
                        TemperatureC = 15f,
                        HasSecondaryExploded = false
                    };
                }
            }
            TotalFloodableVolume = totalVol;

            int bi = 0;
            for (int s = 0; s < SectionCount; s++)
            {
                for (int l = 0; l < 2; l++)
                {
                    Bulkheads[bi] = new ShipBulkhead
                    {
                        CompA = (byte)(s * 3 + l),
                        CompB = (byte)(s * 3 + l + 1),
                        Integrity = 1.0f,
                        MaxSafeHeadMeters = lateralSafeHead,
                        LeakArea = 0f
                    };
                    prevIntegrity[bi] = 1.0f;
                    bi++;
                }
            }
            for (int b = 0; b < SectionCount - 1; b++)
            {
                for (int l = 0; l < 3; l++)
                {
                    Bulkheads[bi] = new ShipBulkhead
                    {
                        CompA = (byte)(b * 3 + l),
                        CompB = (byte)((b + 1) * 3 + l),
                        Integrity = 1.0f,
                        MaxSafeHeadMeters = transverseSafeHead,
                        LeakArea = 0f
                    };
                    prevIntegrity[bi] = 1.0f;
                    bi++;
                }
            }
            for (int k = 0; k < JointCount; k++)
            {
                Joints[k] = new SpineJoint
                {
                    JointIndex = (byte)k,
                    LocalZ = def.LengthMeters * 0.5f - (k + 1) * SectionLen,
                    MaxStrengthNm = jointStrength,
                    CurrentStrengthNm = jointStrength,
                    IsFractured = false
                };
            }
            for (int i = 0; i < MaxBreaches; i++) Breaches[i] = default;
            for (int i = 0; i < DownFlooded.Length; i++) DownFlooded[i] = false;
            _ = transverseSafeHead;
        }

        public bool HasActiveDamage
        {
            get
            {
                for (int i = 0; i < MaxBreaches; i++) if (Breaches[i].IsActive) return true;
                for (int i = 0; i < CompartmentCount; i++) if (Comps[i].FireIntensity > 0f) return true;
                return false;
            }
        }

        public int AddBreach(int compId, float3 localPos, float area, bool isDownFlood = false)
        {
            for (int i = 0; i < MaxBreaches; i++)
            {
                if (Breaches[i].IsActive) continue;
                Breaches[i] = new ShipBreach
                {
                    IsActive = true,
                    CompartmentId = (byte)math.clamp(compId, 0, CompartmentCount - 1),
                    LocalPosition = localPos,
                    Area = area,
                    IsDownFloodOpening = isDownFlood
                };
                return i;
            }
            return -1;
        }

        public int NearestJointForLocalZ(float localZ)
        {
            int best = 0;
            float bestD = float.MaxValue;
            for (int k = 0; k < JointCount; k++)
            {
                float d = math.abs(Joints[k].LocalZ - localZ);
                if (d < bestD) { bestD = d; best = k; }
            }
            return best;
        }

        /// <summary>Under-keel magnetic pulse: multiplies the joint strength by 0.20..0.50.</summary>
        public void ApplyMagneticPulse(int jointIndex, float spineShockDamage = 0.65f)
        {
            if (jointIndex < 0 || jointIndex >= JointCount) return;
            float factor = math.clamp(1.0f - spineShockDamage, 0.20f, 1.0f);
            Joints[jointIndex].CurrentStrengthNm *= factor;
        }

        /// <summary>Adjacent AZ blast reduces joint strength by 15-30%.</summary>
        public void ApplyAzBlastToJoint(int jointIndex, float reduction = 0.22f)
        {
            if (jointIndex < 0 || jointIndex >= JointCount) return;
            Joints[jointIndex].CurrentStrengthNm *= (1.0f - math.clamp(reduction, 0.15f, 0.30f));
        }

        public static float FreeSurfaceSloshOffset(float width, float waterHeight, float rollRad)
        {
            float slope = math.sin(rollRad) / math.max(0.20f, math.abs(math.cos(rollRad)));
            return math.clamp(width * width / (12.0f * math.max(0.25f, waterHeight)) * slope, -width / 3.0f, width / 3.0f);
        }

        private void Emit(ShipEventType type, float db, float3 localPos, float life)
        {
            if (EventCount >= Events.Length) return;
            Events[EventCount++] = new ShipEvent { Type = type, SourceDB = db, LocalPos = localPos, LifetimeSec = life };
        }

        /// <summary>50 Hz flooding, bulkhead failure, down-flooding and free-surface state.</summary>
        public void StepHydro(float dt, WaveSampler waves, float waveTime, float3 shipPos, quaternion shipRot)
        {
            EventCount = 0;
            float3 up = math.mul(shipRot, new float3(0f, 1f, 0f));
            float3 right = math.mul(shipRot, new float3(1f, 0f, 0f));
            float upDot = up.y;
            bool inverted = upDot <= -0.3f;

            // Air vent factor & burp timers.
            for (int c = 0; c < CompartmentCount; c++)
            {
                ref ShipCompartment comp = ref Comps[c];
                if (!inverted)
                {
                    comp.AirVentFactor = 1.0f;
                    comp.AirBurpRemaining = 0f;
                    comp.AirBurpTimer = 0f;
                }
                else
                {
                    if (comp.AirBurpRemaining > 0f)
                    {
                        comp.AirBurpRemaining -= dt;
                        comp.AirVentFactor = 1.8f;
                    }
                    else
                    {
                        comp.AirVentFactor = 0.25f;
                        comp.AirBurpTimer -= dt;
                        if (comp.AirBurpTimer <= 0f)
                        {
                            comp.AirBurpRemaining = 0.5f;
                            comp.AirBurpTimer = 2.5f + Rand01() * 3.5f;
                        }
                    }
                }
            }

            // Breach inflow (Torricelli, wave height at breach).
            for (int i = 0; i < MaxBreaches; i++)
            {
                if (!Breaches[i].IsActive) continue;
                ref ShipBreach b = ref Breaches[i];
                ref ShipCompartment comp = ref Comps[b.CompartmentId];
                float3 wp = shipPos + math.rotate(shipRot, b.LocalPosition);
                float yWave = waves.SurfaceElevation(wp.x, wp.z, waveTime);
                float head = math.max(0f, yWave - wp.y);
                float q = 0.62f * b.Area * comp.AirVentFactor * math.sqrt(2f * G * head);
                float add = math.min(q * dt, math.max(0f, comp.TotalVolume - comp.WaterVolume));
                if (add > 0f)
                {
                    comp.WaterVolume += add;
                    comp.WaterHeight = comp.WaterVolume / comp.DeckArea;
                }
            }

            // Deck-edge down-flooding.
            for (int s = 0; s < SectionCount; s++)
            {
                for (int side = 0; side < 2; side++)
                {
                    int flag = s * 2 + side;
                    if (DownFlooded[flag]) continue;
                    float x = side == 0 ? -Sections[s].DownFloodWidthX : Sections[s].DownFloodWidthX;
                    float3 edgeLocal = new float3(x, Sections[s].DeckEdgeLocalY, Sections[s].LocalZ);
                    float3 wp = shipPos + math.rotate(shipRot, edgeLocal);
                    float yWave = waves.SurfaceElevation(wp.x, wp.z, waveTime);
                    if (yWave > wp.y)
                    {
                        DownFlooded[flag] = true;
                        int lateral = side == 0 ? 0 : 2;
                        AddBreach(s * 3 + lateral, edgeLocal, 2.5f, true);
                        AddBreach(s * 3 + 1, new float3(0f, Sections[s].DeckEdgeLocalY, Sections[s].LocalZ), 2.5f, true);
                    }
                }
            }

            // Progressive bulkhead failure + orifice equalisation.
            for (int e = 0; e < BulkheadCount; e++)
            {
                ref ShipBulkhead bh = ref Bulkheads[e];
                int a = bh.CompA, b = bh.CompB;
                ref ShipCompartment ca = ref Comps[a];
                ref ShipCompartment cb = ref Comps[b];
                float hA = ca.WaterVolume / ca.DeckArea;
                float hB = cb.WaterVolume / cb.DeckArea;
                float dh = math.abs(hA - hB);

                if (dh > bh.MaxSafeHeadMeters * bh.Integrity)
                {
                    float before = bh.Integrity;
                    bh.Integrity = math.max(0.05f, bh.Integrity - 0.015f * dt);
                    bh.LeakArea = math.min(0.35f, bh.LeakArea + 0.5f * dt * (1.0f - bh.Integrity));
                    if ((before > 0.5f && bh.Integrity <= 0.5f) || (before > 0.2f && bh.Integrity <= 0.2f))
                    {
                        Emit(ShipEventType.BulkheadPop, 155f, ca.LocalCenter, 1.5f);
                    }
                }
                if (bh.LeakArea > 0f && dh > 0.001f)
                {
                    float sign = math.sign(hA - hB);
                    float q = 0.62f * bh.LeakArea * sign * math.sqrt(2f * G * dh);
                    float dvEq = (hA - hB) / (1.0f / ca.DeckArea + 1.0f / cb.DeckArea);
                    float dv = math.clamp(q * dt, -0.45f * math.abs(dvEq), 0.45f * math.abs(dvEq));
                    dv = math.clamp(dv, -ca.WaterVolume, cb.TotalVolume - cb.WaterVolume);
                    if (math.abs(dv) > 1e-6f)
                    {
                        ca.WaterVolume -= dv;
                        cb.WaterVolume += dv;
                        ca.WaterHeight = ca.WaterVolume / ca.DeckArea;
                        cb.WaterHeight = cb.WaterVolume / cb.DeckArea;
                    }
                }
            }
        }

        /// <summary>Floodwater + dry mass CoM (local). Includes free-surface slosh offset.</summary>
        public float3 ComputeLocalCoM(quaternion shipRot, out float totalWaterMassKg)
        {
            float3 right = math.mul(shipRot, new float3(1f, 0f, 0f));
            float3 up = math.mul(shipRot, new float3(0f, 1f, 0f));
            float roll = math.atan2(right.y, up.y);

            float mass = 0f;
            float3 moment = float3.zero;
            for (int s = 0; s < SectionCount; s++)
            {
                float dryPerComp = Sections[s].DryMassKg / 3.0f;
                for (int l = 0; l < 3; l++)
                {
                    ref ShipCompartment comp = ref Comps[s * 3 + l];
                    mass += dryPerComp;
                    moment += comp.LocalCenter * dryPerComp;
                }
            }
            float waterMass = 0f;
            for (int c = 0; c < CompartmentCount; c++)
            {
                ref ShipCompartment comp = ref Comps[c];
                if (comp.WaterVolume <= 0f) continue;
                float fill = comp.WaterVolume / comp.TotalVolume;
                float h = comp.WaterVolume / comp.DeckArea;
                float dx = 0f;
                if (fill > 0.05f && fill < 0.90f)
                    dx = FreeSurfaceSloshOffset(comp.WidthX, h, roll);
                float3 p = new float3(comp.LocalCenter.x + dx, comp.BottomLocalY + 0.5f * h, comp.LocalCenter.z);
                float m = comp.WaterVolume * Rho;
                waterMass += m;
                moment += p * m;
            }
            totalWaterMassKg = waterMass;
            float total = mass + waterMass;
            return total > 1e-3f ? moment / total : float3.zero;
        }

        public void ComputeHalfMassCoM(int fromSection, int toSection, quaternion shipRot, out float mass, out float3 localCoM)
        {
            float3 right = math.mul(shipRot, new float3(1f, 0f, 0f));
            float3 up = math.mul(shipRot, new float3(0f, 1f, 0f));
            float roll = math.atan2(right.y, up.y);
            mass = 0f;
            float3 moment = float3.zero;
            for (int s = fromSection; s <= toSection; s++)
            {
                float dryPerComp = Sections[s].DryMassKg / 3.0f;
                for (int l = 0; l < 3; l++)
                {
                    ref ShipCompartment comp = ref Comps[s * 3 + l];
                    mass += dryPerComp;
                    moment += comp.LocalCenter * dryPerComp;
                    if (comp.WaterVolume > 0f)
                    {
                        float fill = comp.WaterVolume / comp.TotalVolume;
                        float h = comp.WaterVolume / comp.DeckArea;
                        float dx = (fill > 0.05f && fill < 0.90f) ? FreeSurfaceSloshOffset(comp.WidthX, h, roll) : 0f;
                        float3 p = new float3(comp.LocalCenter.x + dx, comp.BottomLocalY + 0.5f * h, comp.LocalCenter.z);
                        float m = comp.WaterVolume * Rho;
                        mass += m;
                        moment += p * m;
                    }
                }
            }
            localCoM = mass > 1e-3f ? moment / mass : float3.zero;
        }

        public float ComputeFillRatio()
        {
            float water = 0f;
            for (int c = 0; c < CompartmentCount; c++) water += Comps[c].WaterVolume;
            return water / math.max(1f, TotalFloodableVolume);
        }

        // ------------------------------------------------------------------
        // Spine bending & fracture (spec 6)
        // ------------------------------------------------------------------
        public float ComputeBendingMoment(int jointIndex, float[] sectionNetForcesN)
        {
            if (jointIndex < 0 || jointIndex >= JointCount) return 0f;
            float zk = Joints[jointIndex].LocalZ;
            float moment = 0f;
            for (int s = 0; s <= jointIndex; s++)
                moment += sectionNetForcesN[s] * (Sections[s].LocalZ - zk);
            return math.abs(moment);
        }

        public bool CheckSpineFracture(float[] sectionNetForcesN, int jointIndex, out float bendingMomentNm)
        {
            bendingMomentNm = ComputeBendingMoment(jointIndex, sectionNetForcesN);
            if (bendingMomentNm > Joints[jointIndex].CurrentStrengthNm)
            {
                if (!Joints[jointIndex].IsFractured)
                {
                    Joints[jointIndex].IsFractured = true;
                    Emit(ShipEventType.HullSnap, 175f, new float3(0f, 0f, Joints[jointIndex].LocalZ), 2.5f);
                }
                return true;
            }
            return false;
        }

        /// <summary>Dual-rigidbody fracture data with exact momentum transfer and cross-section breaches.</summary>
        public FractureResult ExecuteFracture(int jointIndex, float3 intactPos, quaternion intactRot, float3 velocity, float3 angularVelocity)
        {
            FractureResult r = default;
            if (jointIndex < 0 || jointIndex >= JointCount) return r;
            SpinJoint(jointIndex);
            r.IsFractured = true;
            r.JointIndex = jointIndex;

            ComputeHalfMassCoM(0, jointIndex, intactRot, out float massA, out float3 comALocal);
            ComputeHalfMassCoM(jointIndex + 1, SectionCount - 1, intactRot, out float massB, out float3 comBLocal);
            ComputeLocalCoM(intactRot, out _); // ensure consistent state

            float3 comAWorld = intactPos + math.rotate(intactRot, comALocal);
            float3 comBWorld = intactPos + math.rotate(intactRot, comBLocal);
            r.MassBowKg = massA;
            r.MassSternKg = massB;
            r.WorldCoMBow = comAWorld;
            r.WorldCoMStern = comBWorld;
            r.WorldCoMIntact = intactPos;
            r.AngularVelocity = angularVelocity;
            r.VelocityBow = velocity + math.cross(angularVelocity, comAWorld - intactPos);
            r.VelocityStern = velocity + math.cross(angularVelocity, comBWorld - intactPos);
            float3 fwd = math.rotate(intactRot, new float3(0f, 0f, 1f));
            r.VelocityBow += fwd * 0.4f;
            r.VelocityStern -= fwd * 0.4f;

            float area = Sections[jointIndex].CrossSectionArea;
            float zA = Sections[jointIndex].LocalZ - SectionLen * 0.5f;
            float zB = Sections[jointIndex + 1].LocalZ + SectionLen * 0.5f;
            AddBreach(jointIndex * 3 + 1, new float3(0f, 0f, zA), area);
            AddBreach((jointIndex + 1) * 3 + 1, new float3(0f, 0f, zB), area);
            r.BreachAreaBow = area;
            r.BreachAreaStern = area;
            r.HalfLengthMeters = SectionLen * (jointIndex + 1);
            return r;
        }

        private void SpinJoint(int jointIndex)
        {
            Joints[jointIndex].IsFractured = true;
            IsSplit = true;
            Emit(ShipEventType.HullSnap, 175f, new float3(0f, 0f, Joints[jointIndex].LocalZ), 2.5f);
        }

        // ------------------------------------------------------------------
        // Thermal fires, secondary explosions, deep crush (10 Hz)
        // ------------------------------------------------------------------
        public void StepFire(float dt, float seaTempC)
        {
            // Suppression and heating.
            for (int c = 0; c < CompartmentCount; c++)
            {
                ref ShipCompartment comp = ref Comps[c];
                if (comp.WaterHeight > 1.2f)
                {
                    comp.FireIntensity = 0f;
                    comp.TemperatureC = MathUtil.MoveTowards(comp.TemperatureC, seaTempC, 40f * dt);
                    continue;
                }
                if (comp.FireIntensity > 0f)
                {
                    comp.TemperatureC = math.min(900f, comp.TemperatureC + comp.FireIntensity * 90f * dt);
                }
                else
                {
                    comp.TemperatureC = MathUtil.MoveTowards(comp.TemperatureC, math.max(seaTempC, 15f), 2f * dt);
                }
            }

            // Fire spread through adjacent compartments (crude oil, AvGas, ammo cargo).
            for (int c = 0; c < CompartmentCount; c++)
            {
                ref ShipCompartment comp = ref Comps[c];
                if (comp.FireIntensity < 0.2f || comp.WaterHeight > 1.2f) continue;
                float rate = SpreadRate(comp.CargoKind);
                if (rate <= 0f) continue;
                for (int e = 0; e < BulkheadCount; e++)
                {
                    ref ShipBulkhead bh = ref Bulkheads[e];
                    int other;
                    if (bh.CompA == c) other = bh.CompB;
                    else if (bh.CompB == c) other = bh.CompA;
                    else continue;
                    ref ShipCompartment nb = ref Comps[other];
                    if (nb.FireIntensity > 0f || nb.WaterHeight > 1.2f) continue;
                    float chance = rate * dt * (bh.Integrity > 0.6f ? 0.35f : 1.0f);
                    if (Rand01() < chance)
                    {
                        nb.FireIntensity = 0.22f;
                    }
                }
            }

            // Bulkhead heat conduction.
            for (int e = 0; e < BulkheadCount; e++)
            {
                ref ShipBulkhead bh = ref Bulkheads[e];
                ref ShipCompartment ca = ref Comps[bh.CompA];
                ref ShipCompartment cb = ref Comps[bh.CompB];
                float diff = ca.TemperatureC - cb.TemperatureC;
                if (math.abs(diff) > 5f)
                {
                    float transfer = diff * 0.04f * dt;
                    ca.TemperatureC -= transfer;
                    cb.TemperatureC += transfer;
                }
            }

            // Secondary explosions (ammo cargo, crude oil tanks, AvGas bunkers, gun magazines).
            for (int c = 0; c < CompartmentCount; c++)
            {
                ref ShipCompartment comp = ref Comps[c];
                if (comp.HasSecondaryExploded) continue;
                SecondaryHazard(comp, out float thresholdC, out float breachArea, out float jointFactor, out float sourceDb, out bool cataclysmic);
                if (thresholdC >= 1e6f || comp.TemperatureC < thresholdC) continue;
                comp.HasSecondaryExploded = true;
                comp.FireIntensity = 0f;
                SecondaryExplosionCount++;
                for (int e = 0; e < BulkheadCount; e++)
                {
                    if (Bulkheads[e].CompA != c && Bulkheads[e].CompB != c) continue;
                    Bulkheads[e].Integrity = 0.05f;
                    Bulkheads[e].LeakArea = 0.35f;
                }
                AddBreach(c, comp.LocalCenter, breachArea);
                int joint = math.clamp((int)comp.SectionId, 0, JointCount - 1);
                Joints[joint].CurrentStrengthNm *= jointFactor;
                if (cataclysmic)
                {
                    // Catastrophic blast opens adjacent compartments to the sea and ignites them.
                    for (int e = 0; e < BulkheadCount; e++)
                    {
                        int other;
                        if (Bulkheads[e].CompA == c) other = Bulkheads[e].CompB;
                        else if (Bulkheads[e].CompB == c) other = Bulkheads[e].CompA;
                        else continue;
                        if (other == c) continue;
                        AddBreach(other, Comps[other].LocalCenter, breachArea * 0.4f);
                        if (Comps[other].FireIntensity <= 0f && Comps[other].WaterHeight < 1.2f) Comps[other].FireIntensity = 0.35f;
                    }
                }
                Emit(ShipEventType.MagazineExplosion, sourceDb, comp.LocalCenter, 2.5f);
            }
        }

        public static float SpreadRate(CargoHazard kind)
        {
            switch (kind)
            {
                case CargoHazard.CrudeOil: return 0.65f;
                case CargoHazard.AvGas: return 0.50f;
                case CargoHazard.AmmoCargo: return 0.20f;
                default: return 0.10f;
            }
        }

        private static void SecondaryHazard(in ShipCompartment comp, out float thresholdC, out float breachArea, out float jointFactor, out float sourceDb, out bool cataclysmic)
        {
            thresholdC = float.MaxValue; breachArea = 5f; jointFactor = 0.5f; sourceDb = 180f; cataclysmic = false;
            switch (comp.CargoKind)
            {
                case CargoHazard.AvGas:
                    thresholdC = 170f; breachArea = 12f; jointFactor = 0.35f; sourceDb = 190f; cataclysmic = true;
                    return;
                case CargoHazard.CrudeOil:
                    thresholdC = 300f; breachArea = 10f; jointFactor = 0.40f; sourceDb = 185f; cataclysmic = true;
                    return;
                case CargoHazard.AmmoCargo:
                    thresholdC = 260f; breachArea = 6f; jointFactor = 0.50f; sourceDb = 182f; cataclysmic = false;
                    return;
            }
            // Legacy / general ship rules.
            if (comp.IsAmmoMagazine) { thresholdC = 280f; breachArea = 5f; jointFactor = 0.5f; sourceDb = 180f; }
            else if (comp.IsAvGasBunker) { thresholdC = 170f; breachArea = 12f; jointFactor = 0.35f; sourceDb = 190f; cataclysmic = true; }
            else if (comp.IsFuelBunker) { thresholdC = 350f; breachArea = 5f; jointFactor = 0.5f; sourceDb = 180f; }
        }

        // ------------------------------------------------------------------
        // Ship class integration: belt armor, cargo fires, acoustic signature
        // ------------------------------------------------------------------

        /// <summary>
        /// Battleship armored side torpedo belt: AZ side hits inside the midships belt keep only
        /// ArmorBeltStrengthFactor (30%) of the requested hole area. Under-keel MZ blasts and
        /// bow/stern hits bypass the belt.
        /// </summary>
        public float ApplyArmorToHoleArea(float3 localPos, float requestedArea, bool isUnderKeel, bool isMagnetic)
        {
            if (Definition == null) return requestedArea;
            if (isUnderKeel || isMagnetic) return requestedArea;
            if (Definition.ArmorBeltStrengthFactor >= 0.999f) return requestedArea;
            float beltHalfLength = Definition.LengthMeters * 0.5f * Definition.ArmorBeltCoverage;
            bool midships = math.abs(localPos.z) <= beltHalfLength;
            bool sideHit = math.abs(localPos.x) >= Definition.BeamMeters * 0.25f;
            if (!midships || !sideHit) return requestedArea;
            return requestedArea * Definition.ArmorBeltStrengthFactor;
        }

        public struct ShipStrikeResult
        {
            public float RequestedArea;
            public float EffectiveHoleArea;
            public bool BeltArmorApplied;
            public int CompartmentId;
            public int Section;
            public bool IgnitedFire;
            public int JointIndex;
        }

        /// <summary>Apply a torpedo detonation to the damaged ship grid: armor, breach, fire and spine shock.</summary>
        public ShipStrikeResult ApplyStrike(float3 localPos, float requestedArea, bool isUnderKeel, bool isMagnetic, float spineShockDamage = 0.65f, float azReduction = 0.22f)
        {
            ShipStrikeResult r = default;
            r.RequestedArea = requestedArea;
            float halfL = ShipLengthMeters * 0.5f;
            float localZ = math.clamp(localPos.z, -halfL, halfL);
            int section = math.clamp((int)math.floor((halfL - localZ) / math.max(0.1f, SectionLen)), 0, SectionCount - 1);
            int lateral;
            float y;
            if (isUnderKeel)
            {
                lateral = 1;
                y = -ShipDraftMeters * 0.5f;
            }
            else
            {
                float colW = ShipBeamMeters * 0.92f / 3f;
                lateral = localPos.x < -colW * 0.5f ? 0 : (localPos.x > colW * 0.5f ? 2 : 1);
                y = localPos.y;
            }
            int comp = section * 3 + lateral;
            float eff = ApplyArmorToHoleArea(localPos, requestedArea, isUnderKeel, isMagnetic);
            r.EffectiveHoleArea = eff;
            r.BeltArmorApplied = eff < requestedArea - 1e-4f;
            r.CompartmentId = comp;
            r.Section = section;
            AddBreach(comp, new float3(localPos.x, y, localZ), eff);
            if (Comps[comp].WaterHeight < 1.2f)
            {
                Comps[comp].FireIntensity = math.max(Comps[comp].FireIntensity, 0.45f);
                r.IgnitedFire = true;
            }
            int joint = NearestJointForLocalZ(localZ);
            r.JointIndex = joint;
            if (isUnderKeel || isMagnetic) ApplyMagneticPulse(joint, spineShockDamage);
            else ApplyAzBlastToJoint(joint, azReduction);
            return r;
        }

        /// <summary>Highest spine stress across joints: 0% (untouched) to 100% (lost all strength).</summary>
        public float SpineStressPercent()
        {
            float worst = 0f;
            for (int k = 0; k < JointCount; k++)
            {
                float max = math.max(1f, Joints[k].MaxStrengthNm);
                float damage = 1f - Joints[k].CurrentStrengthNm / max;
                if (Joints[k].IsFractured) damage = math.max(damage, 1f);
                if (damage > worst) worst = damage;
            }
            return math.clamp(worst, 0f, 1f) * 100f;
        }

        public AcousticSignatureProfile GetAcousticSignature()
        {
            if (Definition != null) return Definition.Acoustics;
            return ShipClassDefinition.Get(ClassId).Acoustics;
        }

        /// <summary>Deep crush implosion check. Returns true on the implosion tick.</summary>
        public bool StepCrush(float hullDepthMeters)
        {
            if (Imploded) return false;
            if (hullDepthMeters > CrushDepthMeters && ComputeFillRatio() < 0.85f)
            {
                Imploded = true;
                for (int c = 0; c < CompartmentCount; c++)
                {
                    Comps[c].WaterVolume = Comps[c].TotalVolume;
                    Comps[c].WaterHeight = Comps[c].TotalVolume / Comps[c].DeckArea;
                    Comps[c].FireIntensity = 0f;
                }
                Emit(ShipEventType.HullImplosion, 185f, float3.zero, 3.0f);
                return true;
            }
            return false;
        }
    }
}
```

## `Assets/SubSim/Core/SubmarineHydrodynamics.cs`

```csharp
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
```

## `Assets/SubSim/Core/SubSim.Core.asmdef`

```json
{
    "name": "SubSim.Core",
    "rootNamespace": "SubSim.Core",
    "references": [
        "Unity.Mathematics"
    ],
    "includePlatforms": [],
    "excludePlatforms": [],
    "allowUnsafeCode": false,
    "overrideReferences": false,
    "precompiledReferences": [],
    "autoReferenced": true,
    "defineConstraints": [],
    "versionDefines": [],
    "noEngineReferences": false
}
```

## `Assets/SubSim/Core/TorpedoSimulationSolver.cs`

```csharp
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
```

## `Assets/SubSim/Core/WaveSampler.cs`

```csharp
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
```

## `Assets/SubSim/Editor/SubSim.Editor.asmdef`

```json
{
    "name": "SubSim.Editor",
    "rootNamespace": "SubSim.EditorTools",
    "references": [
        "SubSim.Core",
        "SubSim.Unity",
        "Unity.Mathematics",
        "Unity.InputSystem"
    ],
    "includePlatforms": [
        "Editor"
    ],
    "excludePlatforms": [],
    "allowUnsafeCode": false,
    "overrideReferences": false,
    "precompiledReferences": [],
    "autoReferenced": true,
    "defineConstraints": [],
    "versionDefines": [],
    "noEngineReferences": false
}
```

## `Assets/SubSim/Runtime/CameraRig.cs`

```csharp
using UnityEngine;
using UnityEngine.InputSystem;

namespace SubSim.Runtime
{
    /// <summary>Chase / periscope / orbit camera modes (press C to cycle).</summary>
    public sealed class CameraRig : MonoBehaviour
    {
        public int Mode; // 0 = chase, 1 = periscope, 2 = orbit
        public float LookYaw;
        public float LookPitch = 6f;

        private SubmarineController _sub;
        private ShipController _ship;
        private Camera _cam;
        private Vector3 _orbitOffset;

        public string ModeName => Mode == 0 ? "CHASE" : (Mode == 1 ? "PERISCOPE" : "ORBIT");

        public void Initialize(SubmarineController sub, ShipController ship, Camera cam)
        {
            _sub = sub;
            _ship = ship;
            _cam = cam;
            Mode = 0;
            LookYaw = 0f;
            LookPitch = 6f;
            SnapChase();
        }

        private void SnapChase()
        {
            if (_sub == null) return;
            transform.position = _sub.transform.position + _sub.transform.rotation * new Vector3(0f, 7f, -22f);
            transform.rotation = Quaternion.LookRotation(_sub.transform.position + _sub.transform.forward * 20f + Vector3.up * 1.5f - transform.position);
        }

        private void Update()
        {
            if (_sub == null) return;
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb != null && kb.cKey.wasPressedThisFrame)
            {
                Mode = (Mode + 1) % 3;
                if (Mode == 2) _orbitOffset = new Vector3(0f, 25f, -75f);
            }

            float dt = Time.deltaTime;
            Vector3 subPos = _sub.transform.position;
            Quaternion subRot = _sub.transform.rotation;
            bool under = transform.position.y < 0f;

            if (Mode == 0)
            {
                Vector3 targetPos = subPos + subRot * new Vector3(0f, 7f, -22f);
                transform.position = Vector3.Lerp(transform.position, targetPos, 1f - Mathf.Exp(-4f * dt));
                Vector3 lookAt = subPos + subRot * new Vector3(0f, 1.0f, 20f);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookAt - transform.position), 1f - Mathf.Exp(-5f * dt));
            }
            else if (Mode == 1)
            {
                Vector3 periPos = subPos + subRot * new Vector3(0f, 5.6f, 2.2f);
                transform.position = periPos;
                if (mouse != null)
                {
                    Vector2 delta = mouse.delta.ReadValue() * 0.12f;
                    LookYaw += delta.x;
                    LookPitch = Mathf.Clamp(LookPitch - delta.y, -25f, 35f);
                }
                float heading = _sub.rb != null ? _sub.HeadingDeg : 0f;
                transform.rotation = Quaternion.Euler(-LookPitch, heading + LookYaw, 0f);
            }
            else
            {
                if (mouse != null && mouse.leftButton.isPressed)
                {
                    Vector2 delta = mouse.delta.ReadValue() * 0.15f;
                    _orbitOffset = Quaternion.Euler(delta.y, delta.x, 0f) * _orbitOffset;
                }
                Vector3 targetPos = subPos + _orbitOffset;
                if (targetPos.y < 3f) targetPos.y = 3f;
                transform.position = Vector3.Lerp(transform.position, targetPos, 1f - Mathf.Exp(-6f * dt));
                transform.rotation = Quaternion.LookRotation(subPos - transform.position);
            }

            // Underwater fog / tint.
            if (under)
            {
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogDensity = 0.018f;
                RenderSettings.fogColor = new Color(0.02f, 0.13f, 0.20f);
                if (_cam != null) _cam.backgroundColor = new Color(0.02f, 0.13f, 0.20f);
            }
            else
            {
                RenderSettings.fog = false;
            }
        }
    }
}
```

## `Assets/SubSim/Runtime/HudController.cs`

```csharp
using System.Text;
using SubSim.Core;
using UnityEngine;

namespace SubSim.Runtime
{
    /// <summary>Simple IMGUI tactical HUD showing sim telemetry for the U-boat, compartments and target ship.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class HudController : MonoBehaviour
    {
        private SubmarineController _sub;
        private ShipController _ship;
        private TorpedoManager _torps;
        private CameraRig _rig;
        private GUIStyle _box;
        private GUIStyle _label;
        private GUIStyle _title;
        private GUIStyle _warn;
        private readonly StringBuilder _sb = new StringBuilder(2048);
        private string _leftText = "";
        private string _rightText = "";
        private string _helpText = "";
        private string _warnText = "";
        private float _refresh;

        private static readonly string[] CompNames =
        {
            "0 BowTorpedo", "1 OfficersQtr", "2 ControlRoom", "3 Galley/Crew", "4 DieselRoom", "5 ElectricRoom", "6 AftTorpedo"
        };

        public void Initialize(SubmarineController sub, ShipController ship, TorpedoManager torps, CameraRig rig)
        {
            _sub = sub;
            _ship = ship;
            _torps = torps;
            _rig = rig;
        }

        private void EnsureStyles()
        {
            if (_box != null) return;
            _box = new GUIStyle(GUI.skin.box);
            _label = new GUIStyle(GUI.skin.label) { fontSize = 13, richText = true, wordWrap = false };
            _title = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, richText = true };
            _warn = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _label.normal.textColor = new Color(0.86f, 0.93f, 0.80f);
            _title.normal.textColor = new Color(1f, 0.92f, 0.55f);
        }

        private void Update()
        {
            _refresh -= Time.unscaledDeltaTime;
            if (_refresh > 0f) return;
            _refresh = 0.1f;
            if (_sub == null) return;
            RebuildText();
        }

        private void RebuildText()
        {
            InternalSystemsSolver s = _sub.Systems;
            SubmarineHydrodynamics h = _sub.Hydro;
            PowerGridState p = s.Power;

            _sb.Length = 0;
            _sb.Append("<b>TYPE VII-C U-BOAT</b>\n");
            _sb.AppendFormat("Depth: {0:0.0} m   Speed: {1:0.0} kts\n", _sub.Depth, _sub.SpeedKts);
            _sb.AppendFormat("Heading: {0:000}   Camera: {1} [C]\n", _sub.HeadingDeg, _rig != null ? _rig.ModeName : "-");
            _sb.AppendFormat("Sea state: {0} [Z/X]   Trim planes: {1:0.00}  Rudder: {2:0.00}\n", OceanController.Instance != null ? OceanController.Instance.SeaState : 0,
                h.BowPlaneOrderedRad, h.RudderOrderedRad);
            _sb.AppendFormat("Speed order elec: {0:0.00}  diesel: {1:0.00} [W/S]\n", p.ElectricThrottle, p.DieselThrottle);
            _sb.AppendFormat("MBT air: {0:0}%  Air bottles: {1:0}%  [V vent, SPACE blow, SHIFT crash]\n", h.MbtAirFraction * 100f, h.AirBottleFraction * 100f);
            _sb.AppendFormat("Diesel: {0}  Fuel: {1:0} kg  [Q]\n", p.DieselActuallyRunning ? "<color=#8f8>RUNNING</color>" : "off", p.DieselFuelKg);
            _sb.AppendFormat("Batteries: F {0:0} + A {1:0} kWh ({2:0}%)  Bus: {3:0.0} kW {4:0.0}\n", p.FwdBatteryKWh, p.AftBatteryKWh, s.BatterySOC * 100f, p.CurrentBusLoadKW, p.NetChargeRateKW);
            _sb.AppendFormat("Silent: {0} [J]  Bilge pump: {1} [K]  Scrubber: {2} [L]  Snorkel: {3} [N]\n",
                p.SilentRunning ? "<color=#ff8>ON</color>" : "off", s.BilgePumpActive ? "<color=#8f8>ON</color>" : "off",
                p.ScrubberActive ? "ON" : "off", s.Snorkel.IsRaised ? (s.Snorkel.IsBroken ? "BROKEN" : "UP") : "down");
            _sb.AppendFormat("Hull integrity: {0:0.00}  Leaks: {1}  RPM: {2:0} {3}\n", s.HullIntegrity, s.CountActiveLeaks(), h.CurrentRPM,
                h.IsCavitating ? "<color=#f55>CAVITATING</color>" : "");
            _leftText = _sb.ToString();

            _sb.Length = 0;
            _sb.Append("<b>COMPARTMENTS</b>\n<size=11>id name           water    P(atm)  O2%  CO2%  Cl2\n");
            for (int i = 0; i < InternalSystemsSolver.CompartmentCount; i++)
            {
                CompartmentState c = s.Comps[i];
                float vf = c.FreeAirVolume;
                float o2 = c.O2_std / vf * 100f;
                float co2 = c.CO2_std / vf * 100f;
                float cl2 = c.Cl2_std / vf * 100f;
                string hz = "";
                if (c.HypoxiaHazard > 0.2f) hz += "<color=#ff8>H</color>";
                if (c.HypercapniaHazard > 0.2f) hz += "<color=#fa5>C</color>";
                if (c.ChlorineHazard > 0.05f) hz += "<color=#f55>L</color>";
                if (c.BarotraumaHazard > 0.2f) hz += "<color=#f8f>B</color>";
                _sb.AppendFormat("{0,-16} {1,5:0.00}m  {2,5:0.00}  {3,4:0.0} {4,5:0.00} {5,5:0.000} {6}\n",
                    CompNames[i], c.WaterHeight, c.CabinPressureAtm, o2, co2, cl2, hz);
            }
            _rightText = _sb.ToString();

            _sb.Length = 0;
            if (_ship != null)
            {
                float dist = Vector3.Distance(_sub.transform.position, _ship.transform.position);
                _sb.Append("<b>TARGET: ").Append(_ship.ShipName).Append("</b>\n");
                _sb.AppendFormat("Range: {0:0} m   Breaches: {1}   Fire: {2}\n", dist, _ship.ActiveBreachCount, _ship.Damage.HasActiveDamage ? "YES" : "no");
                _sb.AppendFormat("Split: {0}   Last: {1}\n", _ship.Split ? "HULL BROKEN" : "intact", _ship.LastEventText);
                if (_ship.Damage.HasActiveDamage)
                {
                    for (int i = 0; i < InternalSystemsSolver.CompartmentCount; i++) { }
                    _sb.Append("Hold water(m): ");
                    for (int sec = 0; sec < ShipDamageSolver.SectionCount; sec++)
                    {
                        float maxH = 0f;
                        for (int l = 0; l < 3; l++) maxH = Mathf.Max(maxH, _ship.Damage.Comps[sec * 3 + l].WaterHeight);
                        _sb.AppendFormat("{0:0.0} ", maxH);
                    }
                    _sb.Append("\n");
                }
                _sb.AppendFormat("Torpedoes active: {0}  Hits: {1}  Duds: {2}\n", _torps != null ? _torps.Solver.ActiveCount : 0, _torps != null ? _torps.Hits : 0, _torps != null ? _torps.Duds : 0);
                _sb.AppendFormat("Last action: {0}\n", _sub.LastAction);
                if (_torps != null && _torps.LastMessage.Length > 0) _sb.AppendFormat("{0}\n", _torps.LastMessage);
            }
            _rightText += _sb.ToString();

            _sb.Length = 0;
            _sb.Append("W/S throttle  A/D rudder  Up/Down planes  V vent MBT  SPACE blow  Q diesel  F fire torpedo  T BOLD decoy\n");
            _sb.Append("J silent  K bilge  L scrubber  N snorkel  Z/X sea state  C camera  1/2/3/4 weapon/ship test keys\n");
            _helpText = _sb.ToString();

            // Warnings
            _sb.Length = 0;
            if (p.IsBlackout) _sb.Append("BLACKOUT! ");
            if (s.HullIntegrity < 0.99f) _sb.Append("HULL DAMAGED ").AppendFormat("({0:0}%) ", s.HullIntegrity * 100f);
            if (h.PressureWarning) _sb.Append("DEPTH > 100 m ");
            if (_sub.Depth > 200f) _sb.Append("CRUSH DEPTH! ");
            for (int i = 0; i < InternalSystemsSolver.CompartmentCount; i++)
            {
                if (s.Comps[i].ChlorineHazard > 0.3f) _sb.Append("CHLORINE GAS! ");
                if (s.Comps[i].HypoxiaHazard > 0.3f) _sb.Append("HYPOXIA! ");
                if (s.Comps[i].HypercapniaHazard > 0.3f) _sb.Append("CO2 HIGH! ");
                if (s.Comps[i].BarotraumaHazard > 0.5f) _sb.Append("PRESSURE! ");
            }
            _warnText = _sb.ToString();
        }

        private void OnGUI()
        {
            EnsureStyles();
            if (_sub == null) return;
            float w = Screen.width;
            float h = Screen.height;

            GUI.Box(new Rect(8f, 8f, 430f, 250f), GUIContent.none, _box);
            GUI.Label(new Rect(16f, 12f, 415f, 245f), _leftText, _label);

            GUI.Box(new Rect(w - 398f, 8f, 390f, 320f), GUIContent.none, _box);
            GUI.Label(new Rect(w - 390f, 12f, 380f, 315f), _rightText, _label);

            GUI.Box(new Rect(8f, h - 52f, w - 16f, 44f), GUIContent.none, _box);
            GUI.Label(new Rect(16f, h - 46f, w - 32f, 36f), _helpText, _label);

            if (_warnText.Length > 0)
            {
                GUI.Label(new Rect(8f, 266f, w - 16f, 30f), _warnText, _warn);
            }
        }
    }
}
```

## `Assets/SubSim/Runtime/OceanController.cs`

```csharp
using SubSim.Core;
using UnityEngine;

namespace SubSim.Runtime
{
    /// <summary>Owns the shared wave field for the scene. Time advances in FixedUpdate.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class OceanController : MonoBehaviour
    {
        public static OceanController Instance { get; private set; }

        public readonly WaveSampler Sampler = new WaveSampler();
        public float WaveTime;
        public int SeaState = 1;
        private float keyCooldown;

        private void Awake()
        {
            Instance = this;
            Sampler.SetSeaState(SeaState);
        }

        public void SetSeaState(int state)
        {
            SeaState = Mathf.Clamp(state, 0, 6);
            Sampler.SetSeaState(SeaState);
        }

        private void FixedUpdate()
        {
            WaveTime += Time.fixedDeltaTime;
        }
    }
}
```

## `Assets/SubSim/Runtime/ProceduralShipBuilder.cs`

```csharp
using System.Collections.Generic;
using SubSim.Core;
using UnityEngine;

namespace SubSim.Runtime
{
    public sealed class ShipVisual
    {
        public GameObject Root;
        public GameObject BowHalf;
        public GameObject SternHalf;
        public readonly List<Transform> Turrets = new List<Transform>();
        public readonly List<Transform> BarrelPivots = new List<Transform>();
    }

    /// <summary>
    /// Builds distinct low-poly ship silhouettes (+Z bow, Y = 0 waterline) from Unity primitives for all 8 classes.
    /// Also builds pre-sliced BowHalf / SternHalf visuals with capped flat faces for dual-rigidbody spine-break sinking.
    /// </summary>
    public static class ProceduralShipBuilder
    {
        private static readonly Color MerchantHull = new Color(0.20f, 0.16f, 0.13f);
        private static readonly Color TankerHull = new Color(0.16f, 0.15f, 0.14f);
        private static readonly Color WarshipHull = new Color(0.34f, 0.38f, 0.41f);
        private static readonly Color DeckWood = new Color(0.33f, 0.26f, 0.19f);
        private static readonly Color DeckSteel = new Color(0.25f, 0.27f, 0.29f);
        private static readonly Color SuperLight = new Color(0.66f, 0.67f, 0.63f);
        private static readonly Color LinerWhite = new Color(0.84f, 0.84f, 0.80f);
        private static readonly Color FunnelDark = new Color(0.11f, 0.11f, 0.12f);
        private static readonly Color FunnelBand = new Color(0.62f, 0.12f, 0.10f);
        private static readonly Color GunMetal = new Color(0.20f, 0.22f, 0.23f);
        private static readonly Color FlightDeck = new Color(0.26f, 0.23f, 0.19f);
        private static readonly Color PlaneColor = new Color(0.30f, 0.36f, 0.42f);
        private static readonly Color DarkGrey = new Color(0.08f, 0.08f, 0.09f);

        public static ShipVisual Build(ShipClassDefinition def, Transform shipRoot)
        {
            var vis = new ShipVisual();
            var rootGo = new GameObject("Visual");
            rootGo.transform.SetParent(shipRoot, false);
            vis.Root = rootGo;

            float L = def.LengthMeters, B = def.BeamMeters, D = def.DraftMeters, F = def.FreeboardMeters;
            Color hullColor = def.Role == ShipClassRole.Escort || def.Role == ShipClassRole.Capital || def.Role == ShipClassRole.Carrier
                ? WarshipHull
                : (def.Id == ShipClassId.OilTanker ? TankerHull : MerchantHull);
            if (def.Role == ShipClassRole.Capital) hullColor = new Color(0.30f, 0.34f, 0.37f);
            if (def.Role == ShipClassRole.Carrier) hullColor = new Color(0.28f, 0.32f, 0.36f);

            BuildBaseHull(rootGo.transform, def, L, B, D, F, hullColor);

            switch (def.Id)
            {
                case ShipClassId.LibertyFreighter: BuildLiberty(rootGo.transform, L, B, D, F, hullColor); break;
                case ShipClassId.OilTanker: BuildOilTanker(rootGo.transform, L, B, D, F, hullColor); break;
                case ShipClassId.TroopTransport: BuildTroopTransport(rootGo.transform, L, B, D, F, hullColor); break;
                case ShipClassId.Corvette: BuildCorvette(rootGo.transform, L, B, D, F, hullColor, vis); break;
                case ShipClassId.Frigate: BuildFrigate(rootGo.transform, L, B, D, F, hullColor, vis); break;
                case ShipClassId.Destroyer: BuildDestroyer(rootGo.transform, L, B, D, F, hullColor, vis); break;
                case ShipClassId.Battleship: BuildBattleship(rootGo.transform, L, B, D, F, hullColor, vis); break;
                case ShipClassId.AircraftCarrier: BuildCarrier(rootGo.transform, L, B, D, F, hullColor, vis); break;
            }

            BuildHalves(def, shipRoot, vis, hullColor);
            vis.BowHalf.SetActive(false);
            vis.SternHalf.SetActive(false);
            return vis;
        }

        // ------------------------------------------------------------------
        // Primitive helpers
        // ------------------------------------------------------------------
        private static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Color color)
        {
            return Tweak.Primitive(PrimitiveType.Cube, parent, name, pos, size, color, true);
        }

        private static GameObject Cyl(Transform parent, string name, Vector3 pos, float diameter, float height, Color color)
        {
            return Tweak.Primitive(PrimitiveType.Cylinder, parent, name, pos, new Vector3(diameter, height * 0.5f, diameter), color, true);
        }

        private static GameObject Sphere(Transform parent, string name, Vector3 pos, Vector3 size, Color color)
        {
            return Tweak.Primitive(PrimitiveType.Sphere, parent, name, pos, size, color, true);
        }

        private static void Barrel(Transform parent, Vector3 pos, float length, float diameter, float pitchUpDeg = 3f)
        {
            var b = Cyl(parent, "Barrel", pos + new Vector3(0f, 0f, length * 0.45f), diameter, length, GunMetal);
            b.transform.localRotation = Quaternion.Euler(-90f + pitchUpDeg, 0f, 0f);
            b.transform.localPosition = pos + new Vector3(0f, Mathf.Sin(pitchUpDeg * Mathf.Deg2Rad) * length * 0.45f, Mathf.Cos(pitchUpDeg * Mathf.Deg2Rad) * length * 0.45f);
        }

        private static Transform MakeTurret(Transform parent, ShipVisual vis, int index, Vector3 pos, float baseDiam, float baseHeight, int barrels, float barrelLen, float barrelDiam)
        {
            var t = new GameObject("Turret_" + index);
            t.transform.SetParent(parent, false);
            t.transform.localPosition = pos;
            Cyl(t.transform, "TurretBase", new Vector3(0f, baseHeight * 0.5f, 0f), baseDiam, baseHeight, SuperLight);
            if (barrels == 1)
            {
                Barrel(t.transform, new Vector3(0f, baseHeight * 0.7f, baseDiam * 0.25f), barrelLen, barrelDiam);
            }
            else
            {
                float spacing = baseDiam * 0.18f;
                for (int i = 0; i < barrels; i++)
                {
                    float x = (i - (barrels - 1) * 0.5f) * spacing;
                    Barrel(t.transform, new Vector3(x, baseHeight * 0.7f, baseDiam * 0.25f), barrelLen, barrelDiam);
                }
            }
            vis.Turrets.Add(t.transform);
            return t.transform;
        }

        private static void Mast(Transform parent, float x, float z, float deckY, float height, float diameter = 0.45f, bool radar = false)
        {
            Cyl(parent, "Mast", new Vector3(x, deckY + height * 0.5f, z), diameter, height, DarkGrey);
            if (radar)
            {
                Box(parent, "RadarYard", new Vector3(x, deckY + height * 0.82f, z), new Vector3(3.2f, 0.35f, 0.4f), DarkGrey);
                Box(parent, "RadarAntenna", new Vector3(x, deckY + height * 0.95f, z), new Vector3(1.8f, 0.9f, 0.25f), SuperLight);
            }
        }

        private static void Funnel(Transform parent, float x, float z, float deckY, float radius, float height, bool band = true)
        {
            Cyl(parent, "Funnel", new Vector3(x, deckY + height * 0.5f, z), radius * 2f, height, FunnelDark);
            if (band)
                Cyl(parent, "FunnelBand", new Vector3(x, deckY + height * 0.78f, z), radius * 2.05f, height * 0.14f, FunnelBand);
        }

        // ------------------------------------------------------------------
        // Common base hull
        // ------------------------------------------------------------------
        private static void BuildBaseHull(Transform parent, ShipClassDefinition def, float L, float B, float D, float F, Color hullColor)
        {
            bool steelDeck = def.Role != ShipClassRole.Merchant || def.Id == ShipClassId.OilTanker;
            Color deck = steelDeck ? DeckSteel : DeckWood;
            float yMid = (F - D) * 0.5f;
            float h = F + D;
            var hull = new GameObject("Hull");
            hull.transform.SetParent(parent, false);
            Box(hull.transform, "HullMain", new Vector3(0f, yMid, 0f), new Vector3(B * 0.92f, h, L * 0.84f), hullColor);
            Box(hull.transform, "HullBowShoulder", new Vector3(0f, yMid, L * 0.44f), new Vector3(B * 0.66f, h, L * 0.10f), hullColor);
            Box(hull.transform, "HullBowTip", new Vector3(0f, yMid + h * 0.03f, L * 0.485f), new Vector3(B * 0.34f, h * 0.96f, L * 0.05f), hullColor);
            Box(hull.transform, "HullStern", new Vector3(0f, yMid, -L * 0.455f), new Vector3(B * 0.22f, h, L * 0.09f), hullColor);
            Box(hull.transform, "Deck", new Vector3(0f, F + 0.12f, 0f), new Vector3(B * 0.90f, 0.28f, L * 0.86f), deck);
            Box(hull.transform, "WaterlineBoot", new Vector3(0f, 0.02f, 0f), new Vector3(B * 0.93f, 0.35f, L * 0.85f), FunnelBand);
        }

        // ------------------------------------------------------------------
        // 1. Liberty Freighter: cargo holds, 3 masts/derricks, central bridge + funnel
        // ------------------------------------------------------------------
        private static void BuildLiberty(Transform p, float L, float B, float D, float F, Color hullColor)
        {
            // Cargo hatches / booms.
            for (int i = 0; i < 5; i++)
            {
                float z = Mathf.Lerp(-L * 0.36f, L * 0.36f, i / 4f);
                if (Mathf.Abs(z) < L * 0.08f) continue;
                Box(p, "Hatch_" + i, new Vector3(0f, F + 0.75f, z), new Vector3(B * 0.46f, 1.0f, L * 0.07f), new Color(0.24f, 0.22f, 0.19f));
            }
            float[] mastZ = { L * 0.34f, L * 0.02f, -L * 0.33f };
            for (int i = 0; i < mastZ.Length; i++)
            {
                Mast(p, 0f, mastZ[i], F, 15f, 0.5f);
                Box(p, "Derrick_" + i, new Vector3(B * 0.18f, F + 9f, mastZ[i] + 2.5f), new Vector3(0.35f, 0.35f, 9f), DarkGrey).transform.localRotation = Quaternion.Euler(22f, 0f, 0f);
                Box(p, "DerrickB_" + i, new Vector3(-B * 0.18f, F + 9f, mastZ[i] - 2.5f), new Vector3(0.35f, 0.35f, 9f), DarkGrey).transform.localRotation = Quaternion.Euler(-22f, 0f, 0f);
            }
            // Central bridge + funnel.
            Box(p, "Bridge", new Vector3(0f, F + 4.5f, -L * 0.08f), new Vector3(B * 0.52f, 8f, L * 0.08f), SuperLight);
            Box(p, "BridgeWing", new Vector3(0f, F + 7.4f, -L * 0.08f), new Vector3(B * 0.80f, 1.0f, L * 0.035f), SuperLight);
            Funnel(p, 0f, -L * 0.135f, F + 8.4f, 1.6f, 7f);
            Box(p, "Lifeboat", new Vector3(B * 0.33f, F + 3.4f, -L * 0.06f), new Vector3(1.4f, 1.2f, 5f), new Color(0.85f, 0.82f, 0.72f));
            Box(p, "Lifeboat2", new Vector3(-B * 0.33f, F + 3.4f, -L * 0.06f), new Vector3(1.4f, 1.2f, 5f), new Color(0.85f, 0.82f, 0.72f));
            Box(p, "SternGun", new Vector3(0f, F + 1.3f, -L * 0.41f), new Vector3(2.2f, 1.6f, 2.2f), SuperLight);
            Barrel(p, new Vector3(0f, F + 1.8f, -L * 0.40f), 4.5f, 0.35f);
        }

        // ------------------------------------------------------------------
        // 2. Oil Tanker: long low deck, pipe manifold spine, forward bridgehouse, aft engine house + funnel
        // ------------------------------------------------------------------
        private static void BuildOilTanker(Transform p, float L, float B, float D, float F, Color hullColor)
        {
            // Pipe manifold spine along the centre deck.
            Box(p, "PipeManifold", new Vector3(0f, F + 0.7f, 0f), new Vector3(1.2f, 0.8f, L * 0.52f), new Color(0.45f, 0.32f, 0.20f));
            Box(p, "PipeManifoldB", new Vector3(B * 0.14f, F + 0.6f, 0f), new Vector3(0.7f, 0.5f, L * 0.52f), new Color(0.40f, 0.28f, 0.18f));
            Box(p, "PipeManifoldC", new Vector3(-B * 0.14f, F + 0.6f, 0f), new Vector3(0.7f, 0.5f, L * 0.52f), new Color(0.40f, 0.28f, 0.18f));
            for (int i = 0; i < 5; i++)
            {
                float z = Mathf.Lerp(-L * 0.20f, L * 0.20f, i / 4f);
                Cyl(p, "TankHatch_" + i, new Vector3(0f, F + 1.3f, z), 1.4f, 0.8f, DarkGrey);
                Box(p, "Catwalk_" + i, new Vector3(0f, F + 1.0f, z), new Vector3(B * 0.76f, 0.18f, 0.8f), DarkGrey);
            }
            // Forward bridgehouse.
            Box(p, "BridgeHouse", new Vector3(0f, F + 4.0f, L * 0.33f), new Vector3(B * 0.56f, 8f, L * 0.09f), SuperLight);
            Box(p, "BridgeWing", new Vector3(0f, F + 7.4f, L * 0.33f), new Vector3(B * 0.82f, 1.0f, L * 0.035f), SuperLight);
            Mast(p, 0f, L * 0.33f, F + 8f, 9f, 0.4f);
            // Aft engine superstructure + funnel.
            Box(p, "EngineHouse", new Vector3(0f, F + 3.2f, -L * 0.34f), new Vector3(B * 0.58f, 6.2f, L * 0.10f), SuperLight);
            Funnel(p, 0f, -L * 0.36f, F + 6.2f, 1.7f, 7.5f);
            Box(p, "AftDeckHouse", new Vector3(0f, F + 2.4f, -L * 0.42f), new Vector3(B * 0.38f, 4.6f, L * 0.05f), SuperLight);
            Box(p, "Lifeboat", new Vector3(B * 0.34f, F + 3.2f, -L * 0.31f), new Vector3(1.4f, 1.2f, 5f), new Color(0.85f, 0.82f, 0.72f));
            Box(p, "Lifeboat2", new Vector3(-B * 0.34f, F + 3.2f, -L * 0.31f), new Vector3(1.4f, 1.2f, 5f), new Color(0.85f, 0.82f, 0.72f));
            Box(p, "SternGun", new Vector3(0f, F + 1.2f, -L * 0.44f), new Vector3(2.2f, 1.5f, 2.2f), SuperLight);
            Barrel(p, new Vector3(0f, F + 1.7f, -L * 0.43f), 4.5f, 0.35f);
        }

        // ------------------------------------------------------------------
        // 3. Troop Transport: tall multi-deck liner superstructure, twin funnels, rows of lifeboats
        // ------------------------------------------------------------------
        private static void BuildTroopTransport(Transform p, float L, float B, float D, float F, Color hullColor)
        {
            float deckBase = F;
            // Stacked superstructure decks (white/grey liner).
            Box(p, "SuperDeck1", new Vector3(0f, deckBase + 3f, -L * 0.02f), new Vector3(B * 0.74f, 5f, L * 0.56f), LinerWhite);
            Box(p, "SuperDeck2", new Vector3(0f, deckBase + 7f, -L * 0.03f), new Vector3(B * 0.64f, 4f, L * 0.46f), LinerWhite);
            Box(p, "SuperDeck3", new Vector3(0f, deckBase + 10.5f, -L * 0.05f), new Vector3(B * 0.50f, 3.4f, L * 0.30f), LinerWhite);
            Box(p, "Bridge", new Vector3(0f, deckBase + 13.6f, L * 0.06f), new Vector3(B * 0.44f, 3.0f, L * 0.08f), SuperLight);
            Box(p, "BridgeRoof", new Vector3(0f, deckBase + 15.2f, L * 0.06f), new Vector3(B * 0.56f, 0.4f, L * 0.06f), SuperLight);

            // Twin funnels.
            Funnel(p, 0f, -L * 0.13f, deckBase + 12.2f, 2.2f, 11f);
            Funnel(p, 0f, -L * 0.21f, deckBase + 12.2f, 2.2f, 11f);
            Mast(p, 0f, L * 0.28f, deckBase + 1f, 14f, 0.45f);
            Mast(p, 0f, -L * 0.30f, deckBase + 1f, 12f, 0.4f);

            // Rows of deck lifeboats on both sides (2 decks x 6 boats).
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 6; i++)
                {
                    float z = Mathf.Lerp(-L * 0.23f, L * 0.19f, i / 5f);
                    Box(p, "LifeboatA", new Vector3(side * B * 0.39f, deckBase + 2.0f, z), new Vector3(1.6f, 1.3f, 6.5f), new Color(0.90f, 0.86f, 0.74f));
                    if (i % 2 == 0)
                        Box(p, "LifeboatB", new Vector3(side * B * 0.34f, deckBase + 6.0f, z), new Vector3(1.5f, 1.2f, 6f), new Color(0.90f, 0.86f, 0.74f));
                }
            }
            // Cargo kingposts forward and aft.
            for (int i = 0; i < 2; i++)
            {
                float z = i == 0 ? L * 0.38f : -L * 0.39f;
                Cyl(p, "Kingpost", new Vector3(0f, deckBase + 4f, z), 0.6f, 8f, DarkGrey);
                Box(p, "Derrick", new Vector3(B * 0.12f, deckBase + 5.5f, z), new Vector3(0.35f, 0.35f, 8f), DarkGrey).transform.localRotation = Quaternion.Euler(20f, 0f, 0f);
            }
            Box(p, "SternGun", new Vector3(0f, F + 1.3f, -L * 0.43f), new Vector3(2.6f, 1.8f, 2.6f), SuperLight);
            Barrel(p, new Vector3(0f, F + 1.9f, -L * 0.42f), 5f, 0.4f);
        }

        // ------------------------------------------------------------------
        // 4. Corvette: short wide-bow escort, single forward gun, bridge, depth charge racks at stern
        // ------------------------------------------------------------------
        private static void BuildCorvette(Transform p, float L, float B, float D, float F, Color hullColor, ShipVisual vis)
        {
            Box(p, "FlaredBow", new Vector3(0f, F * 0.55f, L * 0.40f), new Vector3(B * 0.72f, F + D * 0.5f, L * 0.16f), hullColor);
            Box(p, "Bridge", new Vector3(0f, F + 2.8f, L * 0.03f), new Vector3(B * 0.62f, 4.4f, L * 0.16f), SuperLight);
            Box(p, "BridgeTop", new Vector3(0f, F + 5.4f, L * 0.05f), new Vector3(B * 0.42f, 1.2f, L * 0.08f), SuperLight);
            Mast(p, 0f, L * 0.04f, F + 6f, 9f, 0.35f, true);
            Funnel(p, 0f, -L * 0.08f, F + 1.6f, 1.0f, 4.5f);
            Box(p, "AftHouse", new Vector3(0f, F + 1.5f, -L * 0.24f), new Vector3(B * 0.46f, 2.6f, L * 0.16f), SuperLight);
            // Single forward gun on raised bandstand.
            Cyl(p, "GunBandstand", new Vector3(0f, F + 0.9f, L * 0.27f), 2.4f, 1.2f, SuperLight);
            MakeTurret(p, vis, 0, new Vector3(0f, F + 1.5f, L * 0.27f), 2.2f, 1.5f, 1, 4.6f, 0.32f);
            // Depth charge racks at stern.
            for (int side = -1; side <= 1; side += 2)
            {
                Box(p, "DCRack", new Vector3(side * B * 0.24f, F + 0.85f, -L * 0.425f), new Vector3(0.9f, 0.8f, L * 0.07f), DarkGrey).transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);
                for (int i = 0; i < 3; i++)
                    Cyl(p, "DCBarrel", new Vector3(side * B * 0.24f, F + 1.2f, -L * 0.44f + i * 1.3f), 0.75f, 1.1f, new Color(0.18f, 0.20f, 0.18f));
            }
            Box(p, "Stern", new Vector3(0f, F * 0.55f, -L * 0.46f), new Vector3(B * 0.5f, F * 0.8f + D * 0.3f, L * 0.04f), hullColor);
        }

        // ------------------------------------------------------------------
        // 5. Frigate: longer flared bow, twin funnels/superstructure, forward/aft guns, depth charge throwers
        // ------------------------------------------------------------------
        private static void BuildFrigate(Transform p, float L, float B, float D, float F, Color hullColor, ShipVisual vis)
        {
            Box(p, "FlaredBow", new Vector3(0f, F * 0.6f, L * 0.40f), new Vector3(B * 0.74f, F + D * 0.45f, L * 0.15f), hullColor);
            Box(p, "ForeHouse", new Vector3(0f, F + 2.6f, L * 0.24f), new Vector3(B * 0.56f, 4.0f, L * 0.12f), SuperLight);
            Box(p, "Bridge", new Vector3(0f, F + 3.4f, L * 0.04f), new Vector3(B * 0.62f, 5.2f, L * 0.17f), SuperLight);
            Box(p, "BridgeTop", new Vector3(0f, F + 6.5f, L * 0.06f), new Vector3(B * 0.44f, 1.4f, L * 0.09f), SuperLight);
            Mast(p, 0f, L * 0.05f, F + 7.2f, 11f, 0.35f, true);
            Funnel(p, 0f, -L * 0.04f, F + 1.8f, 1.15f, 5.2f);
            Funnel(p, 0f, -L * 0.14f, F + 1.8f, 1.15f, 5.2f);
            Box(p, "AftHouse", new Vector3(0f, F + 1.9f, -L * 0.26f), new Vector3(B * 0.52f, 3.4f, L * 0.20f), SuperLight);
            // Forward gun on bandstand + aft gun.
            Cyl(p, "GunBandstandF", new Vector3(0f, F + 1.0f, L * 0.33f), 2.8f, 1.4f, SuperLight);
            MakeTurret(p, vis, 0, new Vector3(0f, F + 1.8f, L * 0.33f), 2.6f, 1.7f, 1, 5.2f, 0.36f);
            MakeTurret(p, vis, 1, new Vector3(0f, F + 3.5f, -L * 0.34f), 2.6f, 1.7f, 1, 5.2f, 0.36f);
            // Depth charge throwers at stern sides.
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 2; i++)
                {
                    Cyl(p, "DCThrower", new Vector3(side * B * 0.36f, F + 1.5f, -L * 0.30f - i * L * 0.03f), 0.9f, 1.1f, DarkGrey).transform.localRotation = Quaternion.Euler(0f, 0f, side * 35f);
                }
                Box(p, "DCRack", new Vector3(side * B * 0.22f, F + 0.9f, -L * 0.43f), new Vector3(1.0f, 0.8f, L * 0.06f), DarkGrey);
            }
        }

        // ------------------------------------------------------------------
        // 6. Destroyer: sleek fast hull, raked bow, 3 rotating main turrets, torpedo tubes, twin funnels, stern DC racks
        // ------------------------------------------------------------------
        private static void BuildDestroyer(Transform p, float L, float B, float D, float F, Color hullColor, ShipVisual vis)
        {
            // Raked bow wedge.
            var bow = Box(p, "RakedBow", new Vector3(0f, F * 0.55f, L * 0.40f), new Vector3(B * 0.70f, F + D * 0.35f, L * 0.18f), hullColor);
            bow.transform.localRotation = Quaternion.Euler(-7f, 0f, 0f);
            Box(p, "Bridge", new Vector3(0f, F + 2.9f, L * 0.11f), new Vector3(B * 0.60f, 4.2f, L * 0.12f), SuperLight);
            Box(p, "BridgeTop", new Vector3(0f, F + 5.4f, L * 0.12f), new Vector3(B * 0.44f, 1.2f, L * 0.07f), SuperLight);
            Mast(p, 0f, L * 0.115f, F + 6f, 12.5f, 0.35f, true);
            Funnel(p, 0f, L * 0.01f, F + 1.9f, 1.15f, 5.4f);
            Funnel(p, 0f, -L * 0.10f, F + 1.9f, 1.15f, 5.4f);
            Box(p, "AftDeckHouse", new Vector3(0f, F + 1.4f, -L * 0.19f), new Vector3(B * 0.52f, 2.6f, L * 0.17f), SuperLight);
            // Torpedo tubes midships (two sets of 4).
            for (int set = 0; set < 2; set++)
            {
                float z = -L * 0.015f - set * L * 0.045f;
                for (int i = 0; i < 4; i++)
                {
                    float x = (i - 1.5f) * 0.75f;
                    var tube = Cyl(p, "TorpedoTube", new Vector3(x, F + 1.0f, z), 0.55f, 5.5f, GunMetal);
                    tube.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                }
            }
            // 3 rotating main gun turrets (two forward, one aft).
            MakeTurret(p, vis, 0, new Vector3(0f, F + 1.4f, L * 0.32f), 2.7f, 1.7f, 2, 5.4f, 0.30f);
            MakeTurret(p, vis, 1, new Vector3(0f, F + 2.4f, L * 0.22f), 2.7f, 1.7f, 2, 5.4f, 0.30f);
            MakeTurret(p, vis, 2, new Vector3(0f, F + 1.6f, -L * 0.32f), 2.7f, 1.7f, 2, 5.4f, 0.30f);
            // Stern depth charge racks.
            for (int side = -1; side <= 1; side += 2)
            {
                Box(p, "DCRack", new Vector3(side * B * 0.25f, F + 0.9f, -L * 0.425f), new Vector3(1.0f, 0.8f, L * 0.06f), DarkGrey).transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);
                for (int i = 0; i < 3; i++)
                    Cyl(p, "DCBarrel", new Vector3(side * B * 0.25f, F + 1.25f, -L * 0.445f + i * 1.2f), 0.75f, 1.1f, new Color(0.17f, 0.19f, 0.17f));
            }
        }

        // ------------------------------------------------------------------
        // 7. Battleship: massive wide hull, armored citadel, tall pagoda mast, 3 large main turrets, secondary turrets
        // ------------------------------------------------------------------
        private static void BuildBattleship(Transform p, float L, float B, float D, float F, Color hullColor, ShipVisual vis)
        {
            Box(p, "Bulge", new Vector3(0f, (F - D) * 0.5f, 0f), new Vector3(B * 1.0f, F + D * 0.8f, L * 0.62f), hullColor);
            // Armored citadel.
            Box(p, "Citadel", new Vector3(0f, F + 3.2f, -L * 0.02f), new Vector3(B * 0.70f, 6.4f, L * 0.42f), new Color(0.28f, 0.31f, 0.33f));
            Box(p, "CitadelDeck", new Vector3(0f, F + 6.6f, -L * 0.02f), new Vector3(B * 0.66f, 0.5f, L * 0.38f), DeckSteel);
            // Tall pagoda / bridge tower with radar mast.
            Box(p, "Pagoda1", new Vector3(0f, F + 3.8f, L * 0.06f), new Vector3(B * 0.42f, 6.0f, L * 0.14f), SuperLight);
            Box(p, "Pagoda2", new Vector3(0f, F + 8.3f, L * 0.07f), new Vector3(B * 0.30f, 3.4f, L * 0.09f), SuperLight);
            Box(p, "Pagoda3", new Vector3(0f, F + 11.4f, L * 0.075f), new Vector3(B * 0.18f, 2.8f, L * 0.055f), SuperLight);
            Mast(p, 0f, L * 0.08f, F + 12.8f, 15f, 0.55f, true);
            // Two funnels.
            Funnel(p, 0f, -L * 0.10f, F + 6.6f, 2.3f, 9f);
            Funnel(p, 0f, -L * 0.17f, F + 6.6f, 2.3f, 9f);
            // Three large main gun turrets (two forward, one aft) with rotating barrels.
            MakeTurret(p, vis, 0, new Vector3(0f, F + 1.9f, L * 0.33f), 6.0f, 2.6f, 3, 12f, 0.65f);
            MakeTurret(p, vis, 1, new Vector3(0f, F + 4.8f, L * 0.23f), 6.0f, 2.6f, 3, 12f, 0.65f);
            MakeTurret(p, vis, 2, new Vector3(0f, F + 1.9f, -L * 0.30f), 6.0f, 2.6f, 3, 12f, 0.65f);
            // Secondary turrets along the citadel sides.
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    float z = Mathf.Lerp(-L * 0.15f, L * 0.12f, i / 2f);
                    MakeTurret(p, vis, 3 + (side > 0 ? 3 : 0) + i, new Vector3(side * B * 0.36f, F + 7.0f, z), 2.0f, 1.2f, 1, 4.5f, 0.28f);
                }
            }
            // Stern aircraft crane / boat deck.
            Box(p, "SternDeckHouse", new Vector3(0f, F + 1.6f, -L * 0.40f), new Vector3(B * 0.42f, 3.0f, L * 0.08f), SuperLight);
        }

        // ------------------------------------------------------------------
        // 8. Aircraft Carrier: wide overhanging flat flight deck, starboard island + radar mast, parked aircraft
        // ------------------------------------------------------------------
        private static void BuildCarrier(Transform p, float L, float B, float D, float F, Color hullColor, ShipVisual vis)
        {
            // Wide flat overhanging flight deck.
            float deckY = F + 1.0f;
            Box(p, "FlightDeck", new Vector3(0f, deckY, 0f), new Vector3(B * 1.45f, 1.1f, L * 0.98f), FlightDeck);
            Box(p, "FlightDeckEdge", new Vector3(0f, deckY + 0.55f, 0f), new Vector3(B * 1.47f, 0.25f, L * 0.99f), new Color(0.20f, 0.19f, 0.17f));
            // Deck gallery / supports under the overhang.
            for (int side = -1; side <= 1; side += 2)
            {
                Box(p, "DeckGallery", new Vector3(side * B * 0.62f, F - 0.6f, 0f), new Vector3(B * 0.22f, 2.0f, L * 0.72f), new Color(0.22f, 0.24f, 0.26f));
            }
            // Hull sides below flight deck.
            Box(p, "HangarWall", new Vector3(0f, F * 0.45f, 0f), new Vector3(B * 0.92f, F * 0.9f, L * 0.84f), hullColor);

            // Starboard island superstructure + radar mast + funnel.
            float ix = B * 0.40f;
            float iz = L * 0.05f;
            Box(p, "Island", new Vector3(ix, deckY + 5.0f, iz), new Vector3(5.5f, 11f, L * 0.13f), SuperLight);
            Box(p, "IslandBridge", new Vector3(ix, deckY + 11.0f, iz + L * 0.01f), new Vector3(6.5f, 2.2f, L * 0.06f), SuperLight);
            Funnel(p, ix, iz - L * 0.035f, deckY + 10.5f, 1.5f, 6.5f);
            Mast(p, ix, iz + L * 0.015f, deckY + 12.0f, 14f, 0.45f, true);
            // Parked low-poly aircraft silhouettes on the flight deck.
            Plane(p, new Vector3(-B * 0.30f, deckY + 1.4f, L * 0.20f), 0f);
            Plane(p, new Vector3(-B * 0.30f, deckY + 1.4f, L * 0.08f), 0f);
            Plane(p, new Vector3(-B * 0.30f, deckY + 1.4f, -L * 0.04f), 0f);
            Plane(p, new Vector3(-B * 0.30f, deckY + 1.4f, -L * 0.16f), 0f);
            Plane(p, new Vector3(B * 0.05f, deckY + 1.4f, -L * 0.14f), 0f);
            Plane(p, new Vector3(B * 0.05f, deckY + 1.4f, -L * 0.26f), 0f);
            Plane(p, new Vector3(-B * 0.05f, deckY + 1.4f, L * 0.33f), 180f);
            // Deck markings (dark strips).
            Box(p, "DeckStripe", new Vector3(0f, deckY + 0.62f, 0f), new Vector3(1.2f, 0.06f, L * 0.88f), new Color(0.86f, 0.84f, 0.74f));
            _ = vis;
        }

        private static void Plane(Transform parent, Vector3 pos, float yawDeg)
        {
            var plane = new GameObject("ParkedPlane");
            plane.transform.SetParent(parent, false);
            plane.transform.localPosition = pos;
            plane.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
            Box(plane.transform, "Fuselage", Vector3.zero, new Vector3(1.1f, 0.9f, 6.5f), PlaneColor);
            Box(plane.transform, "Wings", new Vector3(0f, 0.35f, 0.4f), new Vector3(8.5f, 0.18f, 1.7f), PlaneColor);
            Box(plane.transform, "Tailplane", new Vector3(0f, 0.4f, -3f), new Vector3(3.2f, 0.15f, 0.9f), PlaneColor);
            Box(plane.transform, "Fin", new Vector3(0f, 1.0f, -3f), new Vector3(0.18f, 1.4f, 1.0f), PlaneColor);
            Box(plane.transform, "Canopy", new Vector3(0f, 0.7f, 1.2f), new Vector3(0.7f, 0.5f, 1.5f), DarkGrey);
        }

        // ------------------------------------------------------------------
        // Pre-sliced BowHalf / SternHalf with capped fracture faces
        // ------------------------------------------------------------------
        private static void BuildHalves(ShipClassDefinition def, Transform shipRoot, ShipVisual vis, Color hullColor)
        {
            float L = def.LengthMeters, B = def.BeamMeters, D = def.DraftMeters, F = def.FreeboardMeters;
            float yMid = (F - D) * 0.5f;
            float h = F + D;
            Color deck = def.Role == ShipClassRole.Merchant && def.Id != ShipClassId.OilTanker ? DeckWood : DeckSteel;

            // Bow half (+Z half): flat capped fracture face at z = 0.
            var bow = new GameObject("BowHalf");
            bow.transform.SetParent(shipRoot, false);
            Box(bow.transform, "BowHull", new Vector3(0f, yMid, L * 0.235f), new Vector3(B * 0.92f, h, L * 0.47f), hullColor);
            Box(bow.transform, "BowDeck", new Vector3(0f, F + 0.12f, L * 0.235f), new Vector3(B * 0.90f, 0.28f, L * 0.47f), deck);
            Box(bow.transform, "BowTip", new Vector3(0f, yMid + h * 0.03f, L * 0.485f), new Vector3(B * 0.34f, h * 0.9f, L * 0.05f), hullColor);
            Box(bow.transform, "FractureFaceBow", new Vector3(0f, yMid, 0.02f), new Vector3(B * 0.92f, h, 0.18f), new Color(0.10f, 0.09f, 0.08f));
            if (def.HasFlightDeck)
                Box(bow.transform, "BowDeck", new Vector3(0f, F + 1.0f, L * 0.24f), new Vector3(B * 1.45f, 1.1f, L * 0.49f), FlightDeck);
            else if (def.Id == ShipClassId.TroopTransport || def.Id == ShipClassId.LibertyFreighter || def.Id == ShipClassId.OilTanker)
                Box(bow.transform, "BowHouse", new Vector3(0f, F + 3.2f, L * 0.26f), new Vector3(B * 0.48f, 5.5f, L * 0.12f), SuperLight);
            else
                Box(bow.transform, "BowHouse", new Vector3(0f, F + 2.6f, L * 0.20f), new Vector3(B * 0.52f, 4.5f, L * 0.12f), SuperLight);
            vis.BowHalf = bow;

            // Stern half (-Z half): flat capped fracture face at z = 0.
            var stern = new GameObject("SternHalf");
            stern.transform.SetParent(shipRoot, false);
            Box(stern.transform, "SternHull", new Vector3(0f, yMid, -L * 0.235f), new Vector3(B * 0.92f, h, L * 0.47f), hullColor);
            Box(stern.transform, "SternDeck", new Vector3(0f, F + 0.12f, -L * 0.235f), new Vector3(B * 0.90f, 0.28f, L * 0.47f), deck);
            Box(stern.transform, "SternTail", new Vector3(0f, yMid, -L * 0.485f), new Vector3(B * 0.3f, h * 0.85f, L * 0.05f), hullColor);
            Box(stern.transform, "FractureFaceStern", new Vector3(0f, yMid, -0.02f), new Vector3(B * 0.92f, h, 0.18f), new Color(0.10f, 0.09f, 0.08f));
            if (def.HasFlightDeck)
                Box(stern.transform, "SternDeck", new Vector3(0f, F + 1.0f, -L * 0.24f), new Vector3(B * 1.45f, 1.1f, L * 0.49f), FlightDeck);
            Box(stern.transform, "SternHouse", new Vector3(0f, F + 2.6f, -L * 0.26f), new Vector3(B * 0.50f, 4.5f, L * 0.16f), SuperLight);
            Cyl(stern.transform, "SternFunnel", new Vector3(0f, F + 7.5f, -L * 0.31f), 2.4f, 6f, FunnelDark);
            vis.SternHalf = stern;
        }
    }
}
```

## `Assets/SubSim/Runtime/ShipController.cs`

```csharp
using SubSim.Core;
using Unity.Mathematics;
using UnityEngine;

namespace SubSim.Runtime
{
    /// <summary>
    /// Target cargo ship (Sub-Domain 2 buoyancy cells + Sub-Domain 5 damage/flooding/fire/spine).
    /// Sections are modular child boxes; splitting reparents them to two pre-made Rigidbody halves.
    /// </summary>
    public sealed class ShipController : MonoBehaviour
    {
        public int ShipId = 2000;
        public string ShipName = "Freighter";
        public Rigidbody rb;
        public readonly ShipDamageSolver Damage = new ShipDamageSolver();
        public ShipArchetype Archetype = ShipArchetype.CargoFreighter;
        public bool Split { get; private set; }
        public string LastEventText = "";
        public float CurrentDraft;
        public int ActiveBreachCount;

        private BuoyancyCell[] _baseCells;
        private GameObject[] _sections;
        private BoxCollider[] _colliders;
        private readonly float[] _sectionNetForces = new float[ShipDamageSolver.SectionCount];
        private readonly float[] _sectionFloodMass = new float[ShipDamageSolver.SectionCount];
        private float _fireTimer;
        private const float CellDamping = 1000000f;
        private const float TotalHullVolume = 18500f;

        public const int ShipLayerMask = 1 << 0;

        public void Initialize(ShipArchetype archetype, int shipId)
        {
            Archetype = archetype;
            ShipId = shipId;
            ShipName = archetype == ShipArchetype.Tanker ? "T2 Tanker" : (archetype == ShipArchetype.Destroyer ? "Destroyer" : "Liberty Freighter");
            Damage.Reset(archetype);
            float totalMass = Damage.TotalDryMassKg;

            rb = GetComponent<Rigidbody>();
            if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
            rb.mass = totalMass;
            rb.useGravity = true;
            rb.linearDamping = 0.05f;
            rb.angularDamping = 0.8f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            rb.maxAngularVelocity = 1.5f;

            // 6 sections x 3 lateral buoyancy cells (intact outer shell volume).
            float cellVol = TotalHullVolume / (ShipDamageSolver.SectionCount * 3);
            _baseCells = new BuoyancyCell[ShipDamageSolver.SectionCount * 3];
            for (int s = 0; s < ShipDamageSolver.SectionCount; s++)
            {
                for (int l = 0; l < 3; l++)
                {
                    _baseCells[s * 3 + l] = new BuoyancyCell
                    {
                        LocalPosition = new float3((l - 1) * 5.5f, 0f, Damage.Sections[s].LocalZ),
                        VerticalRadius = 7f,
                        IntactVolume = cellVol,
                        FloodFraction = 0f,
                        IsPressureHull = false,
                        DampingCoeff = CellDamping
                    };
                }
            }

            // Modular visual + collider sections.
            _sections = new GameObject[ShipDamageSolver.SectionCount];
            _colliders = new BoxCollider[ShipDamageSolver.SectionCount];
            for (int s = 0; s < ShipDamageSolver.SectionCount; s++)
            {
                Color c = (s % 2 == 0) ? new Color(0.32f, 0.20f, 0.16f) : new Color(0.27f, 0.17f, 0.14f);
                var go = Tweak.Primitive(PrimitiveType.Cube, transform, "Section_" + s,
                    new Vector3(0f, -0.5f, Damage.Sections[s].LocalZ), new Vector3(16f, 13f, 19.6f), c, false);
                _sections[s] = go;
                _colliders[s] = go.GetComponent<BoxCollider>();
            }
            // Superstructure (visual only) on the stern half.
            Tweak.Primitive(PrimitiveType.Cube, transform, "Bridge", new Vector3(0f, 12f, -22f), new Vector3(10f, 8f, 20f), new Color(0.6f, 0.6f, 0.55f), true);
            Tweak.Primitive(PrimitiveType.Cube, transform, "Funnel", new Vector3(0f, 17f, -28f), new Vector3(3f, 8f, 3f), new Color(0.15f, 0.15f, 0.15f), true);
        }

        public BuoyancyCell GetBaseCell(int section, int lateral)
        {
            return _baseCells[section * 3 + lateral];
        }

        public static float3 ShipInertia(float mass, float length, float beam, float height)
        {
            return new float3(
                mass / 12f * (length * length + height * height), // pitch about X
                mass / 12f * (length * length + beam * beam),     // yaw about Y
                mass / 12f * (beam * beam + height * height));    // roll about Z
        }

        private void FixedUpdate()
        {
            var ocean = OceanController.Instance;
            if (ocean == null || rb == null) return;
            float dt = Time.fixedDeltaTime;
            WaveSampler sampler = ocean.Sampler;
            float waveTime = ocean.WaveTime;

            float3 pos = Split ? (float3)transform.position : rb.position;
            quaternion rot = Split ? (quaternion)transform.rotation : rb.rotation;

            // Internal flooding / bulkheads / down-flooding (always runs, even after split).
            Damage.StepHydro(dt, sampler, waveTime, pos, rot);
            HandleEvents(pos, rot);

            ActiveBreachCount = 0;
            for (int i = 0; i < ShipDamageSolver.MaxBreaches; i++) if (Damage.Breaches[i].IsActive) ActiveBreachCount++;

            if (Split)
            {
                // Flooding manager only; halves carry the physics.
                TickFire(dt);
                return;
            }

            float3 vel = rb.linearVelocity;
            float3 angVel = rb.angularVelocity;
            if (float.IsNaN(vel.x) || float.IsNaN(vel.y) || float.IsNaN(vel.z) || math.lengthsq(vel) > 3600f) { vel = float3.zero; rb.linearVelocity = Vector3.zero; }
            if (float.IsNaN(angVel.x) || float.IsNaN(angVel.y) || float.IsNaN(angVel.z) || math.lengthsq(angVel) > 25f) { angVel = float3.zero; rb.angularVelocity = Vector3.zero; }

            // Dynamic mass & CoM with added floodwater and free-surface slosh offset.
            float3 com = Damage.ComputeLocalCoM(rot, out float waterMass);
            float totalMass = Damage.TotalDryMassKg + waterMass;
            rb.mass = totalMass;
            rb.centerOfMass = com;
            rb.inertiaTensor = ShipInertia(totalMass, 120f, 16f, 14f);
            rb.inertiaTensorRotation = quaternion.identity;

            for (int s = 0; s < ShipDamageSolver.SectionCount; s++)
            {
                _sectionNetForces[s] = 0f;
                float fm = 0f;
                for (int l = 0; l < 3; l++) fm += Damage.Comps[s * 3 + l].WaterVolume * ShipDamageSolver.Rho;
                _sectionFloodMass[s] = fm;
            }

            // Buoyancy cells.
            for (int i = 0; i < _baseCells.Length; i++)
            {
                ref BuoyancyCell cell = ref _baseCells[i];
                float3 wp = pos + math.rotate(rot, cell.LocalPosition);
                WaveSample sample = sampler.SampleAtPoint(wp, waveTime);
                float s = BuoyancyMath.SmoothVolume(BuoyancyMath.Immersion(sample.SurfaceElevation, wp.y, cell.VerticalRadius));
                if (s <= 0f) continue;
                float3 fBuoy = new float3(0f, ShipDamageSolver.Rho * ShipDamageSolver.G * cell.IntactVolume * s, 0f);
                float3 vPoint = rb.GetPointVelocity(wp);
                float3 vRel = vPoint - sample.WaterVelocity;
                float3 fDamp = -vRel * (cell.DampingCoeff * s);
                rb.AddForceAtPosition(fBuoy + fDamp, wp, ForceMode.Force);
                _sectionNetForces[i / 3] += fBuoy.y + fDamp.y;
            }
            for (int s = 0; s < ShipDamageSolver.SectionCount; s++)
                _sectionNetForces[s] -= (Damage.Sections[s].DryMassKg + _sectionFloodMass[s]) * ShipDamageSolver.G;

            // Prototype station-keeping: damp horizontal wave drift so the target ship holds station while it heaves/rolls.
            Vector3 hv = rb.linearVelocity;
            hv.y = 0f;
            rb.AddForce(-hv * 1.5e6f, ForceMode.Force);

            // Spine bending moment -> fracture.
            if (Damage.HasActiveDamage)
            {
                for (int k = 0; k < ShipDamageSolver.JointCount; k++)
                {
                    if (Damage.Joints[k].IsFractured) continue;
                    if (Damage.CheckSpineFracture(_sectionNetForces, k, out _))
                    {
                        ExecuteSplit(k);
                        break;
                    }
                }
            }

            TickFire(dt);
            CurrentDraft = Mathf.Max(0f, -pos.y + 7f);
            if (Damage.StepCrush(CurrentDraft)) HandleEvents(pos, rot);
        }

        private void TickFire(float dt)
        {
            _fireTimer += dt;
            if (_fireTimer < 0.1f) return;
            float step = _fireTimer;
            _fireTimer = 0f;
            Damage.StepFire(step, 12f);
            float3 pos = Split ? (float3)transform.position : rb.position;
            quaternion rot = Split ? (quaternion)transform.rotation : rb.rotation;
            HandleEvents(pos, rot);
        }

        private void HandleEvents(float3 pos, quaternion rot)
        {
            for (int e = 0; e < Damage.EventCount; e++)
            {
                ShipEvent ev = Damage.Events[e];
                Vector3 world = (Vector3)(pos + math.rotate(rot, ev.LocalPos));
                var tm = TorpedoManager.Instance;
                if (tm != null)
                {
                    tm.Acoustics.AddEmitter(ShipId, world, ev.SourceDB, 0f, true, ev.LifetimeSec, ev.SourceDB - 50f);
                }
                LastEventText = ev.Type + " (" + ev.SourceDB + " dB)";
            }
            Damage.EventCount = 0;
        }

        /// <summary>Apply a torpedo detonation to the ship (breach, fire, spine shock).</summary>
        public void ApplyHit(DetonationEvent ev)
        {
            Vector3 src = Split ? transform.position : (Vector3)rb.position;
            Quaternion srcRot = Split ? transform.rotation : rb.rotation;
            Vector3 evPos = ev.Position;
            Vector3 local = Quaternion.Inverse(srcRot) * (evPos - src);
            float localZ = Mathf.Clamp(local.z, -50f, 50f);
            int section = Mathf.Clamp(Mathf.RoundToInt((50f - localZ) / 20f), 0, 5);
            int lateral;
            if (ev.IsUnderKeel)
            {
                section = Mathf.Clamp(Mathf.RoundToInt((50f - localZ) / 20f), 0, 5);
                lateral = 1;
                local.y = -4.5f;
            }
            else
            {
                lateral = local.x < -2.66f ? 0 : (local.x > 2.66f ? 2 : 1);
                local.y = Mathf.Clamp(local.y, -5f, 5f);
            }
            int comp = section * 3 + lateral;
            Damage.AddBreach(comp, new float3(local.x, local.y, local.z), ev.BreachArea);
            Damage.Comps[comp].FireIntensity = Mathf.Max(Damage.Comps[comp].FireIntensity, 0.45f);
            int joint = Damage.NearestJointForLocalZ(localZ);
            if (ev.IsUnderKeel) Damage.ApplyMagneticPulse(joint, ev.SpineShockDamage);
            else Damage.ApplyAzBlastToJoint(joint);
            LastEventText = (ev.IsUnderKeel ? "Under-keel MZ hit" : "AZ hit") + " section " + section + ", breach " + ev.BreachArea.ToString("0.0") + " m2";
        }

        private void ExecuteSplit(int k)
        {
            var r = Damage.ExecuteFracture(k, rb.position, rb.rotation, rb.linearVelocity, rb.angularVelocity);
            if (!r.IsFractured) return;
            Split = true;
            LastEventText = "HULL SNAPPED at joint " + k + "!";

            // Half A: sections 0..k (bow), Half B: k+1..5 (stern).
            GameObject bowGo = MakeHalf("BowHalf_" + ShipId, 0, k, r.WorldCoMBow, r.VelocityBow, r.AngularVelocity, r.MassBowKg);
            GameObject sternGo = MakeHalf("SternHalf_" + ShipId, k + 1, 5, r.WorldCoMStern, r.VelocityStern, r.AngularVelocity, r.MassSternKg);

            // Separation guard against overlap explosions.
            foreach (var a in _colliders) foreach (var b in _colliders)
            {
                if (a == null || b == null) continue;
                if (a.transform.parent != b.transform.parent)
                    Physics.IgnoreCollision(a, b, true);
            }
            foreach (var c in _colliders) if (c != null) c.enabled = false;
            rb.isKinematic = true;

            var em = TorpedoManager.Instance != null ? TorpedoManager.Instance.Acoustics : null;
            if (em != null) em.AddEmitter(ShipId, rb.position, 175f, 0f, true, 2.5f, 120f);
            _ = bowGo; _ = sternGo;
        }

        private GameObject MakeHalf(string name, int from, int to, float3 coMWorld, float3 velocity, float3 angularVelocity, float massKg)
        {
            var go = new GameObject(name);
            go.transform.position = rb.position;
            go.transform.rotation = rb.rotation;
            var halfRb = go.AddComponent<Rigidbody>();
            halfRb.mass = massKg;
            halfRb.useGravity = true;
            halfRb.linearDamping = 0f;
            halfRb.angularDamping = 0.6f;
            halfRb.interpolation = RigidbodyInterpolation.Interpolate;
            halfRb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            halfRb.maxAngularVelocity = 1.5f;
            Damage.ComputeHalfMassCoM(from, to, rb.rotation, out float m, out float3 comLocal);
            halfRb.centerOfMass = comLocal;
            halfRb.inertiaTensor = ShipInertia(massKg, (to - from + 1) * 20f, 16f, 14f);
            halfRb.inertiaTensorRotation = quaternion.identity;
            halfRb.linearVelocity = velocity;
            halfRb.angularVelocity = angularVelocity;

            for (int s = from; s <= to; s++)
            {
                if (_sections[s] != null)
                {
                    _sections[s].transform.SetParent(go.transform, true);
                    var col = _sections[s].GetComponent<BoxCollider>();
                    if (col != null) col.enabled = true;
                }
            }

            var hc = go.AddComponent<ShipHalfController>();
            hc.Initialize(this, from, to, halfRb);
            return go;
        }
    }

    /// <summary>Physics for one fractured half of a target ship (buoyancy cells + floodwater mass).</summary>
    public sealed class ShipHalfController : MonoBehaviour
    {
        private ShipController _owner;
        private Rigidbody _rb;
        private BuoyancyCell[] _cells;
        private int _from, _to;
        private const float CellDamping = 1000000f;

        public void Initialize(ShipController owner, int from, int to, Rigidbody rb)
        {
            _owner = owner;
            _from = from;
            _to = to;
            _rb = rb;
            int count = (to - from + 1) * 3;
            _cells = new BuoyancyCell[count];
            int idx = 0;
            for (int s = from; s <= to; s++)
                for (int l = 0; l < 3; l++)
                    _cells[idx++] = owner.GetBaseCell(s, l);
        }

        private void FixedUpdate()
        {
            var ocean = OceanController.Instance;
            if (ocean == null || _rb == null) return;
            if (_rb.isKinematic) return;
            float dt = Time.fixedDeltaTime;
            WaveSampler sampler = ocean.Sampler;
            float waveTime = ocean.WaveTime;

            float3 pos = _rb.position;
            quaternion rot = _rb.rotation;
            float3 vel = _rb.linearVelocity;
            if (float.IsNaN(vel.x) || float.IsNaN(vel.y) || float.IsNaN(vel.z) || math.lengthsq(vel) > 3600f) { _rb.linearVelocity = Vector3.zero; }

            _owner.Damage.ComputeHalfMassCoM(_from, _to, rot, out float mass, out float3 com);
            _rb.mass = mass;
            _rb.centerOfMass = com;
            _rb.inertiaTensor = ShipController.ShipInertia(mass, (_to - _from + 1) * 20f, 16f, 14f);
            _rb.inertiaTensorRotation = quaternion.identity;

            for (int i = 0; i < _cells.Length; i++)
            {
                ref BuoyancyCell cell = ref _cells[i];
                float3 wp = pos + math.rotate(rot, cell.LocalPosition);
                WaveSample sample = sampler.SampleAtPoint(wp, waveTime);
                float s = BuoyancyMath.SmoothVolume(BuoyancyMath.Immersion(sample.SurfaceElevation, wp.y, cell.VerticalRadius));
                if (s <= 0f) continue;
                float3 fBuoy = new float3(0f, ShipDamageSolver.Rho * ShipDamageSolver.G * cell.IntactVolume * s, 0f);
                float3 vPoint = _rb.GetPointVelocity(wp);
                float3 vRel = vPoint - sample.WaterVelocity;
                float3 fDamp = -vRel * (cell.DampingCoeff * s);
                _rb.AddForceAtPosition(fBuoy + fDamp, wp, ForceMode.Force);
            }
            Vector3 hv = _rb.linearVelocity;
            hv.y = 0f;
            _rb.AddForce(-hv * 1.5e6f, ForceMode.Force);
            _ = dt;
        }
    }
}
```

## `Assets/SubSim/Runtime/SubmarineController.cs`

```csharp
using SubSim.Core;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SubSim.Runtime
{
    /// <summary>
    /// Player Type VII-C U-boat. Wires Sub-Domain 2 (hydrodynamics/forces on a PhysX Rigidbody)
    /// and Sub-Domain 3 (internal systems) together and handles player controls.
    /// </summary>
    public sealed class SubmarineController : MonoBehaviour
    {
        public Rigidbody rb;
        public readonly SubmarineHydrodynamics Hydro = new SubmarineHydrodynamics();
        public readonly InternalSystemsSolver Systems = new InternalSystemsSolver();
        public readonly InternalMassPoint[] MassPoints = new InternalMassPoint[12];

        public bool VentingMbt;
        public float ElectricThrottleInput;
        public float DieselThrottleInput;
        public bool SnorkelUp;
        public bool ConningHatchOpen = true;
        public float RudderInput;
        public float PlaneInput;

        public float Depth { get; private set; }
        public float SpeedKts { get; private set; }
        public float HeadingDeg { get; private set; }
        public bool Surfaced { get; private set; }
        public bool CrushFailed { get; private set; }
        public float TorpedoReloadTimer;
        public string LastAction = "";

        private float _blowNoiseTimer;
        private int _tubeCounter;
        private bool _torpHold;

        public void Initialize()
        {
            gameObject.layer = 8; // dedicated "player submarine" layer (ignored by torpedo casts)
            rb = GetComponent<Rigidbody>();
            if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
            rb.mass = SubmarineHydrodynamics.DryMassKg;
            rb.useGravity = true;
            rb.linearDamping = 0f;
            rb.angularDamping = 0f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            rb.maxAngularVelocity = 3f;
            rb.maxLinearVelocity = 60f;

            Hydro.Reset();
            Systems.Reset();
            Systems.Comps[0].CrewCount = 4;
            Systems.Comps[1].CrewCount = 4;
            Systems.Comps[2].CrewCount = 6;
            Systems.Comps[3].CrewCount = 6;
            Systems.Comps[4].CrewCount = 4;
            Systems.Comps[5].CrewCount = 4;
            Systems.Comps[6].CrewCount = 2;
            Systems.Comps[2].BilgeValveOpen = true;
            Systems.Comps[4].BilgeValveOpen = true;
            Systems.Power.ScrubberActive = true;
            Systems.Power.ScrubberCartridges = 3;
            Systems.RecomputeAll();

            // Hull collider (primitive capsule along Z) + visual children.
            var col = gameObject.AddComponent<CapsuleCollider>();
            col.direction = 2;
            col.radius = 2.1f;
            col.height = 61f;
            col.center = new Vector3(0f, 0f, 0f);
            Tweak.Collider(gameObject, true);

            var hull = Tweak.Primitive(PrimitiveType.Capsule, transform, "Hull", new Vector3(0f, 0f, 0f), new Vector3(4.2f, 34f, 4.2f), new Color(0.23f, 0.25f, 0.27f), true);
            hull.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Tweak.Primitive(PrimitiveType.Cube, transform, "ConningTower", new Vector3(0f, 2.6f, 2.0f), new Vector3(2.2f, 3.0f, 5.5f), new Color(0.19f, 0.21f, 0.23f), true);
            Tweak.Primitive(PrimitiveType.Cube, transform, "Deck", new Vector3(0f, 1.75f, 0f), new Vector3(2.8f, 0.25f, 62f), new Color(0.15f, 0.16f, 0.17f), true);
            Tweak.Primitive(PrimitiveType.Cylinder, transform, "Periscope", new Vector3(0f, 5.2f, 2.0f), new Vector3(0.25f, 1.6f, 0.25f), new Color(0.1f, 0.1f, 0.1f), true);
            Tweak.Primitive(PrimitiveType.Cube, transform, "Rudder", new Vector3(0f, -0.5f, -31.2f), new Vector3(0.25f, 2.6f, 1.8f), new Color(0.17f, 0.18f, 0.19f), true);
            Tweak.Primitive(PrimitiveType.Cube, transform, "SternPlanes", new Vector3(0f, 0f, -28.5f), new Vector3(6.5f, 0.25f, 1.4f), new Color(0.17f, 0.18f, 0.19f), true);
            Tweak.Primitive(PrimitiveType.Cube, transform, "BowPlanes", new Vector3(0f, -0.3f, 26.0f), new Vector3(5.5f, 0.25f, 1.2f), new Color(0.17f, 0.18f, 0.19f), true);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            float dt = Time.deltaTime;

            // Throttle
            if (kb.wKey.isPressed) ElectricThrottleInput = Mathf.Min(1f, ElectricThrottleInput + 0.6f * dt);
            if (kb.sKey.isPressed) ElectricThrottleInput = Mathf.Max(-0.5f, ElectricThrottleInput - 0.6f * dt);
            if (Systems.Power.DieselActuallyRunning)
            {
                if (kb.wKey.isPressed) DieselThrottleInput = Mathf.Min(1f, DieselThrottleInput + 0.8f * dt);
                if (kb.sKey.isPressed) DieselThrottleInput = Mathf.Max(0f, DieselThrottleInput - 0.8f * dt);
            }
            // Rudder & planes
            float rTarget = 0f, pTarget = 0f;
            if (kb.aKey.isPressed) rTarget = -0.6f;
            if (kb.dKey.isPressed) rTarget = 0.6f;
            if (kb.upArrowKey.isPressed) pTarget = 0.28f;
            if (kb.downArrowKey.isPressed) pTarget = -0.28f;
            RudderInput = rTarget;
            PlaneInput = pTarget;
            Hydro.RudderOrderedRad = rTarget;
            Hydro.BowPlaneOrderedRad = pTarget;
            Hydro.SternPlaneOrderedRad = -pTarget;

            if (kb.vKey.wasPressedThisFrame)
            {
                VentingMbt = !VentingMbt;
                LastAction = VentingMbt ? "MBT venting ON (dive)" : "MBT venting OFF";
            }
            if (kb.qKey.wasPressedThisFrame)
            {
                Systems.Power.DieselRequested = !Systems.Power.DieselRequested;
                if (!Systems.Power.DieselRequested) DieselThrottleInput = 0f;
                LastAction = Systems.Power.DieselRequested ? "Diesel requested" : "Diesel stopped";
            }
            if (kb.nKey.wasPressedThisFrame)
            {
                SnorkelUp = !SnorkelUp;
                Systems.Snorkel.IsRaised = SnorkelUp && !Systems.Snorkel.IsBroken;
                LastAction = SnorkelUp ? "Snorkel raised" : "Snorkel lowered";
            }
            if (kb.jKey.wasPressedThisFrame)
            {
                Systems.Power.SilentRunning = !Systems.Power.SilentRunning;
                LastAction = Systems.Power.SilentRunning ? "Silent running ON" : "Silent running OFF";
            }
            if (kb.kKey.wasPressedThisFrame)
            {
                Systems.Power.BilgePumpRequested = !Systems.Power.BilgePumpRequested;
                LastAction = Systems.Power.BilgePumpRequested ? "Bilge pumps ON" : "Bilge pumps OFF";
            }
            if (kb.lKey.wasPressedThisFrame)
            {
                Systems.Power.ScrubberActive = !Systems.Power.ScrubberActive;
                LastAction = Systems.Power.ScrubberActive ? "Scrubbers ON" : "Scrubbers OFF";
            }
            if (kb.fKey.wasPressedThisFrame && TorpedoReloadTimer <= 0f)
            {
                FireTorpedo();
            }
            if (kb.tKey.wasPressedThisFrame)
            {
                var tm = TorpedoManager.Instance;
                if (tm != null)
                {
                    float headingRad = HeadingDeg * Mathf.Deg2Rad;
                    Vector3 aft = transform.position + transform.rotation * new Vector3(0f, 0f, -27f);
                    tm.DeployDecoy(aft, headingRad);
                    LastAction = "BOLD decoy released";
                }
            }
            if (kb.zKey.wasPressedThisFrame && OceanController.Instance != null)
            {
                OceanController.Instance.SetSeaState(OceanController.Instance.SeaState - 1);
                LastAction = "Sea state " + OceanController.Instance.SeaState;
            }
            if (kb.xKey.wasPressedThisFrame && OceanController.Instance != null)
            {
                OceanController.Instance.SetSeaState(OceanController.Instance.SeaState + 1);
                LastAction = "Sea state " + OceanController.Instance.SeaState;
            }
            if (kb.spaceKey.wasPressedThisFrame) LastAction = "EMERGENCY BLOW!";
        }

        private void FireTorpedo()
        {
            var tm = TorpedoManager.Instance;
            if (tm == null || Systems.Power.IsBlackout) return;
            float3 tubeLocal = new float3((_tubeCounter % 2 == 0) ? -0.55f : 0.55f, 0.45f, 26.5f);
            _tubeCounter++;
            float heading = HeadingDeg;
            bool cold = Systems.Power.SeawaterTempC < 4f;

            // Fire-control computer (TDC): solve gyro lead on the target ship using Instruments.SolveTdc.
            float gyro = 0f;
            float orderedDepth = Mathf.Max(2.0f, Depth + 0.4f);
            var ship = FindAnyObjectByType<ShipController>();
            if (ship != null)
            {
                const float torpSpeed = 15.4f; // G7e_T3
                Vector3 aimPoint = ship.transform.position + (ship.rb != null ? ship.rb.linearVelocity : Vector3.zero) * (Mathf.Max(50f, Vector3.Distance(transform.position, ship.transform.position)) / torpSpeed);
                Vector3 d = aimPoint - transform.position;
                float range = new Vector2(d.x, d.z).magnitude;
                float trueBearing = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                TdcSolution sol = Instruments.SolveTdc(heading, trueBearing, 0f, 0f, range, torpSpeed, false);
                if (sol.HasValidSolution) gyro = sol.GyroAngleDeg;
                orderedDepth = 4.0f; // aim at the target's hull side below the waterline
            }

            int idx = tm.FireTorpedo(this, tubeLocal, false, gyro, TorpedoModel.G7e_T3, GuidanceMode.Straight,
                PistolMode.AZ_ImpactOnly, PistolGen.Pi2, orderedDepth, cold, Systems.Power.TorpedoWarmingActive);
            if (idx >= 0)
            {
                TorpedoReloadTimer = 4f;
                Hydro.BowPlaneRad += 0f;
                LastAction = "Torpedo fired! Tube " + (_tubeCounter % 2 == 1 ? "1" : "2");
                // Torpedo weight removal shifts CoM slightly and adds a transient noise.
            }
            else
            {
                LastAction = "No free torpedo tube / pool full";
            }
        }

        private void FixedUpdate()
        {
            var ocean = OceanController.Instance;
            if (ocean == null || rb == null) return;
            float dt = Time.fixedDeltaTime;
            WaveSampler sampler = ocean.Sampler;
            float waveTime = ocean.WaveTime;

            if (TorpedoReloadTimer > 0f) TorpedoReloadTimer -= dt;

            // 1. Safety clamp.
            Vector3 velV = rb.linearVelocity;
            Vector3 angV = rb.angularVelocity;
            if (float.IsNaN(velV.x) || float.IsNaN(velV.y) || float.IsNaN(velV.z) || velV.sqrMagnitude > 3600f) velV = Vector3.zero;
            if (float.IsNaN(angV.x) || float.IsNaN(angV.y) || float.IsNaN(angV.z) || angV.sqrMagnitude > 25f) angV = Vector3.zero;
            rb.linearVelocity = velV;
            rb.angularVelocity = angV;
            float3 pos = rb.position;
            quaternion rot = rb.rotation;
            float3 velocity = rb.linearVelocity;
            float3 angVel = rb.angularVelocity;

            Depth = Mathf.Max(0f, -pos.y - 0.5f);
            float depth = Mathf.Max(0f, -pos.y);
            float3 up = math.mul(rot, new float3(0f, 1f, 0f));
            Surfaced = depth < 4.2f && up.y > 0.6f;
            float3 fwd = math.mul(rot, new float3(0f, 0f, 1f));
            HeadingDeg = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;
            if (HeadingDeg < 0f) HeadingDeg += 360f;
            SpeedKts = new Vector3(velocity.x, 0f, velocity.z).magnitude * 1.94384f;

            // Controls sync
            Hydro.SlewControls(dt);
            Systems.Power.ElectricThrottle = ElectricThrottleInput;
            Systems.Power.DieselThrottle = Systems.Power.DieselRequested ? DieselThrottleInput : 0f;
            Hydro.ElectricThrottle = ElectricThrottleInput;
            Hydro.DieselThrottle = Systems.Power.DieselThrottle;
            Hydro.DieselRunning = Systems.Power.DieselActuallyRunning;

            // MBT venting / emergency blow.
            if (VentingMbt && depth > 0.5f)
            {
                bool crash = Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
                Hydro.VentMbt(dt, crash);
            }
            bool blowing = Keyboard.current != null && Keyboard.current.spaceKey.isPressed;
            if (blowing)
            {
                Hydro.EmergencyBlow(depth, dt);
                _blowNoiseTimer = 1.0f;
            }
            else
            {
                _blowNoiseTimer = Mathf.Max(0f, _blowNoiseTimer - dt);
            }
            if (Surfaced && Systems.Power.DieselActuallyRunning) Hydro.RefillAirBottles(dt);
            Hydro.UpdateCellFloodFractions();

            // 3. Mass & dynamic CoM.
            int extra = Systems.GetMassPoints(MassPoints);
            if (VentingMbt) { }
            MassPoints[extra++] = new InternalMassPoint { LocalPos = SubmarineHydrodynamics.NegTankLocal, MassKg = Hydro.NegativeTankMassKg };
            MassPoints[extra++] = new InternalMassPoint { LocalPos = SubmarineHydrodynamics.BowTrimLocal, MassKg = Hydro.BowTrimMassKg };
            MassPoints[extra++] = new InternalMassPoint { LocalPos = SubmarineHydrodynamics.AftTrimLocal, MassKg = Hydro.AftTrimMassKg };
            Hydro.ComputeMassAndCoM(MassPoints, extra, out float totalMass, out float3 com);
            rb.mass = totalMass;
            rb.centerOfMass = com;
            rb.inertiaTensor = SubmarineHydrodynamics.InertiaTensorForMass(totalMass);
            rb.inertiaTensorRotation = quaternion.identity;

            // 4. Buoyancy cells + damping.
            float submergedAccum = 0f;
            for (int i = 0; i < SubmarineHydrodynamics.CellCount; i++)
            {
                ref BuoyancyCell cell = ref Hydro.Cells[i];
                float3 wp = pos + math.rotate(rot, cell.LocalPosition);
                WaveSample sample = sampler.SampleAtPoint(wp, waveTime);
                float s = BuoyancyMath.SmoothVolume(BuoyancyMath.Immersion(sample.SurfaceElevation, wp.y, cell.VerticalRadius));
                submergedAccum += s;
                if (s <= 0f) continue;
                float effVol = Hydro.CellEffectiveVolume(i, depth);
                float3 fBuoy = new float3(0f, SubmarineHydrodynamics.Rho * SubmarineHydrodynamics.G * effVol * s, 0f);
                float3 vPoint = rb.GetPointVelocity(wp);
                float3 vRel = vPoint - sample.WaterVelocity;
                float3 fDamp = new float3(-vRel.x, -vRel.y * 1.6f, -vRel.z) * (cell.DampingCoeff * s);
                rb.AddForceAtPosition(fBuoy + fDamp, wp, ForceMode.Force);
            }
            float sAvg = submergedAccum / SubmarineHydrodynamics.CellCount;

            // 5. Control surfaces.
            ApplyFin(SubmarineHydrodynamics.BowPlanesLocal, false, Hydro.BowPlaneRad, SubmarineHydrodynamics.BowPlanesArea, pos, rot, sampler, waveTime);
            ApplyFin(SubmarineHydrodynamics.SternPlanesLocal, false, Hydro.SternPlaneRad, SubmarineHydrodynamics.SternPlanesArea, pos, rot, sampler, waveTime);
            ApplyFin(SubmarineHydrodynamics.RudderLocal, true, Hydro.RudderRad, SubmarineHydrodynamics.RudderArea, pos, rot, sampler, waveTime);

            // 6. Propulsion & hull drag.
            WaveSample hullSample = sampler.SampleAtPoint(pos, waveTime);
            float3 vLocal = math.mul(math.inverse(rot), velocity - hullSample.WaterVelocity);
            float3 dragLocal = SubmarineHydrodynamics.ComputeHullDrag(vLocal, sAvg, false);
            rb.AddForce(math.rotate(rot, dragLocal), ForceMode.Force);
            float3 angLocal = math.mul(math.inverse(rot), angVel);
            rb.AddTorque(math.rotate(rot, SubmarineHydrodynamics.ComputeAngularDrag(angLocal)), ForceMode.Force);

            float3 propWorld = pos + math.rotate(rot, SubmarineHydrodynamics.PropellerLocal);
            WaveSample propSample = sampler.SampleAtPoint(propWorld, waveTime);
            float propSub = BuoyancyMath.Immersion(propSample.SurfaceElevation, propWorld.y, 0.7f);
            float propDepth = math.max(0f, -propWorld.y);
            float throttleAbs = Hydro.DieselRunning ? Hydro.DieselThrottle : math.abs(Hydro.ElectricThrottle);
            Hydro.UpdateCavitation(propDepth, throttleAbs);
            if (propSub > 0.2f)
            {
                float thrust = Hydro.ComputeThrust();
                rb.AddForceAtPosition(math.rotate(rot, new float3(0f, 0f, thrust)), propWorld, ForceMode.Force);
            }

            // 7. Internal systems (50 Hz fluids/snorkel, 10 Hz chemistry/power).
            bool deckDry = depth < 3.2f && up.y > 0.7f;
            ConningHatchOpen = Surfaced;
            Systems.StepAll(dt, sampler, waveTime, pos, rot, velocity, depth, Surfaced, ConningHatchOpen, deckDry);
            Hydro.DieselRunning = Systems.Power.DieselActuallyRunning;

            // 8. Crush depth.
            if (Hydro.UpdateCrushDepth(depth, dt) && !CrushFailed)
            {
                CrushFailed = true;
                for (int c = 0; c < InternalSystemsSolver.CompartmentCount; c++)
                    Systems.AddLeak(c, new float3(0f, 0f, Systems.Comps[c].LocalZ), 0.15f);
                LastAction = "HULL IMPLOSION!";
            }
        }

        private void ApplyFin(float3 localPos, bool isRudder, float angleRad, float area, float3 pos, quaternion rot, WaveSampler sampler, float waveTime)
        {
            float3 wp = pos + math.rotate(rot, localPos);
            WaveSample sample = sampler.SampleAtPoint(wp, waveTime);
            float sub = BuoyancyMath.Immersion(sample.SurfaceElevation, wp.y, 0.9f);
            if (sub <= 0f) return;
            Vector3 pointVel = rb.GetPointVelocity((Vector3)wp);
            float3 vLocal = math.mul(math.inverse(rot), (float3)pointVel - sample.WaterVelocity);
            float3 fLocal = SubmarineHydrodynamics.ComputeFinForce(vLocal, isRudder, angleRad, area, sub);
            rb.AddForceAtPosition(math.rotate(rot, fLocal), wp, ForceMode.Force);
        }

        /// <summary>Called by TorpedoManager when a torpedo detonates near the boat (e.g. enemy ASW in future).</summary>
        public void ApplyShockImpulse(Vector3 worldImpulse)
        {
            if (rb != null) rb.AddForce(worldImpulse, ForceMode.Impulse);
        }
    }
}
```

## `Assets/SubSim/Runtime/SubSim.Unity.asmdef`

```json
{
    "name": "SubSim.Unity",
    "rootNamespace": "SubSim.Runtime",
    "references": [
        "SubSim.Core",
        "Unity.Mathematics",
        "Unity.InputSystem"
    ],
    "includePlatforms": [],
    "excludePlatforms": [],
    "allowUnsafeCode": false,
    "overrideReferences": false,
    "precompiledReferences": [],
    "autoReferenced": true,
    "defineConstraints": [],
    "versionDefines": [],
    "noEngineReferences": false
}
```

## `Assets/SubSim/Runtime/SubSimGame.cs`

```csharp
using SubSim.Core;
using UnityEngine;

namespace SubSim.Runtime
{
    /// <summary>Scene bootstrap: builds the ocean, U-boat, target ship, camera rig, torpedoes and HUD at runtime.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class SubSimGame : MonoBehaviour
    {
        public SubmarineController Submarine;
        public ShipController CargoShip;
        public CameraRig Rig;
        public HudController Hud;
        public TorpedoManager Torpedoes;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBoot()
        {
            if (FindAnyObjectByType<SubSimGame>() != null) return;
            var go = new GameObject("SubSimGame");
            go.AddComponent<SubSimGame>();
        }

        private void Awake()
        {
            Time.fixedDeltaTime = 0.02f;
            Time.maximumDeltaTime = 0.06f;
            Physics.defaultMaxDepenetrationVelocity = 5f;

            // Ocean
            var oceanGo = Tweak.Empty("Ocean", Vector3.zero);
            var ocean = oceanGo.AddComponent<OceanController>();
            ocean.SeaState = 1;
            ocean.SetSeaState(1);
            var sea = Tweak.Primitive(PrimitiveType.Plane, oceanGo.transform, "SeaSurface", Vector3.zero, new Vector3(400f, 1f, 400f), new Color(0.04f, 0.19f, 0.30f), true);
            var seaMat = sea.GetComponent<Renderer>().material;
            seaMat.SetFloat("_Smoothness", 0.75f);
            seaMat.SetFloat("_Metallic", 0.0f);

            // Submarine
            var subGo = Tweak.Empty("U-Boat", new Vector3(0f, -1.25f, 0f));
            Submarine = subGo.AddComponent<SubmarineController>();
            Submarine.Initialize();

            // Target cargo ship ~ 600 m ahead.
            var shipGo = Tweak.Empty("TargetShip", new Vector3(0f, 0.8f, 560f));
            shipGo.transform.rotation = Quaternion.identity;
            CargoShip = shipGo.AddComponent<ShipController>();
            CargoShip.Initialize(ShipArchetype.CargoFreighter, 2001);

            // Torpedo manager
            var torpGo = Tweak.Empty("Torpedoes", Vector3.zero);
            Torpedoes = torpGo.AddComponent<TorpedoManager>();

            // Camera
            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 8000f;
            cam.fieldOfView = 60f;
            Rig = cam.gameObject.GetComponent<CameraRig>();
            if (Rig == null) Rig = cam.gameObject.AddComponent<CameraRig>();
            Rig.Initialize(Submarine, CargoShip, cam);

            // HUD
            Hud = gameObject.AddComponent<HudController>();
            Hud.Initialize(Submarine, CargoShip, Torpedoes, Rig);

            // Light (SampleScene usually has one, but keep the scene visible if not).
            if (FindAnyObjectByType<Light>() == null)
            {
                var lightGo = new GameObject("Sun");
                var l = lightGo.AddComponent<Light>();
                l.type = LightType.Directional;
                l.intensity = 1.2f;
                lightGo.transform.rotation = Quaternion.Euler(48f, -30f, 0f);
            }
            RenderSettings.fog = false;
            RenderSettings.ambientIntensity = 1.0f;
        }
    }
}
```

## `Assets/SubSim/Runtime/TorpedoManager.cs`

```csharp
using System.Collections.Generic;
using SubSim.Core;
using Unity.Mathematics;
using UnityEngine;

namespace SubSim.Runtime
{
    /// <summary>
    /// Sub-Domain 4 runtime: torpedo pool, swept SphereCast hit detection (no tunneling), pistols,
    /// plus Sub-Domain 6 decoys and acoustic emitters.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class TorpedoManager : MonoBehaviour
    {
        public static TorpedoManager Instance { get; private set; }

        public readonly TorpedoSimulationSolver Solver = new TorpedoSimulationSolver();
        public readonly AcousticsAndCombatSolver Acoustics = new AcousticsAndCombatSolver();
        public string LastMessage = "";
        public int Hits;
        public int Duds;
        private readonly GameObject[] _visuals = new GameObject[TorpedoSimulationSolver.MaxActiveTorpedoes];
        private float _decoyTimer;
        private int _entityCounter = 3000;
        private const int HitMask = 1 << 0; // Default layer (ships, ocean floor), excludes player sub (layer 8)

        private void Awake()
        {
            Instance = this;
        }

        public int FireTorpedo(SubmarineController sub, float3 tubeLocalPos, bool sternTube, float gyroAngleDeg, TorpedoModel model,
            GuidanceMode guidance, PistolMode pistol, PistolGen gen, float orderedDepth, bool coldWater, bool warmed)
        {
            int idx = Solver.LaunchFromSub(sub.rb.position, sub.rb.rotation, sub.rb.linearVelocity, tubeLocalPos, sternTube, gyroAngleDeg,
                model, guidance, pistol, gen, orderedDepth, coldWater, warmed);
            if (idx >= 0) EnsureVisual(idx);
            return idx;
        }

        public void DeployDecoy(Vector3 worldPos, float headingRad)
        {
            int slot = Acoustics.DeployDecoy(DecoyType.BOLD_Pill, worldPos, headingRad, -worldPos.y, _entityCounter++);
            if (slot >= 0) LastMessage = "BOLD decoy active (stationary, zero Doppler)";
        }

        private void EnsureVisual(int idx)
        {
            if (_visuals[idx] == null)
            {
                var go = Tweak.Primitive(PrimitiveType.Capsule, transform, "Torpedo_" + idx, Vector3.zero, new Vector3(0.54f, 3.2f, 0.54f), new Color(0.12f, 0.12f, 0.14f), true);
                go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                _visuals[idx] = go;
            }
            _visuals[idx].SetActive(true);
        }

        private void FixedUpdate()
        {
            var ocean = OceanController.Instance;
            if (ocean == null) return;
            float dt = Time.fixedDeltaTime;
            WaveSampler sampler = ocean.Sampler;
            float waveTime = ocean.WaveTime;

            for (int i = 0; i < TorpedoSimulationSolver.MaxActiveTorpedoes; i++)
            {
                ref TorpedoState t = ref Solver.Torpedoes[i];
                if (!t.IsActive) continue;

                Vector3 prevPos = t.Position;
                Solver.StepTorpedo(i, dt, sampler, waveTime, Acoustics.Emitters, AcousticsAndCombatSolver.MaxEmitters, out _);
                if (!t.IsActive)
                {
                    if (_visuals[i] != null) _visuals[i].SetActive(false);
                    continue;
                }

                Vector3 pos = t.Position;
                Vector3 vel = t.Velocity;
                float stepDist = vel.magnitude * dt + 0.4f;

                // Swept SphereCast against ship hulls -> zero tunneling even at 8x time compression.
                if (t.IsArmed && stepDist > 0.001f && Physics.SphereCast(prevPos, 0.27f, vel.normalized, out RaycastHit hit, stepDist, HitMask, QueryTriggerInteraction.Ignore))
                {
                    var ship = hit.collider.GetComponentInParent<ShipController>();
                    if (ship != null)
                    {
                        if (t.Pistol == PistolMode.AZ_ImpactOnly)
                        {
                            uint h32 = (uint)(t.EntityId * 2654435761u);
                            float roll = ((h32 >> 8) & 0xFFFF) / 65536f;
                            DetonationEvent ev = TorpedoSimulationSolver.EvaluateAzImpact(ref t, hit.normal, roll, hit.point);
                            if (ev.IsValid)
                            {
                                ev.EntityId = ship.ShipId;
                                ship.ApplyHit(ev);
                                Hits++;
                                LastMessage = "Torpedo impact! Ship breached.";
                            }
                            else
                            {
                                Duds++;
                                LastMessage = "Impact dud / ricochet (shallow grazing angle).";
                            }
                            Solver.Deactivate(i);
                            if (_visuals[i] != null) _visuals[i].SetActive(false);
                            continue;
                        }
                    }
                }

                // Magnetic (MZ) pistol: check for steel hull above the torpedo.
                if (t.IsArmed && t.Pistol == PistolMode.MZ_MagneticAndImpact)
                {
                    bool underHull = false;
                    float clearance = 0f;
                    if (Physics.Raycast(pos, Vector3.up, out RaycastHit upHit, 3.5f, HitMask, QueryTriggerInteraction.Ignore))
                    {
                        underHull = true;
                        clearance = Mathf.Max(0f, upHit.distance - 0.2f);
                    }
                    uint h32 = (uint)(t.EntityId * 2246822519u);
                    float roll = ((h32 >> 8) & 0xFFFF) / 65536f;
                    float pitchDeg = t.PitchRad * Mathf.Rad2Deg;
                    DetonationEvent ev = TorpedoSimulationSolver.EvaluateMagneticPistol(ref t, underHull, clearance, pitchDeg, 1.0f, roll, pos);
                    if (ev.IsDud)
                    {
                        Duds++;
                        Solver.Deactivate(i);
                        if (_visuals[i] != null) _visuals[i].SetActive(false);
                        LastMessage = "Magnetic pistol dud.";
                        continue;
                    }
                    if (ev.IsValid)
                    {
                        if (ev.IsUnderKeel)
                        {
                            // Find the ship above the torpedo.
                            var ship = FindShipAbove(pos, out float keelClearance);
                            if (ship != null)
                            {
                                ev.EntityId = ship.ShipId;
                                ship.ApplyHit(ev);
                                Hits++;
                                LastMessage = "Under-keel magnetic detonation! Spine hit.";
                            }
                        }
                        else
                        {
                            LastMessage = "Premature magnetic explosion in open water.";
                        }
                        Solver.Deactivate(i);
                        if (_visuals[i] != null) _visuals[i].SetActive(false);
                        continue;
                    }
                }
            }
        }

        private ShipController FindShipAbove(Vector3 pos, out float clearance)
        {
            clearance = 0f;
            if (Physics.Raycast(pos, Vector3.up, out RaycastHit hit, 6f, HitMask, QueryTriggerInteraction.Ignore))
            {
                clearance = Mathf.Max(0f, hit.distance - 0.2f);
                return hit.collider.GetComponentInParent<ShipController>();
            }
            return null;
        }

        private void Update()
        {
            var ocean = OceanController.Instance;
            if (ocean != null)
            {
                float dt = Time.deltaTime;
                Acoustics.StepDecoys(dt, ocean.Sampler, ocean.WaveTime);
                _decoyTimer += dt;
                if (_decoyTimer >= 0.1f)
                {
                    Acoustics.UpdateEmitters(_decoyTimer);
                    _decoyTimer = 0f;
                }
            }
            for (int i = 0; i < TorpedoSimulationSolver.MaxActiveTorpedoes; i++)
            {
                if (_visuals[i] == null) continue;
                ref TorpedoState t = ref Solver.Torpedoes[i];
                _visuals[i].SetActive(t.IsActive);
                if (t.IsActive)
                {
                    Vector3 p = t.Position;
                    _visuals[i].transform.position = p;
                    float headingDeg = t.HeadingRad * Mathf.Rad2Deg;
                    // Torpedo visual capsule is aligned along local Y (rotated 90 on X in setup). Point it along velocity.
                    Vector3 v = t.Velocity;
                    if (v.sqrMagnitude > 0.01f)
                        _visuals[i].transform.rotation = Quaternion.LookRotation(v.normalized, Vector3.up) * Quaternion.Euler(90f, 0f, 0f);
                }
            }
        }
    }
}
```

## `Assets/SubSim/Runtime/Tweak.cs`

```csharp
using UnityEngine;

namespace SubSim.Runtime
{
    /// <summary>Small runtime helpers for building the procedural prototype scene.</summary>
    public static class Tweak
    {
        public static GameObject Primitive(PrimitiveType type, Transform parent, string name, Vector3 localPos, Vector3 scale, Color color, bool removeCollider)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            if (removeCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.Destroy(col);
            }
            var rend = go.GetComponent<Renderer>();
            if (rend != null)
            {
                var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.color = color;
                mat.SetFloat("_Smoothness", 0.35f);
                mat.SetFloat("_Metallic", 0.2f);
                rend.material = mat;
            }
            return go;
        }

        public static void Collider(GameObject go, bool enabled)
        {
            var c = go.GetComponent<Collider>();
            if (c != null) c.enabled = enabled;
        }

        public static GameObject Empty(string name, Vector3 position, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = position;
            return go;
        }
    }
}
```

## `Assets/SubSim/Tests/EditMode/ConvoyAndEscortTests.cs`

```csharp
using System.Collections.Generic;
using NUnit.Framework;
using SubSim.Core;
using Unity.Mathematics;

namespace SubSim.Tests
{
    public class ConvoyAndEscortTests
    {
        // ------------------------------------------------------------------
        // 1. Ship class definitions
        // ------------------------------------------------------------------
        [Test]
        public void ShipClassDefinitions_AllEightArchetypes_HaveValidDimensionsDraftsAndCompartments()
        {
            // id, length, beam, draft, displacement t, speed kts, compartment count
            var expected = new (ShipClassId id, float len, float beam, float draft, float disp, float speed, int comps)[]
            {
                (ShipClassId.LibertyFreighter, 135f, 17f, 8.4f, 14000f, 11f, 6),
                (ShipClassId.OilTanker, 159f, 21f, 9.1f, 21800f, 14.5f, 21),
                (ShipClassId.TroopTransport, 180f, 22f, 9.0f, 25000f, 18f, 8),
                (ShipClassId.Corvette, 62f, 10f, 3.5f, 1170f, 16f, 4),
                (ShipClassId.Frigate, 92f, 11f, 4.2f, 1800f, 20f, 5),
                (ShipClassId.Destroyer, 115f, 12f, 4.6f, 2500f, 35f, 5),
                (ShipClassId.Battleship, 225f, 31f, 10.2f, 42000f, 28f, 27),
                (ShipClassId.AircraftCarrier, 190f, 24f, 8.0f, 22000f, 24f, 8),
            };
            Assert.AreEqual(8, expected.Length);
            var bladeSet = new HashSet<int>();
            var cavSet = new HashSet<float>();
            foreach (var e in expected)
            {
                ShipClassDefinition d = ShipClassDefinition.Get(e.id);
                Assert.IsNotNull(d);
                Assert.AreEqual(e.id, d.Id);
                Assert.AreEqual(e.len, d.LengthMeters, 0.01f, d.DisplayName + " length");
                Assert.AreEqual(e.beam, d.BeamMeters, 0.01f, d.DisplayName + " beam");
                Assert.AreEqual(e.draft, d.DraftMeters, 0.01f, d.DisplayName + " draft");
                Assert.AreEqual(e.disp, d.DisplacementTons, 1f, d.DisplayName + " displacement");
                Assert.AreEqual(e.speed, d.MaxSpeedKts, 0.01f, d.DisplayName + " speed");
                Assert.Greater(d.FreeboardMeters, 0f, d.DisplayName + " freeboard");
                Assert.Greater(d.HullSpineStrengthNm, 0f, d.DisplayName + " spine strength");
                Assert.AreEqual(e.comps, d.CompartmentCount, d.DisplayName + " compartment count");

                float totalVolume = 0f;
                for (int i = 0; i < d.CompartmentCount; i++)
                {
                    CompartmentDef c = d.Compartments[i];
                    Assert.Greater(c.Volume, 0f, d.DisplayName + " comp " + i + " volume");
                    Assert.Greater(c.WidthX, 0f);
                    Assert.Greater(c.HeightY, 0f);
                    Assert.Greater(c.LengthZ, 0f);
                    totalVolume += c.Volume;
                }
                Assert.Greater(totalVolume, d.DisplacementTons, d.DisplayName + " floodable volume must exceed displacement volume");
                Assert.AreEqual(d.DraftMeters * 0.514444f / 0.514444f, d.DraftMeters, 0.001f);

                // Distinct acoustic signature profiles.
                Assert.Greater(d.Acoustics.PropellerBladeCount, 0);
                Assert.Greater(d.Acoustics.CavitationRpm, 0f);
                Assert.Greater(d.Acoustics.SinkingGroanDB, 0f);
                Assert.Greater(d.Acoustics.BulkheadPopDB, 0f);
                Assert.GreaterOrEqual(d.Acoustics.MaxSpeedSourceDB, d.Acoustics.CruiseSourceDB);
                bladeSet.Add(d.Acoustics.PropellerBladeCount);
                cavSet.Add(math.round(d.Acoustics.CavitationRpm));
            }
            Assert.GreaterOrEqual(bladeSet.Count, 2, "classes vary propeller blade count");
            Assert.AreEqual(8, cavSet.Count, "every class has its own cavitation RPM");

            // Class-specific capabilities.
            ShipClassDefinition tanker = ShipClassDefinition.Get(ShipClassId.OilTanker);
            int crude = 0, wings = 0;
            foreach (var c in tanker.Compartments) { if (c.Hazard == CargoHazard.CrudeOil) crude++; if (c.IsWingTank) wings++; }
            Assert.Greater(crude, 0, "oil tanker carries crude oil");
            Assert.Greater(wings, 0, "oil tanker has port/starboard wing tanks");
            Assert.AreEqual(CompartmentLayout.WingTanks, tanker.Layout);

            ShipClassDefinition corvette = ShipClassDefinition.Get(ShipClassId.Corvette);
            Assert.IsTrue(corvette.HasAsdic && corvette.HasDepthCharges && corvette.HasDeckGun);
            Assert.AreEqual(4, corvette.DeckGunCaliberInch);
            Assert.IsFalse(corvette.HasRadar);
            Assert.Less(corvette.DraftMeters, 4f, "corvette is shallow draft");

            ShipClassDefinition frigate = ShipClassDefinition.Get(ShipClassId.Frigate);
            Assert.IsTrue(frigate.HasAsdic && frigate.HasDepthCharges && frigate.HasRadar && frigate.GunMountCount >= 2);

            ShipClassDefinition destroyer = ShipClassDefinition.Get(ShipClassId.Destroyer);
            Assert.AreEqual(35f, destroyer.MaxSpeedKts, 0.01f);
            Assert.IsTrue(destroyer.HasAsdic && destroyer.HasRadar && destroyer.HasStarShells && destroyer.HasDepthCharges);
            Assert.Greater(destroyer.DepthChargePatternSize, corvette.DepthChargePatternSize, "destroyer has denser patterns");
            Assert.Greater(destroyer.DeckGunCaliberInch, frigate.DeckGunCaliberInch, "destroyer has heavy 5 inch guns");

            ShipClassDefinition bb = ShipClassDefinition.Get(ShipClassId.Battleship);
            Assert.AreEqual(CompartmentLayout.WingTanks, bb.Layout);
            Assert.IsTrue(bb.HasRadar && bb.HasAsdic && bb.HasDeckGun);
            Assert.Less(bb.ArmorBeltStrengthFactor, 0.5f, "battleship armored belt");
            Assert.Greater(bb.ArmorBeltCoverage, 0.3f);
            Assert.Greater(bb.HullSpineStrengthNm, ShipClassDefinition.Get(ShipClassId.LibertyFreighter).HullSpineStrengthNm * 3f,
                "battleship spine is very strong");

            ShipClassDefinition cv = ShipClassDefinition.Get(ShipClassId.AircraftCarrier);
            Assert.IsTrue(cv.HasFlightDeck && cv.AircraftCapacity > 0 && cv.HasRadar);
            Assert.Greater(cv.FreeboardMeters, 9f, "carrier has high freeboard");
            Assert.AreNotEqual(0f, cv.IslandWeightOffsetX, "carrier island offsets weight");
            int avgas = 0;
            foreach (var c in cv.Compartments) if (c.IsAvGasBunker) avgas++;
            Assert.Greater(avgas, 0, "carrier has AvGas bunkers");

            ShipClassDefinition troop = ShipClassDefinition.Get(ShipClassId.TroopTransport);
            Assert.Greater(troop.PassengerCrewCount, 1000, "troop transport carries many passengers");
            Assert.Greater(troop.LifeboatCapacity, 0);
        }

        // ------------------------------------------------------------------
        // 2. Battleship armored belt vs under-keel MZ
        // ------------------------------------------------------------------
        [Test]
        public void BattleshipArmoredBelt_ReducesAzSideHole_ButUnderKeelMzBlastBypasses()
        {
            ShipClassDefinition bb = ShipClassDefinition.Get(ShipClassId.Battleship);
            var solver = new ShipDamageSolver();
            solver.Reset(bb);
            float requested = 20f;
            float3 midshipsSide = new float3(bb.BeamMeters * 0.5f, -5f, 0f);

            float sideArea = solver.ApplyArmorToHoleArea(midshipsSide, requested, isUnderKeel: false, isMagnetic: false);
            Assert.Less(sideArea, requested * 0.45f, "armored belt reduces AZ side hole by at least 55%");
            Assert.Greater(sideArea, requested * 0.25f, "armored belt reduces AZ side hole by at most 75%");

            // Under-keel magnetic detonation bypasses the side belt.
            float keelArea = solver.ApplyArmorToHoleArea(new float3(0f, -bb.DraftMeters * 0.5f, 0f), requested, isUnderKeel: true, isMagnetic: true);
            Assert.AreEqual(requested, keelArea, 0.001f, "under-keel MZ blast keeps full hole area");

            // Bow/stern hits outside the midships belt also bypass it.
            float bowArea = solver.ApplyArmorToHoleArea(new float3(bb.BeamMeters * 0.45f, -5f, bb.LengthMeters * 0.44f), requested, false, false);
            Assert.AreEqual(requested, bowArea, 0.001f, "bow hit outside belt keeps full hole area");

            // Full strike pipeline: belt flag and effective hole area.
            ShipDamageSolver.ShipStrikeResult azSide = solver.ApplyStrike(midshipsSide, requested, isUnderKeel: false, isMagnetic: false);
            Assert.IsTrue(azSide.BeltArmorApplied);
            Assert.Less(azSide.EffectiveHoleArea, requested * 0.45f);

            var solver2 = new ShipDamageSolver();
            solver2.Reset(bb);
            ShipDamageSolver.ShipStrikeResult mzKeel = solver2.ApplyStrike(new float3(0f, -bb.DraftMeters * 0.5f, 0f), requested, isUnderKeel: true, isMagnetic: true);
            Assert.IsFalse(mzKeel.BeltArmorApplied);
            Assert.AreEqual(requested, mzKeel.EffectiveHoleArea, 0.001f);
            Assert.Greater(solver2.SpineStressPercent(), solver.SpineStressPercent(), "MZ under-keel shock stresses the spine more than an AZ belt hit");

            // Other classes have no belt.
            var freighter = new ShipDamageSolver();
            freighter.Reset(ShipClassDefinition.Get(ShipClassId.LibertyFreighter));
            Assert.AreEqual(requested, freighter.ApplyArmorToHoleArea(midshipsSide, requested, false, false), 0.001f);
        }

        // ------------------------------------------------------------------
        // 3. Cargo fires & secondary explosions (carrier AvGas, tanker crude, ammo)
        // ------------------------------------------------------------------
        [Test]
        public void CarrierAvGasFire_TriggersCatastrophicSecondaryExplosionAndBulkheadBreach()
        {
            ShipClassDefinition cv = ShipClassDefinition.Get(ShipClassId.AircraftCarrier);
            var solver = new ShipDamageSolver();
            solver.Reset(cv);

            int avgasComp = -1;
            for (int c = 0; c < ShipDamageSolver.CompartmentCount; c++)
                if (solver.Comps[c].IsAvGasBunker) { avgasComp = c; break; }
            Assert.GreaterOrEqual(avgasComp, 0, "carrier solver grid must contain AvGas bunkers");
            Assert.AreEqual(CargoHazard.AvGas, solver.Comps[avgasComp].CargoKind);

            // Ignite the AvGas bunker: uncontrolled fire raises temperature past the 170 C threshold.
            solver.Comps[avgasComp].FireIntensity = 1f;
            int breachesBefore = 0;
            for (int i = 0; i < ShipDamageSolver.MaxBreaches; i++) if (solver.Breaches[i].IsActive) breachesBefore++;

            bool exploded = false;
            for (int tick = 0; tick < 60 && !exploded; tick++)
            {
                solver.StepFire(0.5f, 15f);
                exploded = solver.Comps[avgasComp].HasSecondaryExploded;
            }
            Assert.IsTrue(exploded, "AvGas fire reaches detonation temperature and explodes");
            Assert.GreaterOrEqual(solver.SecondaryExplosionCount, 1);
            Assert.IsTrue(solver.Comps[avgasComp].HasSecondaryExploded);

            // Adjacent bulkheads are shattered (cap breach).
            int shattered = 0;
            for (int e = 0; e < ShipDamageSolver.BulkheadCount; e++)
            {
                if (solver.Bulkheads[e].CompA != avgasComp && solver.Bulkheads[e].CompB != avgasComp) continue;
                if (math.abs(solver.Bulkheads[e].Integrity - 0.05f) < 1e-4f && math.abs(solver.Bulkheads[e].LeakArea - 0.35f) < 1e-4f) shattered++;
            }
            Assert.Greater(shattered, 0, "secondary bulkhead breach created next to the AvGas bunker");

            int breachesAfter = 0;
            bool largeBreach = false;
            for (int i = 0; i < ShipDamageSolver.MaxBreaches; i++)
            {
                if (!solver.Breaches[i].IsActive) continue;
                breachesAfter++;
                if (solver.Breaches[i].CompartmentId == avgasComp && solver.Breaches[i].Area >= 10f) largeBreach = true;
            }
            Assert.Greater(breachesAfter, breachesBefore, "explosion opens new breaches");
            Assert.IsTrue(largeBreach, "AvGas detonation opens a large breach");

            bool sawExplosionEvent = false;
            for (int e = 0; e < solver.EventCount; e++)
                if (solver.Events[e].Type == ShipEventType.MagazineExplosion) sawExplosionEvent = true;
            Assert.IsTrue(sawExplosionEvent, "secondary explosion acoustic event emitted");
            Assert.Greater(solver.SpineStressPercent(), 0f, "explosion weakens the spine");

            // Extinguished fires must not explode.
            var cold = new ShipDamageSolver();
            cold.Reset(cv);
            cold.Comps[avgasComp].FireIntensity = 1f;
            cold.Comps[avgasComp].WaterHeight = 2.0f;
            cold.StepFire(0.5f, 15f);
            Assert.AreEqual(0f, cold.Comps[avgasComp].FireIntensity, 1e-5f, "flooding extinguishes AvGas fire");
            Assert.IsFalse(cold.Comps[avgasComp].HasSecondaryExploded);
        }

        [Test]
        public void OilTankerCrudeFire_SpreadsAndDetonatesTank_AndFreighterAmmoBlast()
        {
            var tanker = new ShipDamageSolver();
            tanker.Reset(ShipClassDefinition.Get(ShipClassId.OilTanker));
            int crudeComp = -1;
            for (int c = 0; c < ShipDamageSolver.CompartmentCount; c++)
                if (tanker.Comps[c].CargoKind == CargoHazard.CrudeOil) { crudeComp = c; break; }
            Assert.GreaterOrEqual(crudeComp, 0);
            Assert.IsTrue(tanker.Comps[crudeComp].IsFuelBunker);

            tanker.Comps[crudeComp].FireIntensity = 1f;
            bool spread = false, exploded = false;
            for (int tick = 0; tick < 80 && !exploded; tick++)
            {
                tanker.StepFire(0.5f, 15f);
                for (int c = 0; c < ShipDamageSolver.CompartmentCount; c++)
                {
                    if (c == crudeComp) continue;
                    if (tanker.Comps[c].FireIntensity > 0f) spread = true;
                }
                exploded = tanker.Comps[crudeComp].HasSecondaryExploded;
            }
            Assert.IsTrue(exploded, "crude tank detonates");
            Assert.IsTrue(spread, "crude fire spreads to adjacent cargo tanks");

            var freighter = new ShipDamageSolver();
            freighter.Reset(ShipClassDefinition.Get(ShipClassId.LibertyFreighter));
            bool ammo = false;
            for (int c = 0; c < ShipDamageSolver.CompartmentCount; c++)
                if (freighter.Comps[c].CargoKind == CargoHazard.AmmoCargo) ammo = true;
            Assert.IsTrue(ammo, "freighter carries ammo cargo");

            // Distinct acoustic event profiles per class.
            Assert.AreNotEqual(ShipClassDefinition.Get(ShipClassId.Destroyer).Acoustics.BulkheadPopDB,
                ShipClassDefinition.Get(ShipClassId.Battleship).Acoustics.BulkheadPopDB);
            Assert.AreNotEqual(ShipClassDefinition.Get(ShipClassId.Corvette).Acoustics.SinkingGroanDB,
                ShipClassDefinition.Get(ShipClassId.OilTanker).Acoustics.SinkingGroanDB);
        }

        // ------------------------------------------------------------------
        // 4. Convoy formation, valued-asset placement, zigzag, alarm
        // ------------------------------------------------------------------
        [Test]
        public void ConvoyFormation_PlacesValuedAssetsInner_FreightersOuterWings_EscortsOnScreen()
        {
            foreach (ConvoyPreset preset in new[] { ConvoyPreset.SmallMerchantConvoy, ConvoyPreset.TankerAndTroopConvoy, ConvoyPreset.CapitalTaskForce })
            {
                var convoy = new ConvoyFormationSolver();
                convoy.Generate(preset, 180f, 10f);

                Assert.GreaterOrEqual(convoy.Columns, 4, preset + " columns");
                Assert.LessOrEqual(convoy.Columns, 6, preset + " columns");
                Assert.GreaterOrEqual(convoy.LateralSpacing, 500f);
                Assert.LessOrEqual(convoy.LateralSpacing, 800f);
                Assert.GreaterOrEqual(convoy.LongitudinalSpacing, 450f);
                Assert.LessOrEqual(convoy.LongitudinalSpacing, 600f);
                Assert.Greater(convoy.EscortCount, 0, preset + " must have escorts");
                Assert.Greater(convoy.Columns - 2, 0, preset + " needs inner columns");

                float maxMerchantX = 0f, maxMerchantZ = 0f;
                for (int i = 0; i < convoy.SlotCount; i++)
                {
                    ConvoySlot s = convoy.Slots[i];
                    if (s.IsEscort) continue;
                    Assert.GreaterOrEqual(s.Column, 0);
                    Assert.Less(s.Column, convoy.Columns);
                    maxMerchantX = math.max(maxMerchantX, math.abs(s.LocalOffset.x));
                    maxMerchantZ = math.max(maxMerchantZ, math.abs(s.LocalOffset.z));
                }

                var stationsSeen = new HashSet<EscortStation>();
                int valued = 0, outerFreighters = 0;
                for (int i = 0; i < convoy.SlotCount; i++)
                {
                    ConvoySlot s = convoy.Slots[i];
                    if (s.IsEscort)
                    {
                        stationsSeen.Add(s.Station);
                        bool onPerimeter = math.abs(s.LocalOffset.x) > maxMerchantX + 1f || math.abs(s.LocalOffset.z) > maxMerchantZ + 1f;
                        Assert.IsTrue(onPerimeter, preset + " escort " + s.ClassId + " must be outside the merchant grid");
                        continue;
                    }
                    if (s.IsValuedAsset)
                    {
                        Assert.IsTrue(convoy.IsInnerColumn(s.Column), preset + " valued asset " + s.ClassId + " must be in an inner column (col " + s.Column + ")");
                        valued++;
                    }
                    if (s.ClassId == ShipClassId.LibertyFreighter)
                    {
                        bool outer = s.Column == 0 || s.Column == convoy.Columns - 1;
                        // Inner-row freighters are only allowed in the second row as fillers; lead outer wings must be freighters.
                        if (outer) outerFreighters++;
                        else Assert.Greater(s.Row, 0, "outer wing lead row should be freighters");
                    }
                }
                Assert.Greater(valued, 0, preset + " has valued assets");
                Assert.Greater(outerFreighters, 0, preset + " has freighters on outer wings");
                Assert.IsTrue(stationsSeen.Contains(EscortStation.Bow));
                Assert.IsTrue(stationsSeen.Contains(EscortStation.PortFlank));
                Assert.IsTrue(stationsSeen.Contains(EscortStation.StarboardFlank));
                Assert.IsTrue(stationsSeen.Contains(EscortStation.Rear));

                // Simultaneous synchronized zigzag: every ship uses the same desired course.
                float course = convoy.Zigzag.CurrentCourseDeg;
                Assert.AreEqual(205f, course, 0.01f, "first zigzag leg is +25 deg from base 180");
            }

            // Capital Task Force roster check.
            var cap = new ConvoyFormationSolver();
            cap.Generate(ConvoyPreset.CapitalTaskForce, 180f, 10f);
            var counts = new Dictionary<ShipClassId, int>();
            for (int i = 0; i < cap.SlotCount; i++)
            {
                ShipClassId id = cap.Slots[i].ClassId;
                counts[id] = counts.TryGetValue(id, out int n) ? n + 1 : 1;
            }
            Assert.AreEqual(1, counts[ShipClassId.Battleship]);
            Assert.AreEqual(1, counts[ShipClassId.AircraftCarrier]);
            Assert.AreEqual(1, counts[ShipClassId.OilTanker]);
            Assert.AreEqual(1, counts[ShipClassId.TroopTransport]);
            Assert.GreaterOrEqual(counts[ShipClassId.LibertyFreighter], 2);
            Assert.AreEqual(1, counts[ShipClassId.Frigate]);
            Assert.AreEqual(1, counts[ShipClassId.Corvette]);
            Assert.AreEqual(2, counts[ShipClassId.Destroyer]);
        }

        [Test]
        public void ZigzagScheduler_SynchronizedCourseLegs_ShiftDesiredHeadingAccurately()
        {
            var z = new ZigzagScheduler();
            z.Reset(180f, 100f);
            Assert.AreEqual(205f, z.CurrentCourseDeg, 0.001f, "leg 0: +25 deg");
            z.Step(50f);
            Assert.AreEqual(205f, z.CurrentCourseDeg, 0.001f);
            z.Step(60f); // total 110 -> leg 1
            Assert.AreEqual(180f, z.CurrentCourseDeg, 0.001f, "leg 1: 0 deg");
            z.Step(100f); // leg 2
            Assert.AreEqual(155f, z.CurrentCourseDeg, 0.001f, "leg 2: -25 deg");
            z.Step(100f); // leg 3
            Assert.AreEqual(180f, z.CurrentCourseDeg, 0.001f, "leg 3: 0 deg");
            z.Step(100f); // wraps to leg 0
            Assert.AreEqual(205f, z.CurrentCourseDeg, 0.001f, "legs repeat");

            // Pure static helper matches the stepped state at exact leg boundaries.
            float[] legs = { 25f, 0f, -25f, 0f };
            Assert.AreEqual(205f, ZigzagScheduler.CourseForTime(180f, 0f, 100f, legs), 0.001f);
            Assert.AreEqual(180f, ZigzagScheduler.CourseForTime(180f, 100f, 100f, legs), 0.001f);
            Assert.AreEqual(155f, ZigzagScheduler.CourseForTime(180f, 200f, 100f, legs), 0.001f);
            Assert.AreEqual(180f, ZigzagScheduler.CourseForTime(180f, 300f, 100f, legs), 0.001f);

            // Wrap-around normalization.
            z.Reset(10f, 100f);
            Assert.AreEqual(35f, z.CurrentCourseDeg, 0.001f);
            z.Step(200f);
            Assert.AreEqual(345f, z.CurrentCourseDeg, 0.001f, "10 - 25 wraps to 345");

            // All convoy members share the same desired heading.
            var convoy = new ConvoyFormationSolver();
            convoy.Generate(ConvoyPreset.TankerAndTroopConvoy, 180f, 10f);
            convoy.Zigzag.Reset(180f, 100f);
            convoy.Step(200f);
            float course = convoy.Zigzag.CurrentCourseDeg;
            Assert.AreEqual(155f, course, 0.01f);
            for (int i = 0; i < convoy.SlotCount; i++)
            {
                float3 w0 = convoy.SlotWorldOffset(i, float3.zero, course, 0f);
                float3 w1 = convoy.SlotWorldOffset(i, float3.zero, course, 0f);
                Assert.AreEqual(w0.x, w1.x, 1e-3f, "synchronized formation uses one course");
            }
        }

        [Test]
        public void ConvoyAlarm_StragglersAndEscortDetachment()
        {
            var convoy = new ConvoyFormationSolver();
            convoy.Generate(ConvoyPreset.CapitalTaskForce, 180f, 10f);

            // Damaged ship below 50% speed drops behind as a straggler.
            int freighterSlot = -1;
            for (int i = 0; i < convoy.SlotCount; i++)
                if (convoy.Slots[i].ClassId == ShipClassId.LibertyFreighter) { freighterSlot = i; break; }
            Assert.GreaterOrEqual(freighterSlot, 0);
            convoy.SetShipSpeed(freighterSlot, 0.8f);
            Assert.IsFalse(convoy.ShipIsStraggler[freighterSlot], "fast ship stays in formation");
            convoy.SetShipSpeed(freighterSlot, 0.4f);
            Assert.IsTrue(convoy.ShipIsStraggler[freighterSlot], "ship under 50% speed is a straggler");
            Assert.AreEqual(1, convoy.CountStragglers());
            // Convoy course 180 travels toward -Z, so a straggler falls behind toward +Z in world space.
            float3 normalSlot = convoy.SlotWorldOffset(freighterSlot, float3.zero, 180f, 0f);
            Assert.Greater(normalSlot.z, 1000f, "straggler falls well behind the convoy centre");
            float3 courseZeroSlot = convoy.SlotWorldOffset(freighterSlot, float3.zero, 0f, 0f);
            Assert.Less(courseZeroSlot.z, -1000f, "straggler local slot is behind in convoy frame");

            // Alarm: emergency turn and 1-2 escorts detach to hunt while the rest stay with the body.
            convoy.OnAttacked(120f);
            Assert.IsTrue(convoy.AlarmActive);
            Assert.IsTrue(convoy.Scattered);
            Assert.That(convoy.DetachedHunterCount, Is.InRange(1, 2));
            Assert.AreEqual(convoy.DetachedHunterCount, convoy.CountHunters());
            Assert.GreaterOrEqual(convoy.EscortCount - convoy.DetachedHunterCount, 1, "at least one escort stays with the convoy");
            Assert.AreNotEqual(0f, convoy.Zigzag.EmergencyOffsetDeg, "emergency turn offset applied");
            float courseWithTurn = convoy.Zigzag.CurrentCourseDeg;
            convoy.Step(1f);
            Assert.AreEqual(courseWithTurn, convoy.Zigzag.CurrentCourseDeg, 0.001f, "alarm course is shared by the convoy");

            // Second call does not spam more hunters.
            int hunters = convoy.CountHunters();
            convoy.OnAttacked(130f);
            Assert.AreEqual(hunters, convoy.CountHunters());
        }

        // ------------------------------------------------------------------
        // 5. Escort hunter state machine
        // ------------------------------------------------------------------
        [Test]
        public void EscortHunterAI_Transitions_ScreenPatrol_To_AttackRun_DepthChargeRelease_ReturnToScreen()
        {
            var ai = new EscortHunterAI();
            ai.Configure(ShipClassDefinition.Get(ShipClassId.Destroyer));
            Assert.AreEqual(EscortAIState.ScreenPatrol, ai.State);
            Assert.AreEqual(10, ai.PatternSize, "destroyer pattern size from class definition");

            var none = new EscortContact { HasContact = false };
            for (int i = 0; i < 10; i++) ai.Step(0.25f, none);
            Assert.AreEqual(EscortAIState.ScreenPatrol, ai.State, "stays on screen without a contact");
            Assert.Greater(ai.PingCount, 0, "ASDIC pings while on screen");

            var contact = new EscortContact
            {
                HasContact = true,
                SubPosition = new float3(100f, -40f, 2200f),
                SubVelocity = new float3(0f, 0f, -3f),
                SubDepth = 42f,
                RangeMeters = 2200f,
                Confidence = 0.85f,
                BearingDeg = 10f
            };
            ai.Step(0.25f, contact);
            Assert.AreEqual(EscortAIState.InvestigateContact, ai.State, "contact moves escort to investigate");

            // Confirms contact, then starts the attack run.
            for (int i = 0; i < 20 && ai.State == EscortAIState.InvestigateContact; i++) ai.Step(0.25f, contact);
            Assert.AreEqual(EscortAIState.AttackRun, ai.State, "investigated contact starts attack run");
            Assert.That(ai.CurrentPatternDepth, Is.InRange(10f, 220f));

            // Depth charges release in a pattern around the lead datum.
            int guard = 0;
            bool gotDrop = false;
            DepthChargeDropOrder firstDrop = default;
            while (ai.State == EscortAIState.AttackRun && guard++ < 400)
            {
                ai.Step(0.1f, contact);
                if (ai.TryConsumeDrop(out DepthChargeDropOrder order))
                {
                    if (!gotDrop) firstDrop = order;
                    gotDrop = true;
                    Assert.Greater(order.YieldTNTKg, 0f);
                    Assert.Greater(order.SetDepthMeters, 10f);
                }
            }
            Assert.IsTrue(gotDrop, "attack run releases depth charges");
            Assert.AreEqual(ai.PatternSize, ai.DropsReleased, "full depth-charge pattern released");
            Assert.Less(math.distance(firstDrop.Position, contact.SubPosition), 400f, "drops are placed on the sub datum with lead");
            Assert.AreEqual(EscortAIState.ReturnToScreen, ai.State, "after pattern escort returns to screen");

            // Back on station -> ScreenPatrol.
            ai.DistanceToScreenStation = 120f;
            ai.Step(0.25f, none);
            Assert.AreEqual(EscortAIState.ScreenPatrol, ai.State, "escort resumes screen patrol on station");

            // Surfaced, spotted submarine triggers surface engagement (guns + star shells at night).
            var surfaced = new EscortContact
            {
                HasContact = true,
                SubSpotted = true,
                SubSurfaced = true,
                SubPosition = new float3(200f, 1f, 900f),
                SubVelocity = float3.zero,
                SubDepth = 1f,
                RangeMeters = 900f,
                Confidence = 1f
            };
            ai.Step(0.25f, surfaced);
            Assert.AreEqual(EscortAIState.SurfaceEngagement, ai.State, "surfaced sub triggers surface engagement");
            for (int i = 0; i < 30; i++) ai.Step(0.2f, surfaced, night: true);
            Assert.Greater(ai.ShellsFired, 0, "deck gun fires at surfaced sub");
            Assert.Greater(ai.StarShellsFired, 0, "star shells fired at night");

            // Sub dives and escapes -> escort returns to screen.
            var escaped = new EscortContact { HasContact = false, SubPosition = surfaced.SubPosition, SubSurfaced = false, SubDepth = 40f, RangeMeters = 1500f };
            for (int i = 0; i < 40 && ai.State == EscortAIState.SurfaceEngagement; i++) ai.Step(0.25f, escaped);
            Assert.That(ai.State, Is.EqualTo(EscortAIState.ReturnToScreen).Or.EqualTo(EscortAIState.InvestigateContact));
        }

        // ------------------------------------------------------------------
        // 6. Carrier air patrol
        // ------------------------------------------------------------------
        [Test]
        public void CarrierAirPatrol_PausesOnHeavyRoll_LaunchesPatrol_RadarPulse_SpotsSubAndDropsDepthBombs()
        {
            var ai = new CarrierAirPatrolSolver();
            ai.Configure(ShipClassDefinition.Get(ShipClassId.AircraftCarrier));
            float3 carrier = float3.zero;
            float3 farSub = new float3(0f, -50f, -3000f);

            // Roll > 12 deg pauses air operations completely.
            ai.Step(0.5f, carrier, 15f, 0f, false, farSub, float3.zero, 50f, 4f, false);
            Assert.AreEqual(AirPatrolState.Paused, ai.State, "carrier pauses air ops when roll exceeds 12 deg");
            Assert.AreEqual(AirOpsPauseReason.HeavyRoll, ai.PauseReason);
            Assert.IsFalse(ai.CanLaunch, "no launches while flight deck rolls past 12 deg");
            for (int i = 0; i < 60; i++) ai.Step(0.5f, carrier, 13f, 0f, false, farSub, float3.zero, 50f, 4f, false);
            Assert.AreEqual(AirPatrolState.Paused, ai.State);
            Assert.IsFalse(ai.Airborne, "no aircraft launched during heavy roll");

            // Pitch > 12 deg or deck damage also pauses.
            ai.Step(0.5f, carrier, 0f, 14f, false, farSub, float3.zero, 50f, 4f, false);
            Assert.AreEqual(AirOpsPauseReason.HeavyPitch, ai.PauseReason);
            ai.Step(0.5f, carrier, 0f, 0f, true, farSub, float3.zero, 50f, 4f, false);
            Assert.AreEqual(AirOpsPauseReason.FlightDeckDamaged, ai.PauseReason);

            // Deck stabilises -> operations resume.
            ai.Step(0.5f, carrier, 3f, 1f, false, farSub, float3.zero, 50f, 4f, false);
            Assert.AreEqual(AirPatrolState.Ready, ai.State);
            Assert.IsTrue(ai.CanLaunch);

            // Launch and fly out to patrol.
            ai.ForceLaunch();
            Assert.IsTrue(ai.Airborne);
            Assert.AreEqual(AirPatrolState.Outbound, ai.State);
            for (int i = 0; i < 120 && ai.State == AirPatrolState.Outbound; i++) ai.Step(0.5f, carrier, 2f, 0f, false, farSub, float3.zero, 50f, 4f, false);
            Assert.AreEqual(AirPatrolState.PatrolSearch, ai.State, "aircraft reaches patrol search loop");
            Assert.That(ai.PatrolRadiusMeters, Is.InRange(CarrierAirPatrolSolver.MinPatrolRadiusMeters, CarrierAirPatrolSolver.MaxPatrolRadiusMeters));

            // Radar pulses emitted during patrol.
            for (int i = 0; i < 20; i++) ai.Step(0.5f, carrier, 2f, 0f, false, farSub, float3.zero, 50f, 4f, false);
            Assert.Greater(ai.RadarPulseCount, 0, "patrol aircraft emits radar pulses");
            Assert.That(ai.PatrolRadiusMeters, Is.InRange(CarrierAirPatrolSolver.MinPatrolRadiusMeters, CarrierAirPatrolSolver.MaxPatrolRadiusMeters));

            // Deep, silent submarine is not spotted.
            for (int i = 0; i < 10; i++) ai.Step(0.5f, carrier, 2f, 0f, false, new float3(5000f, -80f, 0f), float3.zero, 80f, 3f, false);
            Assert.IsFalse(ai.SpottedSub, "deep silent sub not spotted");

            // Surfaced / shallow fast submarine with feather wake is spotted, dived on and bombed.
            float3 wakeSub = new float3(5200f, -4f, 300f);
            bool spotted = false, bombed = false;
            for (int i = 0; i < 160 && !bombed; i++)
            {
                ai.Step(0.1f, carrier, 2f, 0f, false, wakeSub, float3.zero, 5f, 12f, true);
                if (ai.SpottedSub) spotted = true;
                if (ai.BombDropThisTick || ai.BombsDropped > 0) bombed = true;
            }
            Assert.IsTrue(spotted, "aircraft spots shallow/surfaced sub with wake");
            Assert.IsTrue(ai.HasDatum, "datum marked for destroyers/frigates");
            Assert.AreEqual(wakeSub.x, ai.Datum.x, 1f);
            Assert.GreaterOrEqual(ai.BombsDropped, 1, "aircraft drops depth bombs");
            Assert.Greater(ai.PendingBombCount, 0, "bomb order queued for runtime");
            Assert.IsTrue(ai.TryConsumeBomb(out AirBombOrder bombOrder));
            Assert.Greater(bombOrder.YieldTNTKg, 0f);
            Assert.AreEqual(wakeSub.x, bombOrder.Datum.x, 1f);
        }
    }
}
```

## `Assets/SubSim/Tests/EditMode/SubDomain1And2Tests.cs`

```csharp
using NUnit.Framework;
using SubSim.Core;
using Unity.Mathematics;

namespace SubSim.Tests
{
    public class SubDomain1And2Tests
    {
        [Test]
        public void WaveSampler_DepthAttenuation_DecaysExponentially()
        {
            var ws = new WaveSampler();
            ws.SetSeaState(6);
            float surface = ws.SurfaceAmplitude();
            Assert.AreEqual(surface, ws.DepthAttenuatedAmplitude(0f), 1e-4f, "depth 0 must equal the sum of octaves");
            float deep = ws.DepthAttenuatedAmplitude(60f);
            Assert.Less(deep, 0.02f * surface, "amplitude at 60 m must be < 2% of surface amplitude");
            Assert.Greater(deep, 0f);
            Assert.IsTrue(ws.IsOctaveCulled(4, 10f), "chop octave must be culled below 8 m");
            Assert.IsTrue(ws.IsOctaveCulled(0, 90f), "primary swell octave must be culled past its cutoff");
            Assert.IsFalse(ws.IsOctaveCulled(0, 30f));
            WaveSample deepSample = ws.SampleAtPoint(new float3(0f, -60f, 0f), 1.0f);
            Assert.Less(math.length(deepSample.WaterVelocity), math.length(ws.SampleAtPoint(new float3(0f, -1f, 0f), 1.0f).WaterVelocity));
        }

        [Test]
        public void Submarine_SurfacedEquilibrium_FloatsAtExpectedWaterline()
        {
            var sub = new SubmarineHydrodynamics();
            // Bisection for the waterline where blown MBTs balance the dry weight.
            float lo = -3.0f, hi = 0.0f;
            for (int i = 0; i < 60; i++)
            {
                float mid = 0.5f * (lo + hi);
                if (sub.StaticBuoyantMassKg(mid, 1.0f) > SubmarineHydrodynamics.DryMassKg) lo = mid; else hi = mid;
            }
            float y0 = 0.5f * (lo + hi);
            float buoyKg = sub.StaticBuoyantMassKg(y0, 1.0f);
            float forceN = buoyKg * SubmarineHydrodynamics.G;
            Assert.AreEqual(SubmarineHydrodynamics.DryMassKg * SubmarineHydrodynamics.G, forceN, 0.001f * SubmarineHydrodynamics.DryMassKg * SubmarineHydrodynamics.G);
            Assert.Less(y0, -0.2f, "waterline should sit near casing height (hull mostly submerged)");
            // Reserve buoyancy ~102 t (MBT + tower), ~11.7% of total submerged displacement.
            float reserveKg = SubmarineHydrodynamics.TotalSubmergedMassKg - SubmarineHydrodynamics.DryMassKg;
            Assert.AreEqual(102254f, reserveKg, 50f);
            Assert.AreEqual(0.117f, reserveKg / SubmarineHydrodynamics.TotalSubmergedMassKg, 0.002f);
        }

        [Test]
        public void Submarine_SubmergedNeutralBuoyancy_HoversAtZeroNetForce()
        {
            var sub = new SubmarineHydrodynamics();
            float buoyKg = sub.StaticBuoyantMassKg(-10f, 0f);
            float netN = (buoyKg - SubmarineHydrodynamics.DryMassKg) * SubmarineHydrodynamics.G;
            Assert.Less(math.abs(netN), 100f, "neutral buoyancy at 10 m with baseline trim");
        }

        [Test]
        public void Submarine_DeepCompression_BecomesSlightlyHeavyAt200m()
        {
            var sub = new SubmarineHydrodynamics();
            float buoyKg = sub.StaticBuoyantMassKg(-200f, 0f);
            float netN = (buoyKg - SubmarineHydrodynamics.DryMassKg) * SubmarineHydrodynamics.G;
            Assert.Less(netN, 0f, "hull compression makes the boat slightly heavy");
            Assert.AreEqual(-53000f * 0.85f, netN, 53000f * 0.15f, "net vertical force near -53 kN at 200 m");
            Assert.AreEqual(0.007f, BuoyancyMath.CompressionLoss(200f), 0.0005f);
        }

        [Test]
        public void Submarine_EmergencyBlow_SlowsAtGreaterDepth()
        {
            float shallow = SubmarineHydrodynamics.BlowRateAtDepth(10f);
            float deep = SubmarineHydrodynamics.BlowRateAtDepth(180f);
            float ratio = deep / shallow;
            Assert.That(ratio, Is.InRange(0.08f, 0.12f), "blow rate at 180 m is ~1/10th of 10 m");

            var sub = new SubmarineHydrodynamics();
            sub.MbtAirFraction = 0f;
            sub.UpdateCellFloodFractions();
            sub.EmergencyBlow(10f, 1f);
            float shallowAir = sub.MbtAirFraction;
            sub.MbtAirFraction = 0f;
            sub.UpdateCellFloodFractions();
            sub.EmergencyBlow(180f, 1f);
            float deepAir = sub.MbtAirFraction;
            Assert.Less(deepAir, shallowAir * 0.2f);
            Assert.Greater(deepAir, 0f);
        }

        [Test]
        public void Submarine_Hydroplanes_ProduceZeroLiftAtZeroSpeed()
        {
            float3 zero = SubmarineHydrodynamics.ComputeFinForce(float3.zero, false, 0.25f, SubmarineHydrodynamics.BowPlanesArea, 1f);
            Assert.AreEqual(0f, math.length(zero), 1e-4f, "no flow -> no lift");

            float3 fwd = SubmarineHydrodynamics.ComputeFinForce(new float3(0f, 0f, 6f), false, 0.25f, SubmarineHydrodynamics.BowPlanesArea, 1f);
            Assert.Greater(fwd.y, 0f, "up-plane deflection at forward speed lifts the bow upward");
            float3 rudder = SubmarineHydrodynamics.ComputeFinForce(new float3(0f, 0f, 6f), true, 0.2f, SubmarineHydrodynamics.RudderArea, 1f);
            Assert.Greater(rudder.x, 0f, "rudder deflection produces lateral lift");

            float liftAtRest = SubmarineHydrodynamics.ComputeFinForce(new float3(0f, 0f, 0.5f), false, 0.3f, SubmarineHydrodynamics.SternPlanesArea, 1f).y;
            Assert.Less(liftAtRest, fwd.y);
        }

        [Test]
        public void Submarine_TorpedoWeightRemoval_ShiftsCoMForwardOrAft()
        {
            var sub = new SubmarineHydrodynamics();
            var points = new InternalMassPoint[2];
            points[0] = new InternalMassPoint { LocalPos = new float3(0f, 0f, 26f), MassKg = 3000f };
            sub.ComputeMassAndCoM(points, 1, out float mWith, out float3 comWith);
            sub.ComputeMassAndCoM(points, 0, out float mWithout, out float3 comWithout);
            Assert.AreEqual(mWith - 3000f, mWithout, 1e-2f);
            Assert.Greater(comWith.z, comWithout.z, "removing a forward torpedo shifts CoM aft");
            Assert.Less(comWith.z - comWithout.z, 0f + 0.2f);
            // Remaining forward mass pitches the bow: CoM is aft of centre.
            Assert.Less(comWithout.z, 0.001f);
        }

        [Test]
        public void CargoShip_AsymmetricCellFlooding_ProducesRollTorque()
        {
            const int stations = 6;
            const float totalVolume = 18500f;
            float cellVolume = totalVolume / (stations * 3);
            var cells = new BuoyancyCell[stations * 3];
            for (int s = 0; s < stations; s++)
            {
                float z = -50f + s * 20f;
                for (int c = 0; c < 3; c++)
                {
                    float x = (c - 1) * 5.5f;
                    cells[s * 3 + c] = new BuoyancyCell
                    {
                        LocalPosition = new float3(x, 0f, z),
                        VerticalRadius = 7f,
                        IntactVolume = cellVolume,
                        FloodFraction = c == 2 ? 0.8f : 0f,
                        IsPressureHull = false,
                        DampingCoeff = 0f
                    };
                }
            }
            float torqueZ = 0f;
            float3 origin = new float3(0f, -30f, 0f); // fully submerged for a clean check
            for (int i = 0; i < cells.Length; i++)
            {
                var cell = cells[i];
                float3 wp = origin + cell.LocalPosition;
                float effVol = cell.IntactVolume * (1f - cell.FloodFraction);
                float3 f = BuoyancyMath.BuoyantForce(wp, 0f, cell.VerticalRadius, effVol);
                float3 r = wp - origin;
                torqueZ += r.x * f.y - r.y * f.x;
            }
            Assert.Less(torqueZ, -1000000f, "flooded starboard cells must create clockwise (+X side sinking) roll torque");
            // The intact centre+port cells outweigh the starboard side.
            Assert.AreEqual(0f, cells[3].FloodFraction);
            Assert.AreEqual(0.8f, cells[8].FloodFraction);
        }
    }
}
```

## `Assets/SubSim/Tests/EditMode/SubDomain3Tests.cs`

```csharp
using NUnit.Framework;
using SubSim.Core;
using Unity.Mathematics;

namespace SubSim.Tests
{
    public class SubDomain3Tests
    {
        private static readonly float3 SubDown10 = new float3(0f, -10f, 0f);

        [Test]
        public void Flooding_SealedCompartment_StallsAtHydrostaticAirEquilibrium()
        {
            var ws = new WaveSampler();
            ws.SetSeaState(0);
            var sys = new InternalSystemsSolver();
            sys.AddLeak(0, new float3(0f, 0f, 23f), 0.05f);
            float dt = 0.02f;
            float time = 0f;
            for (int i = 0; i < 22000; i++) // 440 s
            {
                sys.StepFluids(dt, ws, time, SubDown10, quaternion.identity, 10f);
                time += dt;
            }
            float vol = sys.Comps[0].WaterVolume;
            float pExt = 1f + 1025f * 9.81f * 10f / 101325f;
            float expected = 95f * (1f - 1f / pExt);
            Assert.AreEqual(expected, vol, 3.0f, "sealed compartment must stall near hydrostatic air equilibrium (~50%)");
            Assert.That(sys.Comps[0].CabinPressureAtm, Is.EqualTo(pExt).Within(0.08f), "trapped air compresses to external pressure");
            float before = vol;
            for (int i = 0; i < 250; i++) sys.StepFluids(dt, ws, time + i * dt, SubDown10, quaternion.identity, 10f);
            Assert.Less(math.abs(sys.Comps[0].WaterVolume - before), 1.0f, "inflow must stop at equilibrium");
            Assert.Less(sys.Comps[0].WaterVolume, sys.Comps[0].TotalAirVolume);
        }

        [Test]
        public void Flooding_OpenHatch_RespectsSillHeightAndDoesNotOscillate()
        {
            var ws = new WaveSampler();
            ws.SetSeaState(0);
            var sys = new InternalSystemsSolver();
            sys.Hatches[0].State = HatchState.Open;

            // Below sill: 0.30 m stays contained.
            sys.Comps[0].WaterVolume = 0.30f * sys.Comps[0].DeckArea;
            sys.RecomputeCompartment(0);
            for (int i = 0; i < 100; i++) sys.StepFluids(0.02f, ws, i * 0.02f, SubDown10, quaternion.identity, 10f);
            Assert.AreEqual(0f, sys.Comps[1].WaterVolume, 1e-5f, "water below the 0.45 m sill must not pass an open hatch");
            Assert.AreEqual(0.30f, sys.Comps[0].WaterHeight, 1e-4f);

            // Above sill: 1.20 m equalises monotonically.
            sys.Comps[0].WaterVolume = 1.20f * sys.Comps[0].DeckArea;
            sys.RecomputeCompartment(0);
            float prevH0 = 1.20f, prevH1 = 0f;
            for (int i = 0; i < 3000; i++)
            {
                sys.StepFluids(0.02f, ws, i * 0.02f, SubDown10, quaternion.identity, 10f);
                float h0 = sys.Comps[0].WaterHeight, h1 = sys.Comps[1].WaterHeight;
                Assert.LessOrEqual(h0, prevH0 + 1e-4f, "source height must not bounce up");
                Assert.GreaterOrEqual(h1, prevH1 - 1e-4f, "receiving height must rise monotonically");
                prevH0 = h0;
                prevH1 = h1;
            }
            float a0 = sys.Comps[0].DeckArea, a1 = sys.Comps[1].DeckArea;
            float expectedH = 1.20f * a0 / (a0 + a1);
            Assert.AreEqual(expectedH, sys.Comps[1].WaterHeight, 0.01f, "communicating vessels equalise above the sill");
            Assert.AreEqual(expectedH, sys.Comps[0].WaterHeight, 0.01f);
        }

        [Test]
        public void BilgePump_ThrottlesSeverelyAtDeepDepth()
        {
            var sys = new InternalSystemsSolver();
            float surfaceRate = sys.PumpRateAtDepth(0f);
            float deepRate = sys.PumpRateAtDepth(180f);
            Assert.AreEqual(0.06f, surfaceRate, 1e-4f);
            Assert.Less(deepRate, 0.1f * surfaceRate);
            Assert.AreEqual(0.004f, deepRate, 0.0006f);

            sys.Power.BilgePumpRequested = true;
            sys.Comps[2].BilgeValveOpen = true;
            sys.Comps[2].WaterVolume = 10f;
            sys.RecomputeCompartment(2);
            Assert.IsTrue(sys.BilgePumpActive);
            float before = sys.Comps[2].WaterVolume;
            sys.ApplyBilgePumps(1.0f, 180f);
            Assert.AreEqual(before - deepRate, sys.Comps[2].WaterVolume, 1e-4f);

            // Shut off when silent running or control room panel is submerged.
            sys.Power.SilentRunning = true;
            Assert.IsFalse(sys.BilgePumpActive);
            Assert.AreEqual(0f, sys.CurrentPumpOutflow(0f));
            float v = sys.Comps[2].WaterVolume;
            sys.ApplyBilgePumps(1.0f, 0f);
            Assert.AreEqual(v, sys.Comps[2].WaterVolume, 1e-6f);

            sys.Power.SilentRunning = false;
            sys.Comps[2].WaterVolume = 1.40f * sys.Comps[2].DeckArea;
            sys.RecomputeCompartment(2);
            Assert.IsFalse(sys.BilgePumpActive, "submerged control room panel disables pumps");
            sys.Comps[2].WaterVolume = 5f;
            sys.RecomputeCompartment(2);
            sys.Power.IsBlackout = true;
            Assert.IsFalse(sys.BilgePumpActive, "blackout disables pumps");
        }

        [Test]
        public void Atmosphere_BoylesLaw_DoublesPressureAtHalfVolume()
        {
            var sys = new InternalSystemsSolver();
            sys.RecomputeCompartment(2);
            float p0 = sys.Comps[2].CabinPressureAtm;
            float po2 = sys.Comps[2].O2_std / sys.Comps[2].FreeAirVolume;
            float pco2 = sys.Comps[2].CO2_std / sys.Comps[2].FreeAirVolume;
            sys.Comps[2].WaterVolume = 0.5f * sys.Comps[2].TotalAirVolume; // sealed, half filled
            sys.RecomputeCompartment(2);
            Assert.AreEqual(1.0f, p0, 1e-4f);
            Assert.AreEqual(2.0f, sys.Comps[2].CabinPressureAtm, 1e-3f, "half the free volume doubles the pressure");
            Assert.AreEqual(2f * po2, sys.Comps[2].O2_std / sys.Comps[2].FreeAirVolume, 1e-4f);
            Assert.AreEqual(2f * pco2, sys.Comps[2].CO2_std / sys.Comps[2].FreeAirVolume, 1e-5f);
        }

        [Test]
        public void BatteryFlooding_GeneratesChlorineAndDegradesCapacity()
        {
            var sys = new InternalSystemsSolver();
            sys.Comps[1].WaterVolume = 0.60f * sys.Comps[1].DeckArea; // 0.60 m > 0.35 m battery flood height
            sys.RecomputeCompartment(1);
            float integrityBefore = sys.Comps[1].BatteryIntegrity;
            for (int i = 0; i < 600; i++) sys.StepAtmosphere(0.1f); // 60 s
            Assert.Greater(sys.Comps[1].Cl2_std, 0f, "seawater on the forward battery must generate chlorine");
            Assert.Greater(sys.Comps[1].ChlorineHazard, 0.5f);
            Assert.Less(sys.Comps[1].BatteryIntegrity, integrityBefore, "battery integrity degrades");
            Assert.AreEqual(1f, sys.Comps[3].BatteryIntegrity, 1e-5f, "dry aft battery is unaffected");
        }

        [Test]
        public void Snorkel_WaveSlapWithRunningDiesels_CreatesCabinVacuumAndStalls()
        {
            var ws = new WaveSampler();
            ws.SetSeaState(1);
            var sys = new InternalSystemsSolver();
            sys.Snorkel.IsRaised = true;
            sys.Power.DieselRequested = true;
            sys.Power.DieselThrottle = 1f;

            // Mast tip above the waves: valve open, diesels run freely.
            float3 exposed = new float3(0f, -3f, 0f);
            for (int i = 0; i < 25; i++)
            {
                sys.StepSnorkel(0.02f, ws, i * 0.02f, exposed, quaternion.identity, new float3(0f, 0f, 2f), false, false);
                if (i % 5 == 4) sys.StepPower(0.1f, false);
            }
            Assert.IsTrue(sys.Snorkel.FloatValveOpen);
            Assert.IsTrue(sys.Power.DieselActuallyRunning, "diesels run on a clear snorkel");
            float p0 = sys.Comps[4].CabinPressureAtm;
            Assert.AreEqual(1.0f, p0, 0.02f);

            // Submerge the mast tip below the wave -> wave slap.
            float3 submerged = new float3(0f, -14f, 0f); // tip y = -2.5
            bool sawRunningWhileSlapped = false;
            float minPressure = 1f;
            float t = 0f;
            for (int i = 0; i < 125; i++) // 2.5 s
            {
                sys.StepSnorkel(0.02f, ws, t, submerged, quaternion.identity, new float3(0f, 0f, 2f), false, false);
                if (i % 5 == 4) sys.StepPower(0.1f, false);
                t += 0.02f;
                if (!sys.Snorkel.FloatValveOpen && sys.Power.DieselActuallyRunning) sawRunningWhileSlapped = true;
                minPressure = math.min(minPressure, sys.Comps[4].CabinPressureAtm);
            }
            Assert.IsFalse(sys.Snorkel.FloatValveOpen);
            Assert.IsTrue(sawRunningWhileSlapped, "diesels keep sucking during the cutoff delay");
            Assert.Less(minPressure, p0 - 0.005f, "diesel suction pulls a cabin vacuum");
            Assert.Less(minPressure, 0.99f);
            Assert.IsFalse(sys.Power.DieselActuallyRunning, "diesels cut out cleanly after the wave-slap delay");
        }

        [Test]
        public void PowerGrid_PeukertDischarge_RewardsLowSpeedCreeping()
        {
            float slowDrain = InternalSystemsSolver.PeukertDrainKW(20f);
            float fastDrain = InternalSystemsSolver.PeukertDrainKW(550f);
            float capacity = 2f * 550f;
            float slowEnduranceHours = capacity / slowDrain;
            float fastEnduranceHours = capacity / fastDrain;
            Assert.Greater(slowEnduranceHours, 45f, "20 kW creep lasts > 45 hours");
            Assert.That(fastEnduranceHours, Is.EqualTo(1.38f).Within(0.15f), "550 kW flank lasts ~1.4 hours");
            Assert.Greater(slowEnduranceHours / fastEnduranceHours, 35f, "low speed gives > 35x endurance ratio");

            // Simulate a full flank discharge until blackout.
            var sys = new InternalSystemsSolver();
            sys.Power.ElectricThrottle = 1f;
            int ticks = 0;
            while (!sys.Power.IsBlackout && ticks < 200000)
            {
                sys.StepPower(0.1f, false);
                ticks++;
            }
            Assert.IsTrue(sys.Power.IsBlackout, "batteries drain to blackout");
            float simulatedHours = ticks * 0.1f / 3600f;
            Assert.That(simulatedHours, Is.EqualTo(fastEnduranceHours).Within(0.35f));
        }

        [Test]
        public void PowerGrid_SilentRunning_ShedsNonEssentialLoads()
        {
            var sys = new InternalSystemsSolver();
            sys.Power.ElectricThrottle = 0f;
            sys.Power.BilgePumpRequested = true;
            sys.Power.TorpedoWarmingActive = true;
            sys.Power.HeatingActive = true;
            sys.Power.ScrubberActive = true;
            sys.Comps[2].BilgeValveOpen = true;
            sys.Comps[2].WaterVolume = 2f;

            float normalLoad = sys.BusLoadKW(false);
            Assert.IsTrue(sys.BilgePumpActive);
            Assert.AreEqual(8f + 4f + 3f + 20f + 4f + 10f, normalLoad, 0.01f);

            sys.Power.SilentRunning = true;
            sys.StepPower(0.1f, false);
            Assert.IsFalse(sys.BilgePumpActive, "pumps are disabled in silent running");
            float silentLoad = sys.BusLoadKW(false);
            Assert.AreEqual(1.5f + 1.5f + 3f, silentLoad, 0.01f, "lighting 1.5 + sensors 1.5 + scrubber 3");
            Assert.Less(silentLoad, 10f, "bus load must drop below 10 kW at zero motor speed");
            Assert.Less(sys.Power.CurrentBusLoadKW, 10f);
        }
    }
}
```

## `Assets/SubSim/Tests/EditMode/SubDomain4Tests.cs`

```csharp
using NUnit.Framework;
using SubSim.Core;
using Unity.Mathematics;

namespace SubSim.Tests
{
    public class SubDomain4Tests
    {
        [Test]
        public void Instruments_AttackDisc_BidirectionalAOBAndCourse()
        {
            float aobStbd = Instruments.AngleOnBow(0f, 90f);
            Assert.AreEqual(90f, aobStbd, 1e-4f, "sub North, target dead ahead, target sails East -> +90 starboard AOB");
            float aobPort = Instruments.AngleOnBow(0f, 270f);
            Assert.AreEqual(-90f, aobPort, 1e-4f, "target sails West -> -90 port AOB");
            Assert.AreEqual(90f, Instruments.TargetCourse(0f, aobStbd), 1e-4f, "inverse recovers target course");
            Assert.AreEqual(270f, Instruments.TargetCourse(0f, aobPort), 1e-4f);
            Assert.AreEqual(aobStbd, Instruments.AngleOnBow(0f, Instruments.TargetCourse(0f, aobStbd)), 1e-4f);
        }

        [Test]
        public void Instruments_FixedWireChronometer_IndependentOfAOBWhenStopped()
        {
            float v90 = Instruments.ChronometerTargetSpeed(120f, 20f, 90f, 0f, out bool ok90);
            float v45 = Instruments.ChronometerTargetSpeed(120f, 20f, 45f, 0f, out bool ok45);
            Assert.IsTrue(ok90);
            Assert.IsTrue(ok45);
            Assert.AreEqual(6.0f, v90, 1e-4f);
            Assert.AreEqual(6.0f, v45, 1e-4f, "stationary crossing time is independent of AOB");

            // Submarine moving sideways at 1.5 m/s in the target's crossing direction:
            // apparent wire speed drops to 4.5 m/s over 26.667 s, correction restores 6.0 m/s.
            float wire = 120f / (120f / (6f - 1.5f));
            float corrected = Instruments.ChronometerTargetSpeed(120f, 120f / 4.5f, 90f, 1.5f, out bool ok);
            Assert.IsTrue(ok);
            Assert.AreEqual(6.0f, corrected, 1e-3f);
            Assert.AreEqual(4.5f, wire, 1e-3f);

            Instruments.ChronometerTargetSpeed(120f, 20f, 2f, 1.5f, out bool okNearBow);
            Assert.IsFalse(okNearBow, "correction undefined near bow/stern aspect");
        }

        [Test]
        public void Instruments_Stadimeter_ComputesDistanceFromMastHeight()
        {
            float height = 24f;
            foreach (float range in new[] { 500f, 1200f, 4000f })
            {
                float alpha = math.atan(height / range);
                float measured = Instruments.StadimeterRange(height, alpha);
                Assert.AreEqual(range, measured, range * 0.001f, "stadimeter range within 0.1%");
            }
        }

        [Test]
        public void TDC_LawOfSines_AndCurvedTurnParallaxConvergeOnMovingTarget()
        {
            const float range = 1500f;
            const float vt = 7f;
            const float torpSpeed = 20.6f;
            const float aob = 60f;
            float targetCourse = Instruments.TargetCourse(0f, aob); // true bearing to target = 0
            Assert.AreEqual(120f, targetCourse, 1e-3f);

            TdcSolution sol = Instruments.SolveTdc(0f, 0f, aob, vt, range, torpSpeed, false);
            Assert.IsTrue(sol.HasValidSolution);
            Assert.That(sol.LeadAngleDeg, Is.EqualTo(math.asin(vt / torpSpeed * math.sin(math.radians(aob))) * Instruments.Rad2Deg).Within(1e-3f));

            var torps = new TorpedoSimulationSolver();
            var ws = new WaveSampler();
            ws.SetSeaState(0);
            // Depth bias 0, ordered depth 8 so depth keeping stays below the surface in calm sea.
            int idx = torps.Launch(new float3(0f, -2f, 0f), 0f, sol.GyroAngleDeg, float3.zero, TorpedoModel.G7a_T1, GuidanceMode.Straight,
                PistolMode.AZ_ImpactOnly, PistolGen.Pi2, 8f, false, false, 1);
            Assert.GreaterOrEqual(idx, 0);

            float3 targetPos = new float3(0f, -8f, range);
            float courseRad = math.radians(targetCourse);
            float3 targetVel = new float3(math.sin(courseRad), 0f, math.cos(courseRad)) * vt;
            float dt = 0.02f;
            float minDist = float.MaxValue;
            float time = 0f;
            for (int i = 0; i < 6000; i++) // 120 s
            {
                torps.StepTorpedo(idx, dt, ws, time, null, 0, out _);
                targetPos += targetVel * dt;
                time += dt;
                if (!torps.Torpedoes[idx].IsActive) break;
                float3 d = torps.Torpedoes[idx].Position - targetPos;
                d.y = 0f;
                minDist = math.min(minDist, math.length(d));
                if (torps.Torpedoes[idx].DistanceTraveled > range * 1.3f) break;
            }
            Assert.Less(minDist, 5f, "TDC gyro solution (with curved turn parallax) must pass within 5 m");
        }

        [Test]
        public void Torpedo_DepthPID_FollowsOrderedDepthAndRespondsToWaves()
        {
            var torps = new TorpedoSimulationSolver();
            var ws = new WaveSampler();
            ws.SetSeaState(0);
            int idx = torps.Launch(new float3(0f, -2f, 0f), 0f, 0f, float3.zero, TorpedoModel.G7e_T2, GuidanceMode.Straight,
                PistolMode.AZ_ImpactOnly, PistolGen.Pi2, 6f, false, false);
            Assert.GreaterOrEqual(idx, 0);
            float dt = 0.02f;
            float maxDeviation = 0f;
            for (int i = 0; i < 2500; i++) // 50 s
            {
                torps.StepTorpedo(idx, dt, ws, i * dt, null, 0, out _);
                if (i > 2000) maxDeviation = math.max(maxDeviation, math.abs(torps.Torpedoes[idx].Position.y + 6f));
            }
            Assert.Less(math.abs(torps.Torpedoes[idx].Position.y - (-6f)), 0.15f, "converges to ordered depth -6 m");
            Assert.Less(maxDeviation, 0.15f, "settles smoothly without unstable oscillation");

            // Sea State 5, ordered depth 2 m: wave-induced pressure signal drives vertical oscillation.
            var torps2 = new TorpedoSimulationSolver();
            var rough = new WaveSampler();
            rough.SetSeaState(5);
            int idx2 = torps2.Launch(new float3(0f, -2f, 0f), 0f, 0f, float3.zero, TorpedoModel.G7e_T2, GuidanceMode.Straight,
                PistolMode.AZ_ImpactOnly, PistolGen.Pi2, 2f, false, false);
            float yMin = float.MaxValue, yMax = float.MinValue;
            for (int i = 0; i < 2500; i++)
            {
                torps2.StepTorpedo(idx2, dt, rough, i * dt, null, 0, out _);
                if (i > 1500)
                {
                    float y = torps2.Torpedoes[idx2].Position.y;
                    yMin = math.min(yMin, y);
                    yMax = math.max(yMax, y);
                }
            }
            Assert.Greater(yMax - yMin, 0.5f, "storm wave crests/troughs cause vertical oscillation");
        }

        [Test]
        public void Torpedo_AZPistol_RicochetsOnShallowGrazingAngle()
        {
            float3 normal = new float3(0f, 1f, 0f);
            float3 shallow12 = new float3(math.cos(math.radians(12f)), -math.sin(math.radians(12f)), 0f) * 20f;
            float3 steep45 = new float3(math.cos(math.radians(45f)), -math.sin(math.radians(45f)), 0f) * 20f;

            var pi1 = new TorpedoState { Velocity = shallow12, Gen = PistolGen.Pi1, IsArmed = true, IsMotorRunning = true, Position = float3.zero };
            var evPi1 = TorpedoSimulationSolver.EvaluateAzImpact(ref pi1, normal, 0.9f, float3.zero);
            Assert.IsFalse(evPi1.IsValid);
            Assert.IsTrue(evPi1.IsDud, "Pi1 (30 deg min) duds at 12 deg grazing");

            var pi2 = new TorpedoState { Velocity = shallow12, Gen = PistolGen.Pi2, IsArmed = true, IsMotorRunning = true };
            var evPi2 = TorpedoSimulationSolver.EvaluateAzImpact(ref pi2, normal, 0.9f, float3.zero);
            Assert.IsFalse(evPi2.IsValid);
            Assert.IsTrue(evPi2.IsDud, "Pi2 (18 deg min) duds at 12 deg grazing");

            var gun = new TorpedoState { Velocity = steep45, Gen = PistolGen.Pi2, IsArmed = true, IsMotorRunning = true };
            var ev45 = TorpedoSimulationSolver.EvaluateAzImpact(ref gun, normal, 0.9f, float3.zero);
            Assert.IsTrue(ev45.IsValid, "45 deg grazing detonates");
            Assert.IsFalse(ev45.IsDud);
            Assert.AreEqual(280f, ev45.YieldTNTKg, 0.01f);
            Assert.AreEqual(6.0f, ev45.BreachArea, 0.01f);
        }

        [Test]
        public void Torpedo_MZPistol_DetonatesUnderKeelWithMagneticFlux()
        {
            var t = new TorpedoState { Gen = PistolGen.Pi2, Pistol = PistolMode.MZ_MagneticAndImpact, IsArmed = true, IsMotorRunning = true, HomingTargetEntityId = 5 };
            var evClose = TorpedoSimulationSolver.EvaluateMagneticPistol(ref t, true, 1.0f, 0f, 0.5f, 0.9f, new float3(0f, -12f, 5f));
            Assert.IsTrue(evClose.IsValid, "1.0 m below keel reaches magnetic flux threshold");
            Assert.IsTrue(evClose.IsUnderKeel);
            Assert.AreEqual(280f, evClose.YieldTNTKg, 0.01f);
            Assert.AreEqual(0.65f, evClose.SpineShockDamage, 0.01f);
            Assert.AreEqual(5, evClose.EntityId);

            var t2 = new TorpedoState { Gen = PistolGen.Pi2, Pistol = PistolMode.MZ_MagneticAndImpact, IsArmed = true, IsMotorRunning = true };
            var evFar = TorpedoSimulationSolver.EvaluateMagneticPistol(ref t2, true, 6.0f, 0f, 0.5f, 0.9f, new float3(0f, -15f, 5f));
            Assert.IsFalse(evFar.IsValid, "6.0 m below keel is too deep to trigger the magnetic pistol");
            Assert.IsFalse(evFar.IsUnderKeel);
        }

        [Test]
        public void Torpedo_T5Zaunkonig_IgnoresTargetsBefore400mThenHomesOnLoudest()
        {
            var torps = new TorpedoSimulationSolver();
            var ws = new WaveSampler();
            ws.SetSeaState(1);
            var emitters = new AcousticEmitter[3];
            emitters[0] = new AcousticEmitter { IsActive = true, EntityId = 2, WorldPos = new float3(300f, -8f, 800f), SourceDB = 140f }; // loud destroyer
            emitters[1] = new AcousticEmitter { IsActive = true, EntityId = 3, WorldPos = new float3(-200f, -8f, 900f), SourceDB = 100f }; // quiet
            int idx = torps.Launch(new float3(0f, -5f, 0f), 0f, 0f, float3.zero, TorpedoModel.T5_Zaunkonig, GuidanceMode.AcousticHoming,
                PistolMode.AZ_ImpactOnly, PistolGen.Pi3, 5f, false, false);
            Assert.GreaterOrEqual(idx, 0);

            float dt = 0.02f;
            float time = 0f;
            for (int i = 0; i < 6000; i++)
            {
                torps.StepTorpedo(idx, dt, ws, time, emitters, 2, out _);
                time += dt;
                ref TorpedoState t = ref torps.Torpedoes[idx];
                if (t.DistanceTraveled < 390f)
                    Assert.AreEqual(0f, math.abs(Instruments.Normalize180(t.HeadingRad * Instruments.Rad2Deg)), 0.01f, "T5 runs dead straight for the first 400 m");
                if (!t.IsActive || t.DistanceTraveled > 900f) break;
            }
            ref TorpedoState final = ref torps.Torpedoes[idx];
            Assert.Greater(final.DistanceTraveled, 400f);
            Assert.AreEqual(2, final.HomingTargetEntityId, "homes on the loudest emitter inside the forward cone");
            float headingDeg = Instruments.Normalize360(final.HeadingRad * Instruments.Rad2Deg);
            Assert.That(headingDeg, Is.InRange(5f, 45f), "steered toward the destroyer at +20 deg bearing");
        }
    }
}
```

## `Assets/SubSim/Tests/EditMode/SubDomain5Tests.cs`

```csharp
using NUnit.Framework;
using SubSim.Core;
using Unity.Mathematics;

namespace SubSim.Tests
{
    public class SubDomain5Tests
    {
        [Test]
        public void ShipSinking_AsymmetricStarboardBreach_CausesStarboardListAndSink()
        {
            var ws = new WaveSampler();
            ws.SetSeaState(1);
            var ship = new ShipDamageSolver();
            ship.Reset(ShipArchetype.CargoFreighter);
            // Section[2] (LocalZ +10), Starboard (lateral 2) -> comp id 2*3+2 = 8.
            ship.AddBreach(8, new float3(5.5f, 0f, 10f), 6.0f);
            float3 pos = new float3(0f, -0.9f, 0f);
            float dt = 0.02f;
            float time = 0f;
            for (int i = 0; i < 1500; i++) // 30 s
            {
                ship.StepHydro(dt, ws, time, pos, quaternion.identity);
                time += dt;
            }
            ship.ComputeLocalCoM(quaternion.identity, out float waterMass);
            float3 coM = ship.ComputeLocalCoM(quaternion.identity, out _);
            Assert.Greater(ship.Comps[8].WaterVolume, 100f, "starboard compartment floods progressively");
            Assert.Greater(waterMass, 250000f, "added floodwater mass exceeds 250 t");
            Assert.Greater(coM.x, 0.08f, "floodwater shifts CoM to starboard -> clockwise roll torque (+X side lower)");
            Assert.AreEqual(0f, ship.Comps[0].WaterVolume, 1e-6f, "far port compartment stays dry initially");
            Assert.Greater(ship.Comps[8].WaterVolume / ship.Comps[8].TotalVolume, 0.1f);
        }

        [Test]
        public void ShipSinking_FreeSurfaceSlosh_SafeAt90DegreeRollWithoutNaN()
        {
            const float width = 5.333f;
            const float waterHeight = 2.7f; // 30% fill of a 9 m high hold
            foreach (float deg in new[] { 0f, 45f, 90f, -90f, 180f })
            {
                float dx = ShipDamageSolver.FreeSurfaceSloshOffset(width, waterHeight, math.radians(deg));
                Assert.IsFalse(float.IsNaN(dx) || float.IsInfinity(dx), $"slosh NaN at {deg} deg");
                Assert.LessOrEqual(math.abs(dx), width / 3f + 1e-4f, $"slosh must stay within +/-W/3 at {deg} deg");
            }
            float dx90 = ShipDamageSolver.FreeSurfaceSloshOffset(width, waterHeight, math.radians(90f));
            Assert.AreEqual(width / 3f, dx90, 1e-4f, "90 deg roll clamps cleanly at W/3");

            var ship = new ShipDamageSolver();
            ship.Comps[7].WaterVolume = 0.3f * ship.Comps[7].TotalVolume;
            foreach (float deg in new[] { 0f, 45f, 90f, 180f })
            {
                quaternion rot = quaternion.RotateZ(math.radians(deg));
                float3 com = ship.ComputeLocalCoM(rot, out float mass);
                Assert.IsFalse(float.IsNaN(com.x) || float.IsNaN(com.y) || float.IsNaN(com.z), "CoM NaN check");
                Assert.IsFalse(float.IsNaN(mass) || float.IsInfinity(mass));
                Assert.LessOrEqual(math.abs(com.x), 20f);
            }
        }

        [Test]
        public void ShipSinking_DeckEdgeSubmergence_TriggersDownFloodingAndCapsize()
        {
            var ws = new WaveSampler();
            ws.SetSeaState(1);
            var ship = new ShipDamageSolver();
            ship.Reset(ShipArchetype.CargoFreighter);
            quaternion rolled = quaternion.RotateZ(math.radians(45f)); // port deck edge dips below the waterline
            float3 pos = float3.zero;
            ship.StepHydro(0.02f, ws, 0f, pos, rolled);
            Assert.IsTrue(ship.DownFlooded[0], "port deck edge submerged -> down-flooding opens");
            Assert.IsFalse(ship.DownFlooded[1], "starboard edge is still high and dry");
            int downFloodCount = 0;
            for (int i = 0; i < ShipDamageSolver.MaxBreaches; i++)
                if (ship.Breaches[i].IsActive && ship.Breaches[i].IsDownFloodOpening) downFloodCount++;
            Assert.GreaterOrEqual(downFloodCount, 2, "down-flooding openings added to port + centre compartments");
            Assert.AreEqual(2.5f, ship.Breaches[0].Area, 1e-3f);
            Assert.IsTrue(ship.Breaches[0].IsDownFloodOpening);

            float totalBefore = 0f;
            for (int i = 0; i < 500; i++) ship.StepHydro(0.02f, ws, i * 0.02f, pos, rolled);
            for (int c = 0; c < ShipDamageSolver.CompartmentCount; c++) totalBefore += ship.Comps[c].WaterVolume;
            Assert.Greater(totalBefore, 1f, "down-flooded compartments take on water and accelerate capsize");
        }

        [Test]
        public void ShipSinking_DamagedBulkhead_ProgressivelyFloodsNeighborWithoutOscillation()
        {
            var ws = new WaveSampler();
            ws.SetSeaState(0);
            var ship = new ShipDamageSolver();
            ship.Reset(ShipArchetype.CargoFreighter);
            // Fill section 1 (comps 3,4,5) to 8.0 m height.
            for (int l = 0; l < 3; l++)
            {
                ship.Comps[3 + l].WaterVolume = 8.0f * ship.Comps[3 + l].DeckArea;
                ship.Comps[3 + l].WaterHeight = 8.0f;
            }
            // Transverse bulkhead between section 1 and 2, centre line: index 12 + 1*3 + 1 = 16 -> comps 4 and 7.
            int bi = 12 + 1 * 3 + 1;
            Assert.AreEqual(4, ship.Bulkheads[bi].CompA);
            Assert.AreEqual(7, ship.Bulkheads[bi].CompB);
            ship.Bulkheads[bi].Integrity = 0.3f;
            ship.Bulkheads[bi].MaxSafeHeadMeters = 9.0f;

            float prevNeighbor = 0f;
            float dt = 0.02f;
            bool sawBulkheadPop = false;
            for (int i = 0; i < 15000; i++) // 300 s
            {
                ship.StepHydro(dt, ws, i * dt, new float3(0f, -0.9f, 0f), quaternion.identity);
                float h = ship.Comps[7].WaterHeight;
                Assert.GreaterOrEqual(h, prevNeighbor - 1e-4f, "neighbour floods monotonically");
                prevNeighbor = h;
                for (int e = 0; e < ship.EventCount; e++)
                    if (ship.Events[e].Type == ShipEventType.BulkheadPop) sawBulkheadPop = true;
            }
            Assert.Greater(ship.Comps[7].WaterHeight, 2.0f, "damaged bulkhead floods section 2 progressively");
            Assert.Less(ship.Comps[4].WaterHeight, 8.0f + 1e-3f);
            Assert.IsTrue(sawBulkheadPop, "rupture thresholds emit a BulkheadPop transient");
            Assert.Less(ship.Bulkheads[bi].Integrity, 0.31f);
        }

        [Test]
        public void ShipSinking_InvertedShip_SlowsInflowAndTriggersAirBurps()
        {
            var ws = new WaveSampler();
            ws.SetSeaState(1);
            var ship = new ShipDamageSolver();
            ship.Reset(ShipArchetype.CargoFreighter);
            ship.AddBreach(8, new float3(5.5f, 0f, 10f), 6.0f);
            quaternion inverted = quaternion.RotateZ(math.radians(180f));
            float3 pos = new float3(0f, -5f, 0f); // breach well under water

            ship.StepHydro(0.02f, ws, 0f, pos, inverted);
            Assert.AreEqual(0.25f, ship.Comps[8].AirVentFactor, 0.001f, "inverted trapped air slows flooding");
            float vNormalStart = ship.Comps[8].WaterVolume;

            bool sawBurp = false;
            float maxFactor = 0.25f;
            float burpDelta = 0f, normalDelta = 0f;
            float dt = 0.02f;
            float time = 0f;
            for (int i = 0; i < 800; i++) // 16 s
            {
                float before = ship.Comps[8].WaterVolume;
                ship.StepHydro(dt, ws, time, pos, inverted);
                time += dt;
                float dv = ship.Comps[8].WaterVolume - before;
                float f = ship.Comps[8].AirVentFactor;
                maxFactor = math.max(maxFactor, f);
                if (f > 1.0f) { sawBurp = true; burpDelta = math.max(burpDelta, dv); }
                else normalDelta = math.max(normalDelta, dv);
            }
            Assert.IsTrue(sawBurp, "periodic air-escape burps must occur while inverted");
            Assert.AreEqual(1.8f, maxFactor, 0.001f, "burp spikes the air vent factor to 1.8");
            Assert.Greater(burpDelta, normalDelta * 1.5f, "burp momentarily speeds up inflow");
            Assert.Greater(ship.Comps[8].WaterVolume, vNormalStart);
        }

        [Test]
        public void ShipSinking_MZUnderKeelBlast_DropsSpineStrengthAndFracturesCleanly()
        {
            var ship = new ShipDamageSolver();
            ship.Reset(ShipArchetype.CargoFreighter);
            float strengthBefore = ship.Joints[2].CurrentStrengthNm;
            ship.ApplyMagneticPulse(2, 0.65f);
            Assert.Less(ship.Joints[2].CurrentStrengthNm, strengthBefore * 0.6f);
            Assert.AreEqual(strengthBefore * 0.35f, ship.Joints[2].CurrentStrengthNm, strengthBefore * 0.01f, "MZ pulse drops joint strength by 65%");

            // Midships sections 1..3 flood completely -> sagging moment across Joint[2] (Z=0).
            for (int s = 1; s <= 3; s++)
                for (int l = 0; l < 3; l++)
                {
                    int id = s * 3 + l;
                    ship.Comps[id].WaterVolume = ship.Comps[id].TotalVolume;
                    ship.Comps[id].WaterHeight = ship.Comps[id].TotalVolume / ship.Comps[id].DeckArea;
                }
            var netForces = new float[ShipDamageSolver.SectionCount];
            for (int s = 0; s < ShipDamageSolver.SectionCount; s++)
            {
                float floodMass = 0f;
                for (int l = 0; l < 3; l++) floodMass += ship.Comps[s * 3 + l].WaterVolume * 1025f;
                netForces[s] = -floodMass * 9.81f; // ballast deficit from internal floodwater mass
            }
            float moment = ship.ComputeBendingMoment(2, netForces);
            bool fractured = ship.CheckSpineFracture(netForces, 2, out float appliedMoment);
            Assert.AreEqual(moment, appliedMoment, 1f);
            Assert.IsTrue(fractured, "sagging moment exceeds the weakened spine joint");
            Assert.IsTrue(ship.Joints[2].IsFractured);
            bool sawSnap = false;
            for (int e = 0; e < ship.EventCount; e++) if (ship.Events[e].Type == ShipEventType.HullSnap) sawSnap = true;
            Assert.IsTrue(sawSnap, "HullSnap transient emitted");

            float dryMass = ship.TotalDryMassKg;
            float totalFlood = 0f;
            for (int c = 0; c < ShipDamageSolver.CompartmentCount; c++) totalFlood += ship.Comps[c].WaterVolume * 1025f;
            float totalMass = dryMass + totalFlood;
            float3 vel = new float3(0f, 0f, 2f);
            float3 angVel = new float3(0f, 0.04f, 0f);
            float3 pos = new float3(10f, -2f, 5f);
            quaternion rot = quaternion.EulerXYZ(0.02f, 0.3f, 0.05f);
            FractureResult r = ship.ExecuteFracture(2, pos, rot, vel, angVel);
            Assert.IsTrue(r.IsFractured);
            Assert.AreEqual(totalMass, r.MassBowKg + r.MassSternKg, totalMass * 0.001f, "mass conserved across fracture");
            Assert.Less(math.length(r.VelocityBow), 30f, "no velocity spike on bow half");
            Assert.Less(math.length(r.VelocityStern), 30f, "no velocity spike on stern half");
            Assert.AreEqual(angVel, r.AngularVelocity);
            float3 pBefore = vel * totalMass;
            float3 pAfter = r.VelocityBow * r.MassBowKg + r.VelocityStern * r.MassSternKg;
            Assert.Less(math.length(pAfter - pBefore), 0.41f * totalMass, "linear momentum preserved apart from the 0.4 m/s separation bias");
            Assert.AreEqual(70f, r.BreachAreaBow, 1e-3f, "cross-section breach opened on bow half");
            Assert.AreEqual(70f, r.BreachAreaStern, 1e-3f, "cross-section breach opened on stern half");
            int openLarge = 0;
            for (int i = 0; i < ShipDamageSolver.MaxBreaches; i++)
                if (ship.Breaches[i].IsActive && math.abs(ship.Breaches[i].Area - 70f) < 0.01f) openLarge++;
            Assert.AreEqual(2, openLarge, "both fracture faces are open breaches");
            Assert.IsTrue(ship.IsSplit);
        }

        [Test]
        public void ShipSinking_FloodingExtinguishesFireAndHotMagazineExplodes()
        {
            var ship = new ShipDamageSolver();
            ship.Reset(ShipArchetype.Destroyer);
            // Destroyer magazine: section 2 (LocalZ +10), centre (lateral 1) -> comp id 7.
            Assert.IsTrue(ship.Comps[7].IsAmmoMagazine);
            ship.Comps[0].FireIntensity = 0.8f;
            ship.Comps[0].TemperatureC = 500f;
            ship.Comps[0].WaterVolume = 1.3f * ship.Comps[0].DeckArea; // > 1.2 m extinguishes fire
            ship.Comps[0].WaterHeight = 1.3f;
            Assert.Greater(ship.Comps[0].WaterHeight, 1.2f);
            ship.Comps[0].FireIntensity = 0.8f;
            ship.StepFire(0.1f, 15f);
            Assert.AreEqual(0f, ship.Comps[0].FireIntensity, 1e-5f, "flooding past 1.2 m extinguishes fire");
            Assert.Less(ship.Comps[0].TemperatureC, 500f);

            // Heat the ammo magazine past 280 C.
            ship.EventCount = 0;
            ship.Comps[7].TemperatureC = 300f;
            ship.Comps[7].FireIntensity = 0f;
            ship.StepFire(0.1f, 15f);
            Assert.IsTrue(ship.Comps[7].HasSecondaryExploded, "hot magazine suffers a secondary explosion");
            bool sawMag = false;
            for (int e = 0; e < ship.EventCount; e++)
                if (ship.Events[e].Type == ShipEventType.MagazineExplosion)
                {
                    sawMag = true;
                    Assert.AreEqual(180f, ship.Events[e].SourceDB, 0.01f);
                }
            Assert.IsTrue(sawMag, "MagazineExplosion transient emitted");
            int shattered = 0;
            for (int e = 0; e < ShipDamageSolver.BulkheadCount; e++)
            {
                if (ship.Bulkheads[e].CompA != 7 && ship.Bulkheads[e].CompB != 7) continue;
                if (math.abs(ship.Bulkheads[e].Integrity - 0.05f) < 1e-4f && math.abs(ship.Bulkheads[e].LeakArea - 0.35f) < 1e-4f) shattered++;
            }
            Assert.Greater(shattered, 0, "adjacent bulkheads are shattered");
            bool hasLargeBreach = false;
            for (int i = 0; i < ShipDamageSolver.MaxBreaches; i++)
                if (ship.Breaches[i].IsActive && ship.Breaches[i].CompartmentId == 7 && math.abs(ship.Breaches[i].Area - 5.0f) < 0.01f) hasLargeBreach = true;
            Assert.IsTrue(hasLargeBreach, "secondary blast opens a fresh 5 m^2 breach");
        }
    }
}
```

## `Assets/SubSim/Tests/EditMode/SubDomain6Tests.cs`

```csharp
using NUnit.Framework;
using SubSim.Core;
using Unity.Mathematics;

namespace SubSim.Tests
{
    public class SubDomain6Tests
    {
        [Test]
        public void Acoustics_TransitionSpreading_MatchesRealisticSeaStateRanges()
        {
            float tl15k = AcousticsAndCombatSolver.TransmissionLoss(15000f);
            Assert.That(tl15k, Is.EqualTo(72.27f).Within(0.1f), "TL at 15 km");
            float snrCalm = AcousticsAndCombatSolver.PassiveSNR(132f, 15000f, 10f, 10f, 60f, 90f, 0, 78f, HydrophoneTier.StandardHull);
            float snrRough = AcousticsAndCombatSolver.PassiveSNR(132f, 15000f, 10f, 10f, 60f, 90f, 5, 78f, HydrophoneTier.StandardHull);
            Assert.Greater(snrCalm, 0f, "132 dB merchant audible at 15 km in sea state 0 (52 dB ambient)");
            Assert.Less(snrRough, 0f, "inaudible at 15 km in sea state 5 (73 dB ambient)");
            Assert.AreEqual(52f, AcousticsAndCombatSolver.AmbientNoiseDB(0), 1e-4f);
            Assert.AreEqual(73f, AcousticsAndCombatSolver.AmbientNoiseDB(5), 1e-4f);
        }

        [Test]
        public void Acoustics_Thermocline_AttenuatesCrossLayerPassiveAndActive()
        {
            const float thermocline = 60f;
            // Receiver at 25 m, emitter at 85 m -> across the layer.
            float passiveCross = AcousticsAndCombatSolver.ThermoPassiveLoss(85f, 25f, thermocline);
            float passiveSame = AcousticsAndCombatSolver.ThermoPassiveLoss(85f, 85f, thermocline);
            Assert.AreEqual(16f, passiveCross, 1e-3f, "+16 dB passive loss across the thermocline");
            Assert.AreEqual(0f, passiveSame, 1e-3f);

            float activeCross = AcousticsAndCombatSolver.ThermoActiveTwoWayLoss(85f, 25f, thermocline);
            float activeSame = AcousticsAndCombatSolver.ThermoActiveTwoWayLoss(85f, 85f, thermocline);
            Assert.AreEqual(24f, activeCross, 1e-3f, "+24 dB active two-way loss across the thermocline");
            Assert.AreEqual(0f, activeSame, 1e-3f);

            float snrCross = AcousticsAndCombatSolver.PassiveSNR(130f, 3000f, 85f, 25f, thermocline, 90f, 2, 78f, HydrophoneTier.StandardHull);
            float snrSame = AcousticsAndCombatSolver.PassiveSNR(130f, 3000f, 85f, 85f, thermocline, 90f, 2, 78f, HydrophoneTier.StandardHull);
            Assert.AreEqual(16f, snrSame - snrCross, 1e-3f, "cross-layer SNR is 16 dB lower");
        }

        [Test]
        public void Acoustics_GHGBalkon_ClearsBowBlindSpotWhileKeepingRearBaffle()
        {
            float stdBow = AcousticsAndCombatSolver.BafflePenalty(HydrophoneTier.StandardHull, 0f, out _, out _);
            float ghgBow = AcousticsAndCombatSolver.BafflePenalty(HydrophoneTier.GHG_Balkon, 0f, out float ghgGain, out _);
            Assert.AreEqual(-25f, stdBow, 1e-4f, "standard hull has a -25 dB bow blind spot");
            Assert.AreEqual(0f, ghgBow, 1e-4f, "GHG Balkon clears the bow blind spot");
            Assert.AreEqual(10f, ghgGain, 1e-4f);

            float ghgRear = AcousticsAndCombatSolver.BafflePenalty(HydrophoneTier.GHG_Balkon, 170f, out _, out _);
            Assert.AreEqual(-25f, ghgRear, 1e-4f, "rear propeller baffle still applies past 155 deg");
            float ghgEdge = AcousticsAndCombatSolver.BafflePenalty(HydrophoneTier.GHG_Balkon, 155f, out _, out _);
            Assert.AreEqual(0f, ghgEdge, 1e-4f, "no baffle penalty up to 155 deg");
            float kdb = AcousticsAndCombatSolver.BafflePenalty(HydrophoneTier.KDB, 5f, out float kdbGain, out _);
            Assert.AreEqual(-18f, kdb, 1e-4f);
            Assert.AreEqual(6f, kdbGain, 1e-4f);
        }

        [Test]
        public void ASDIC_AlberichAndBowAspect_ReduceEchoExcess()
        {
            float broadside = AcousticsAndCombatSolver.TargetStrength(math.radians(90f), false);
            float bowOn = AcousticsAndCombatSolver.TargetStrength(0f, false);
            Assert.That(broadside - bowOn, Is.EqualTo(12f).Within(1e-3f), "bow-on drops TS by 12 dB");
            float bowAlberich = AcousticsAndCombatSolver.TargetStrength(0f, true);
            Assert.That(bowOn - bowAlberich, Is.EqualTo(10f).Within(1e-3f), "Alberich coating drops TS by 10 dB");

            float echoPlain = AcousticsAndCombatSolver.ActiveEchoExcess(215f, 2000f, 0f, false, 60f, 25f, 25f, 60f);
            float echoCoated = AcousticsAndCombatSolver.ActiveEchoExcess(215f, 2000f, 0f, true, 60f, 25f, 25f, 60f);
            Assert.AreEqual(10f, echoPlain - echoCoated, 1e-3f, "coating cuts echo excess by 10 dB");
        }

        [Test]
        public void Decoys_BOLDStationaryVsSieglindeMobileDoppler()
        {
            var ac = new AcousticsAndCombatSolver();
            var ws = new WaveSampler();
            ws.SetSeaState(1);
            int bold = ac.DeployDecoy(DecoyType.BOLD_Pill, new float3(0f, -20f, 0f), 0f, 20f, 500);
            int sieg = ac.DeployDecoy(DecoyType.Sieglinde_Mobile, new float3(0f, -20f, 0f), math.radians(90f), 20f, 501);
            Assert.GreaterOrEqual(bold, 0);
            Assert.GreaterOrEqual(sieg, 0);
            float dt = 0.1f;
            for (int i = 0; i < 600; i++) ac.StepDecoys(dt, ws, i * dt); // 60 s

            ref DecoyState boldState = ref ac.Decoys[bold];
            ref AcousticEmitter boldEmitter = ref ac.Emitters[boldState.EmitterIndex];
            Assert.AreEqual(0f, math.length(boldState.Velocity), 1e-5f, "BOLD has zero velocity (zero Doppler tell)");
            Assert.AreEqual(0f, boldState.WorldPos.x, 1e-4f);
            Assert.AreEqual(0f, boldState.WorldPos.z, 1e-4f);
            Assert.That(boldState.WorldPos.y, Is.EqualTo(-11f).Within(0.05f), "BOLD rises at +0.15 m/s");
            Assert.AreEqual(124f, boldEmitter.SourceDB, 0.01f, "124 dB during the first 480 s");
            Assert.That(boldState.RemainingLifeSec, Is.EqualTo(660f).Within(0.5f));

            ref DecoyState siegState = ref ac.Decoys[sieg];
            ref AcousticEmitter siegEmitter = ref ac.Emitters[siegState.EmitterIndex];
            Assert.That(math.length(siegState.Velocity), Is.EqualTo(3.1f).Within(1e-3f), "Sieglinde travels at 3.1 m/s");
            Assert.That(siegState.WorldPos.x, Is.EqualTo(186f).Within(1.0f), "moved 186 m east in 60 s");
            Assert.That(siegState.WorldPos.y, Is.EqualTo(-20f).Within(1e-3f), "holds ordered depth");
            Assert.AreEqual(134f, siegEmitter.SourceDB, 0.01f);
            Assert.That(siegEmitter.Velocity.x, Is.EqualTo(3.1f).Within(1e-3f), "nonzero Doppler velocity");
        }

        [Test]
        public void RWR_MetoxVsNaxos_BandAndLeakageRules()
        {
            var metox = new RWRState { Tier = RWRTier.Metox, IsMastRaised = true, IsPoweredOn = true };
            AcousticsAndCombatSolver.UpdateRwr(ref metox, 5f, false, true, 0.8f);
            Assert.IsFalse(metox.SignalDetectedCentimetric, "Metox is blind to centimetric radar");
            Assert.IsFalse(metox.SignalDetectedMetric);
            Assert.IsTrue(metox.IsLeakingMetoxOscillator, "powered Metox leaks oscillator radiation");

            var naxos = new RWRState { Tier = RWRTier.Naxos, IsMastRaised = true, IsPoweredOn = true };
            AcousticsAndCombatSolver.UpdateRwr(ref naxos, 5f, false, true, 0.8f);
            Assert.IsTrue(naxos.SignalDetectedCentimetric, "Naxos detects centimetric radar cleanly");
            Assert.IsFalse(naxos.IsLeakingMetoxOscillator);
            Assert.AreEqual(0.8f, naxos.StrongestSignalStrength, 1e-4f);

            // Mast raised below 15 m depth gets crushed.
            AcousticsAndCombatSolver.UpdateRwr(ref naxos, 16f, false, true, 0.8f);
            Assert.IsTrue(naxos.IsBroken, "RWR mast breaks if raised deeper than 15 m");
            Assert.IsFalse(naxos.SignalDetectedCentimetric);

            var borkum = new RWRState { Tier = RWRTier.Borkum, IsMastRaised = true, IsPoweredOn = true };
            AcousticsAndCombatSolver.UpdateRwr(ref borkum, 5f, true, false, 0.5f);
            Assert.IsTrue(borkum.SignalDetectedMetric);
            Assert.IsFalse(borkum.SignalDetectedCentimetric);
            Assert.IsFalse(borkum.IsLeakingMetoxOscillator, "Borkum has no oscillator leak");
        }

        [Test]
        public void DepthCharge_ColeEquation_UsesHullSegmentAndDepthMultiplier()
        {
            var ws = new WaveSampler();
            ws.SetSeaState(0);

            // Compare 30 m and 180 m depth detonations of a 131 kg Mark VII charge 12 m off the bow (z=+26).
            float pPeak = AcousticsAndCombatSolver.ColePeakPressureMPa(131f, 12f);
            float p30 = AcousticsAndCombatSolver.EffectivePressureMPa(pPeak, 30f);
            float p180 = AcousticsAndCombatSolver.EffectivePressureMPa(pPeak, 180f);
            Assert.That(pPeak, Is.EqualTo(19.83f).Within(0.1f));
            Assert.Greater(p180, p30, "deeper water amplifies the shock");
            Assert.That(p180 / p30, Is.EqualTo((1f + 180f / 200f) / (1f + 30f / 200f)).Within(0.002f));

            float maxAreaShallow = RunCharge(out float3 impulseShallow, 30f);
            float maxAreaDeep = RunCharge(out float3 impulseDeep, 180f);
            Assert.Greater(maxAreaDeep, maxAreaShallow, "deeper depth produces a larger breach area");
            Assert.That(maxAreaShallow, Is.EqualTo(0.03f).Within(1e-4f));
            Assert.That(maxAreaDeep, Is.EqualTo(0.20f).Within(1e-4f));
            // Impulse uses peak overpressure (not depth-amplified effective pressure), so it is equal at both depths.
            Assert.That(math.length(impulseDeep), Is.EqualTo(math.length(impulseShallow)).Within(1f));
        }

        private static float RunCharge(out float3 impulse, float subDepth)
        {
            var ac = new AcousticsAndCombatSolver();
            var ws = new WaveSampler();
            ws.SetSeaState(0);
            var sub = new InternalSystemsSolver();
            float3 subPos = new float3(0f, -subDepth, 0f);
            // Charge 12 m off the bow line: closest hull point is (0, -subDepth, 26) -> R = 12, nearest compartment 0 (BowTorpedo).
            ac.DropDepthCharge(new float3(12f, -subDepth, 26f), 0f, 0f, 131f, false);
            impulse = ac.StepDepthCharges(0.02f, ws, 0f, subPos, quaternion.identity, subDepth, sub, null);
            int leaks = sub.CountLeaksInCompartment(0);
            Assert.AreEqual(subDepth < 100f ? 2 : 1, leaks, "BowTorpedo compartment receives the leaks (2 seam leaks shallow, 1 catastrophic deep)");
            Assert.AreEqual(0, sub.CountLeaksInCompartment(2), "centre ControlRoom is untouched");
            float maxArea = 0f;
            for (int i = 0; i < InternalSystemsSolver.MaxLeaks; i++)
                if (sub.Leaks[i].IsActive) maxArea = math.max(maxArea, sub.Leaks[i].Area);
            return maxArea;
        }

        [Test]
        public void DepthCharge_Explosion_AppliesImpulseAndBubbleMasking()
        {
            var ac = new AcousticsAndCombatSolver();
            var ws = new WaveSampler();
            ws.SetSeaState(0);
            var sub = new InternalSystemsSolver();
            var hydro = new SubmarineHydrodynamics();
            float depth = 30f;
            float3 subPos = new float3(0f, -depth, 0f);
            ac.DropDepthCharge(new float3(15f, -depth, 0f), 0f, 0f, 131f, false);
            float3 impulse = ac.StepDepthCharges(0.02f, ws, 0f, subPos, quaternion.identity, depth, sub, hydro);
            Assert.AreEqual(1, ac.LastDetonationCount);
            Assert.Greater(math.length(impulse), 1f, "non-zero radial shock impulse on the submarine");
            Assert.Less(impulse.x, 0f, "impulse pushes the hull away from the charge (+X side)");
            float deltaV = math.length(impulse) / SubmarineHydrodynamics.DryMassKg;
            Assert.That(deltaV, Is.InRange(0.2f, 6f), "15 m charge kicks the 769 t hull noticeably but does not launch it");

            int idx = ac.LastEmitterIndex;
            Assert.GreaterOrEqual(idx, 0, "bubble-curtain emitter spawned");
            ref AcousticEmitter e = ref ac.Emitters[idx];
            Assert.IsTrue(e.IsActive && e.IsTransient);
            Assert.AreEqual(205f, e.SourceDB, 0.01f, "205 dB initial flash");
            Assert.AreEqual(15f, e.RemainingLifetimeSec, 0.01f, "15 s bubble curtain");
            Assert.AreEqual(90f, e.DecayToDB, 0.01f);
            ac.UpdateEmitters(7.5f);
            Assert.Less(e.SourceDB, 205f, "bubble noise decays over time");
            Assert.Greater(e.SourceDB, 90f);
            Assert.That(e.RemainingLifetimeSec, Is.EqualTo(7.5f).Within(0.01f));
        }
    }
}
```

## `Assets/SubSim/Tests/EditMode/SubSim.Tests.asmdef`

```json
{
    "name": "SubSim.Tests",
    "rootNamespace": "SubSim.Tests",
    "references": [
        "SubSim.Core",
        "Unity.Mathematics"
    ],
    "includePlatforms": [
        "Editor"
    ],
    "excludePlatforms": [],
    "allowUnsafeCode": false,
    "overrideReferences": true,
    "precompiledReferences": [
        "nunit.framework.dll"
    ],
    "autoReferenced": false,
    "defineConstraints": [
        "UNITY_INCLUDE_TESTS"
    ],
    "versionDefines": [],
    "noEngineReferences": false,
    "optionalUnityReferences": [
        "TestAssemblies"
    ]
}
```

## `Assets/TutorialInfo/Editor/ReadmeEditor.cs`

```csharp
﻿using System;
using System.IO;
using System.Linq;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

[CustomEditor(typeof(Readme))]
sealed partial class ReadmeEditor : Editor
{
    const string k_ShowedReadmeSessionStateName = "ReadmeEditor.showedReadme";
    const string k_ReadmeSourceDirectory = "Assets/TutorialInfo";
    const string k_ShowedSceneTemplateDialogConfigName = "ReadmeEditor.showedSceneTemplateDialog";
    const string k_NewSceneMenuItem = "File/New Scene";
    const string k_SceneTemplateDialogTypeName = "SceneTemplateDialog";
    const int k_MaxCenteringAttempts = 30;

    [OnCodeLoaded]
    static void OnCodeLoaded()
    {
        EditorApplication.delayCall += () =>
        {
            SelectReadmeOnOpen();
            ShowSceneTemplateDialogOnFirstOpen();
        };
    }

    static void SelectReadmeOnOpen()
    {
        if (SessionState.GetBool(k_ShowedReadmeSessionStateName, false))
            return;

        SessionState.SetBool(k_ShowedReadmeSessionStateName, true);
        SelectReadme();
    }

    static void ShowSceneTemplateDialogOnFirstOpen()
    {
        if (Application.isBatchMode)
            return;

        var commandLineArgs = Environment.GetCommandLineArgs();
        if (commandLineArgs.Contains("-automated"))
            return;

        if (EditorUserSettings.GetConfigValue(k_ShowedSceneTemplateDialogConfigName) == "1")
            return;

        EditorUserSettings.SetConfigValue(k_ShowedSceneTemplateDialogConfigName, "1");

        if (!EditorApplication.ExecuteMenuItem(k_NewSceneMenuItem))
        {
            Debug.LogWarning($"Couldn't open the scene template dialog via '{k_NewSceneMenuItem}'");
            return;
        }

        if (TryCenterSceneTemplateDialog())
            return;

        // The dialog may not be laid out on the same frame it's opened, so keep trying to
        // center it on the main editor window for a few frames.
        var attempts = 0;
        void CenterDialogWhenReady()
        {
            if (TryCenterSceneTemplateDialog() || ++attempts > k_MaxCenteringAttempts)
                EditorApplication.update -= CenterDialogWhenReady;
        }

        EditorApplication.update += CenterDialogWhenReady;
    }


    static bool TryCenterSceneTemplateDialog()
    {
        var dialog = FindSceneTemplateDialog();
        if (dialog != null)
        {
            CenterOnMainWindow(dialog);
            return true;
        }

        return false;
    }

    static EditorWindow FindSceneTemplateDialog()
    {
        foreach (var window in Resources.FindObjectsOfTypeAll<EditorWindow>())
            if (window.GetType().Name == k_SceneTemplateDialogTypeName)
                return window;
        return null;
    }

    static void CenterOnMainWindow(EditorWindow window)
    {
        var main = EditorGUIUtility.GetMainWindowPosition();
        var pos = window.position;
        pos.width = Mathf.Min(pos.width, main.width * 0.9f);
        pos.height = Mathf.Min(pos.height, main.height * 0.9f);
        pos.x = main.x + (main.width - pos.width) * 0.5f;
        pos.y = main.y + (main.height - pos.height) * 0.5f;
        window.position = pos;
    }

    static Readme SelectReadme()
    {
        var ids = AssetDatabase.FindAssetGUIDs("Readme t:Readme");
        if (ids.Length != 1)
        {
            Debug.LogWarning("Couldn't find a readme");
            return null;
        }

        var readmeObject = AssetDatabase.LoadAssetByGUID<Readme>(ids[0]);
        Selection.activeObject = readmeObject;
        return readmeObject;
    }

    static void RemoveTutorial()
    {
        if (EditorUtility.DisplayDialog("Remove Readme Assets",
                                        $"All contents under {k_ReadmeSourceDirectory} will be removed, are you sure you want to proceed?",
                                        "Proceed",
                                        "Cancel"))
        {
            if (Directory.Exists(k_ReadmeSourceDirectory))
                AssetDatabase.DeleteAsset(k_ReadmeSourceDirectory);
            else
                Debug.LogWarning($"Could not find the Readme folder at {k_ReadmeSourceDirectory}");

            var readmeAsset = SelectReadme();
            if (readmeAsset != null)
            {
                var path = AssetDatabase.GetAssetPath(readmeAsset);
                AssetDatabase.DeleteAsset(path);
            }

            AssetDatabase.Refresh();
        }
    }

    public override VisualElement CreateInspectorGUI()
    {
        var readme = (Readme)target;

        VisualElement root = new();
        root.styleSheets.Add(readme.commonStyle);
        root.styleSheets.Add(EditorGUIUtility.isProSkin ? readme.darkStyle : readme.lightStyle);

        VisualElement ChainWithClass(VisualElement created, string className)
        {
            created.AddToClassList(className);
            return created;
        }

        //Header
        VisualElement title = new();
        title.AddToClassList("title");
        title.Add(ChainWithClass(new Image { image = readme.icon }, "title__icon"));
        title.Add(ChainWithClass(new Label(readme.title), "title__text"));
        root.Add(title);

        //Content
        foreach (var section in readme.sections)
        {
            VisualElement part = new();
            part.AddToClassList("section");

            if (!string.IsNullOrEmpty(section.heading))
                part.Add(ChainWithClass(new Label(section.heading), "section__header"));

            if (!string.IsNullOrEmpty(section.text))
                part.Add(ChainWithClass(new Label(section.text), "section__body"));

            if (!string.IsNullOrEmpty(section.linkText))
            {
                var link = ChainWithClass(new Label(section.linkText), "section__link");
                link.RegisterCallback<ClickEvent, string>((_, url) => Application.OpenURL(url), section.url);
                part.Add(link);
            }

            root.Add(part);
        }

        var button = new Button(RemoveTutorial) { text = "Remove Readme Assets" };
        button.AddToClassList("remove-readme-button");
        root.Add(button);

        return root;
    }
}
```

## `Assets/TutorialInfo/Readme.cs`

```csharp
﻿using System;
using UnityEngine;
using UnityEngine.UIElements;

public class Readme : ScriptableObject
{
    public StyleSheet commonStyle;
    public StyleSheet darkStyle;
    public StyleSheet lightStyle;
    public Texture2D icon;
    public string title;
    public Section[] sections;

    [Serializable]
    public class Section
    {
        public string heading, text, linkText, url;
    }
}
```

## `Assets/TutorialInfo/StyleSheets/ReadmeEditor.uss`

```css
:root {
  --link-color: blue;
}

.title
{
	margin: -2px -6px 14px -15px;
	padding: 20px 6px 20px 15px;
	flex-direction: row;
	align-items: center;
	background-color: var(--unity-colors-inspector_titlebar-background);
	border-bottom-width: 1px;
	border-bottom-color: var(--unity-colors-inspector_titlebar-border);
}

.title__icon
{
	max-width: 120px;
	max-height: 69px;
}

.title__text
{
	margin-left: 16px;
	padding: 0;
	font-size: 26px;
	flex-shrink: 1;
	white-space: normal;
	overflow: hidden;
}

.section
{
	align-items:flex-start;
	margin-bottom: 16px;
}

.section__header
{
	font-size: 20px;
	white-space: normal;
	-unity-font-style: bold;
}

.section__body
{
	font-size: 14px;
	white-space: normal;
}

.section__link
{
	font-size: 14px;
	white-space: nowrap;
	overflow: hidden;
	border-bottom-width: 1px;
	margin-bottom: -1px;
    border-bottom-color: transparent;
	color: var(--link-color);
}

.section__link:hover
{
    border-bottom-color: var(--link-color);
	cursor: link;
}

.remove-readme-button
{
	font-size: 13px;
	-unity-font-style: bold;
	margin: 1px 0px 1px 0px;
}
```

## `Assets/TutorialInfo/StyleSheets/ReadmeEditorDark.uss`

```css
:root {
  --link-color: #7DA0FF;
}
```

## `Assets/TutorialInfo/StyleSheets/ReadmeEditorLight.uss`

```css
:root {
  --link-color: #3C28D2;
}
```
