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
