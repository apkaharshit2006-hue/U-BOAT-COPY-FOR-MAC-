using System.Text;
using SubSim.Core;
using UnityEngine;

namespace SubSim.Runtime
{
    /// <summary>Simple IMGUI tactical HUD showing sim telemetry for the U-boat, compartments and target ship.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class HudController : MonoBehaviour
    {
        private SubmarineController _sub;
        private ShipController _ship;
        private TorpedoManager _torps;
        private CameraRig _rig;
        private GUIStyle _box;
        private GUIStyle _label;
        private GUIStyle _title;
        private GUIStyle _warn;
        private readonly StringBuilder _sb = new StringBuilder(2048);
        private string _leftText = "";
        private string _rightText = "";
        private string _helpText = "";
        private string _warnText = "";
        private float _refresh;

        private static readonly string[] CompNames =
        {
            "0 BowTorpedo", "1 OfficersQtr", "2 ControlRoom", "3 Galley/Crew", "4 DieselRoom", "5 ElectricRoom", "6 AftTorpedo"
        };

        public void Initialize(SubmarineController sub, ShipController ship, TorpedoManager torps, CameraRig rig)
        {
            _sub = sub;
            _ship = ship;
            _torps = torps;
            _rig = rig;
        }

        private void EnsureStyles()
        {
            if (_box != null) return;
            _box = new GUIStyle(GUI.skin.box);
            _label = new GUIStyle(GUI.skin.label) { fontSize = 13, richText = true, wordWrap = false };
            _title = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, richText = true };
            _warn = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _label.normal.textColor = new Color(0.86f, 0.93f, 0.80f);
            _title.normal.textColor = new Color(1f, 0.92f, 0.55f);
        }

        private void Update()
        {
            _refresh -= Time.unscaledDeltaTime;
            if (_refresh > 0f) return;
            _refresh = 0.1f;
            if (_sub == null) return;
            RebuildText();
        }

