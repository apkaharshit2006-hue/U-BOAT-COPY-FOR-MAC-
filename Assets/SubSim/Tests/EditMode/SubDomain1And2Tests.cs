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
