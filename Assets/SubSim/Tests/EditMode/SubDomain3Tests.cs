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