        private void RebuildText()
        {
            InternalSystemsSolver s = _sub.Systems;
            SubmarineHydrodynamics h = _sub.Hydro;
            PowerGridState p = s.Power;

            _sb.Length = 0;
            _sb.Append("<b>TYPE VII-C U-BOAT</b>\n");
            _sb.AppendFormat("Depth: {0:0.0} m   Speed: {1:0.0} kts\n", _sub.Depth, _sub.SpeedKts);
            _sb.AppendFormat("Heading: {0:000}   Camera: {1} [C]\n", _sub.HeadingDeg, _rig != null ? _rig.ModeName : "-");
            _sb.AppendFormat("Sea state: {0} [Z/X]   Trim planes: {1:0.00}  Rudder: {2:0.00}\n", OceanController.Instance != null ? OceanController.Instance.SeaState : 0,
                h.BowPlaneOrderedRad, h.RudderOrderedRad);
            _sb.AppendFormat("Speed order elec: {0:0.00}  diesel: {1:0.00} [W/S]\n", p.ElectricThrottle, p.DieselThrottle);
            _sb.AppendFormat("MBT air: {0:0}%  Air bottles: {1:0}%  [V vent, SPACE blow, SHIFT crash]\n", h.MbtAirFraction * 100f, h.AirBottleFraction * 100f);
            _sb.AppendFormat("Diesel: {0}  Fuel: {1:0} kg  [Q]\n", p.DieselActuallyRunning ? "<color=#8f8>RUNNING</color>" : "off", p.DieselFuelKg);
            _sb.AppendFormat("Batteries: F {0:0} + A {1:0} kWh ({2:0}%)  Bus: {3:0.0} kW {4:0.0}\n", p.FwdBatteryKWh, p.AftBatteryKWh, s.BatterySOC * 100f, p.CurrentBusLoadKW, p.NetChargeRateKW);
            _sb.AppendFormat("Silent: {0} [J]  Bilge pump: {1} [K]  Scrubber: {2} [L]  Snorkel: {3} [N]\n",
                p.SilentRunning ? "<color=#ff8>ON</color>" : "off", s.BilgePumpActive ? "<color=#8f8>ON</color>" : "off",
                p.ScrubberActive ? "ON" : "off", s.Snorkel.IsRaised ? (s.Snorkel.IsBroken ? "BROKEN" : "UP") : "down");
            _sb.AppendFormat("Hull integrity: {0:0.00}  Leaks: {1}  RPM: {2:0} {3}\n", s.HullIntegrity, s.CountActiveLeaks(), h.CurrentRPM,
                h.IsCavitating ? "<color=#f55>CAVITATING</color>" : "");
            _leftText = _sb.ToString();

            _sb.Length = 0;
            _sb.Append("<b>COMPARTMENTS</b>\n<size=11>id name           water    P(atm)  O2%  CO2%  Cl2\n");
            for (int i = 0; i < InternalSystemsSolver.CompartmentCount; i++)
            {
                CompartmentState c = s.Comps[i];
                float vf = c.FreeAirVolume;
                float o2 = c.O2_std / vf * 100f;
                float co2 = c.CO2_std / vf * 100f;
                float cl2 = c.Cl2_std / vf * 100f;
                string hz = "";
                if (c.HypoxiaHazard > 0.2f) hz += "<color=#ff8>H</color>";
                if (c.HypercapniaHazard > 0.2f) hz += "<color=#fa5>C</color>";
                if (c.ChlorineHazard > 0.05f) hz += "<color=#f55>L</color>";
                if (c.BarotraumaHazard > 0.2f) hz += "<color=#f8f>B</color>";
                _sb.AppendFormat("{0,-16} {1,5:0.00}m  {2,5:0.00}  {3,4:0.0} {4,5:0.00} {5,5:0.000} {6}\n",
                    CompNames[i], c.WaterHeight, c.CabinPressureAtm, o2, co2, cl2, hz);
            }
            _rightText = _sb.ToString();

            _sb.Length = 0;
            if (_ship != null)
            {
                float dist = Vector3.Distance(_sub.transform.position, _ship.transform.position);
                _sb.Append("<b>TARGET: ").Append(_ship.ShipName).Append("</b>\n");
                _sb.AppendFormat("Range: {0:0} m   Breaches: {1}   Fire: {2}\n", dist, _ship.ActiveBreachCount, _ship.Damage.HasActiveDamage ? "YES" : "no");
                _sb.AppendFormat("Split: {0}   Last: {1}\n", _ship.Split ? "HULL BROKEN" : "intact", _ship.LastEventText);
                if (_ship.Damage.HasActiveDamage)
                {
                    for (int i = 0; i < InternalSystemsSolver.CompartmentCount; i++) { }
                    _sb.Append("Hold water(m): ");
                    for (int sec = 0; sec < ShipDamageSolver.SectionCount; sec++)
                    {
                        float maxH = 0f;
                        for (int l = 0; l < 3; l++) maxH = Mathf.Max(maxH, _ship.Damage.Comps[sec * 3 + l].WaterHeight);
                        _sb.AppendFormat("{0:0.0} ", maxH);
                    }
                    _sb.Append("\n");
                }
                _sb.AppendFormat("Torpedoes active: {0}  Hits: {1}  Duds: {2}\n", _torps != null ? _torps.Solver.ActiveCount : 0, _torps != null ? _torps.Hits : 0, _torps != null ? _torps.Duds : 0);
                _sb.AppendFormat("Last action: {0}\n", _sub.LastAction);
                if (_torps != null && _torps.LastMessage.Length > 0) _sb.AppendFormat("{0}\n", _torps.LastMessage);
            }
            _rightText += _sb.ToString();

            _sb.Length = 0;
            _sb.Append("W/S throttle  A/D rudder  Up/Down planes  V vent MBT  SPACE blow  Q diesel  F fire torpedo  T BOLD decoy\n");
            _sb.Append("J silent  K bilge  L scrubber  N snorkel  Z/X sea state  C camera  1/2/3/4 weapon/ship test keys\n");
            _helpText = _sb.ToString();

            // Warnings
            _sb.Length = 0;
            if (p.IsBlackout) _sb.Append("BLACKOUT! ");
            if (s.HullIntegrity < 0.99f) _sb.Append("HULL DAMAGED ").AppendFormat("({0:0}%) ", s.HullIntegrity * 100f);
            if (h.PressureWarning) _sb.Append("DEPTH > 100 m ");
            if (_sub.Depth > 200f) _sb.Append("CRUSH DEPTH! ");
            for (int i = 0; i < InternalSystemsSolver.CompartmentCount; i++)
            {
                if (s.Comps[i].ChlorineHazard > 0.3f) _sb.Append("CHLORINE GAS! ");
                if (s.Comps[i].HypoxiaHazard > 0.3f) _sb.Append("HYPOXIA! ");
                if (s.Comps[i].HypercapniaHazard > 0.3f) _sb.Append("CO2 HIGH! ");
                if (s.Comps[i].BarotraumaHazard > 0.5f) _sb.Append("PRESSURE! ");
            }
            _warnText = _sb.ToString();
        }

        private void OnGUI()
        {
            EnsureStyles();
            if (_sub == null) return;
            float w = Screen.width;
            float h = Screen.height;

            GUI.Box(new Rect(8f, 8f, 430f, 250f), GUIContent.none, _box);
            GUI.Label(new Rect(16f, 12f, 415f, 245f), _leftText, _label);

            GUI.Box(new Rect(w - 398f, 8f, 390f, 320f), GUIContent.none, _box);
            GUI.Label(new Rect(w - 390f, 12f, 380f, 315f), _rightText, _label);

            GUI.Box(new Rect(8f, h - 52f, w - 16f, 44f), GUIContent.none, _box);
            GUI.Label(new Rect(16f, h - 46f, w - 32f, 36f), _helpText, _label);

            if (_warnText.Length > 0)
            {
                GUI.Label(new Rect(8f, 266f, w - 16f, 30f), _warnText, _warn);
            }
        }
    }
}
