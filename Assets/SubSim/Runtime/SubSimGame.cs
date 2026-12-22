using SubSim.Core;
using UnityEngine;

namespace SubSim.Runtime
{
    /// <summary>Scene bootstrap: builds the ocean, U-boat, target ship, camera rig, torpedoes and HUD at runtime.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class SubSimGame : MonoBehaviour
    {
        public SubmarineController Submarine;
        public ShipController CargoShip;
        public CameraRig Rig;
        public HudController Hud;
        public TorpedoManager Torpedoes;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBoot()
        {
            if (FindAnyObjectByType<SubSimGame>() != null) return;
            var go = new GameObject("SubSimGame");
            go.AddComponent<SubSimGame>();
        }

        private void Awake()
        {
            Time.fixedDeltaTime = 0.02f;
            Time.maximumDeltaTime = 0.06f;
            Physics.defaultMaxDepenetrationVelocity = 5f;

            // Ocean
            var oceanGo = Tweak.Empty("Ocean", Vector3.zero);
            var ocean = oceanGo.AddComponent<OceanController>();
            ocean.SeaState = 1;
            ocean.SetSeaState(1);
            var sea = Tweak.Primitive(PrimitiveType.Plane, oceanGo.transform, "SeaSurface", Vector3.zero, new Vector3(400f, 1f, 400f), new Color(0.04f, 0.19f, 0.30f), true);
            var seaMat = sea.GetComponent<Renderer>().material;
            seaMat.SetFloat("_Smoothness", 0.75f);
            seaMat.SetFloat("_Metallic", 0.0f);

            // Submarine
            var subGo = Tweak.Empty("U-Boat", new Vector3(0f, -1.25f, 0f));
            Submarine = subGo.AddComponent<SubmarineController>();
            Submarine.Initialize();

            // Target cargo ship ~ 600 m ahead.
            var shipGo = Tweak.Empty("TargetShip", new Vector3(0f, 0.8f, 560f));
            shipGo.transform.rotation = Quaternion.identity;
            CargoShip = shipGo.AddComponent<ShipController>();
            CargoShip.Initialize(ShipArchetype.CargoFreighter, 2001);

            // Torpedo manager
            var torpGo = Tweak.Empty("Torpedoes", Vector3.zero);
            Torpedoes = torpGo.AddComponent<TorpedoManager>();

            // Camera
            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 8000f;
            cam.fieldOfView = 60f;
            Rig = cam.gameObject.GetComponent<CameraRig>();
            if (Rig == null) Rig = cam.gameObject.AddComponent<CameraRig>();
            Rig.Initialize(Submarine, CargoShip, cam);

            // HUD
            Hud = gameObject.AddComponent<HudController>();
            Hud.Initialize(Submarine, CargoShip, Torpedoes, Rig);

            // Light (SampleScene usually has one, but keep the scene visible if not).
            if (FindAnyObjectByType<Light>() == null)
            {
                var lightGo = new GameObject("Sun");
                var l = lightGo.AddComponent<Light>();
                l.type = LightType.Directional;
                l.intensity = 1.2f;
                lightGo.transform.rotation = Quaternion.Euler(48f, -30f, 0f);
            }
            RenderSettings.fog = false;
            RenderSettings.ambientIntensity = 1.0f;
        }
    }
}
