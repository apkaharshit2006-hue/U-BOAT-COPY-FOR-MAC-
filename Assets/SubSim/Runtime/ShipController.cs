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
