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
