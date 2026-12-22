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
