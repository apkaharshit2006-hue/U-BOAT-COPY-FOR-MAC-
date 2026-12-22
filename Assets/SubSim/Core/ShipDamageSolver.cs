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
