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
