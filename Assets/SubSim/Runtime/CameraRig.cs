using UnityEngine;
using UnityEngine.InputSystem;

namespace SubSim.Runtime
{
    /// <summary>Chase / periscope / orbit camera modes (press C to cycle).</summary>
    public sealed class CameraRig : MonoBehaviour
    {
        public int Mode; // 0 = chase, 1 = periscope, 2 = orbit
        public float LookYaw;
        public float LookPitch = 6f;

        private SubmarineController _sub;
        private ShipController _ship;
        private Camera _cam;
        private Vector3 _orbitOffset;

        public string ModeName => Mode == 0 ? "CHASE" : (Mode == 1 ? "PERISCOPE" : "ORBIT");

        public void Initialize(SubmarineController sub, ShipController ship, Camera cam)
        {
            _sub = sub;
            _ship = ship;
            _cam = cam;
            Mode = 0;
            LookYaw = 0f;
            LookPitch = 6f;
            SnapChase();
        }

        private void SnapChase()
        {
            if (_sub == null) return;
            transform.position = _sub.transform.position + _sub.transform.rotation * new Vector3(0f, 7f, -22f);
            transform.rotation = Quaternion.LookRotation(_sub.transform.position + _sub.transform.forward * 20f + Vector3.up * 1.5f - transform.position);
        }

        private void Update()
        {
            if (_sub == null) return;
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb != null && kb.cKey.wasPressedThisFrame)
            {
                Mode = (Mode + 1) % 3;
                if (Mode == 2) _orbitOffset = new Vector3(0f, 25f, -75f);
            }

            float dt = Time.deltaTime;
            Vector3 subPos = _sub.transform.position;
            Quaternion subRot = _sub.transform.rotation;
            bool under = transform.position.y < 0f;

            if (Mode == 0)
            {
                Vector3 targetPos = subPos + subRot * new Vector3(0f, 7f, -22f);
                transform.position = Vector3.Lerp(transform.position, targetPos, 1f - Mathf.Exp(-4f * dt));
                Vector3 lookAt = subPos + subRot * new Vector3(0f, 1.0f, 20f);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookAt - transform.position), 1f - Mathf.Exp(-5f * dt));
            }
            else if (Mode == 1)
            {
                Vector3 periPos = subPos + subRot * new Vector3(0f, 5.6f, 2.2f);
                transform.position = periPos;
                if (mouse != null)
                {
                    Vector2 delta = mouse.delta.ReadValue() * 0.12f;
                    LookYaw += delta.x;
                    LookPitch = Mathf.Clamp(LookPitch - delta.y, -25f, 35f);
                }
                float heading = _sub.rb != null ? _sub.HeadingDeg : 0f;
                transform.rotation = Quaternion.Euler(-LookPitch, heading + LookYaw, 0f);
            }
            else
            {
                if (mouse != null && mouse.leftButton.isPressed)
                {
                    Vector2 delta = mouse.delta.ReadValue() * 0.15f;
                    _orbitOffset = Quaternion.Euler(delta.y, delta.x, 0f) * _orbitOffset;
                }
                Vector3 targetPos = subPos + _orbitOffset;
                if (targetPos.y < 3f) targetPos.y = 3f;
                transform.position = Vector3.Lerp(transform.position, targetPos, 1f - Mathf.Exp(-6f * dt));
                transform.rotation = Quaternion.LookRotation(subPos - transform.position);
            }

            // Underwater fog / tint.
            if (under)
            {
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogDensity = 0.018f;
                RenderSettings.fogColor = new Color(0.02f, 0.13f, 0.20f);
                if (_cam != null) _cam.backgroundColor = new Color(0.02f, 0.13f, 0.20f);
            }
            else
            {
                RenderSettings.fog = false;
            }
        }
    }
}
