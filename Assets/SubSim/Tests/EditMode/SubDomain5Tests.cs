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
