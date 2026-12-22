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
