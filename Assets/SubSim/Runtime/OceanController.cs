using SubSim.Core;
using UnityEngine;

namespace SubSim.Runtime
{
    /// <summary>Owns the shared wave field for the scene. Time advances in FixedUpdate.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class OceanController : MonoBehaviour
    {
        public static OceanController Instance { get; private set; }

        public readonly WaveSampler Sampler = new WaveSampler();
        public float WaveTime;
        public int SeaState = 1;
        private float keyCooldown;

        private void Awake()
        {
            Instance = this;
            Sampler.SetSeaState(SeaState);
        }

        public void SetSeaState(int state)
        {
            SeaState = Mathf.Clamp(state, 0, 6);
            Sampler.SetSeaState(SeaState);
        }

        private void FixedUpdate()
        {
            WaveTime += Time.fixedDeltaTime;
        }
    }
}
