using Unity.Mathematics;

namespace SubSim.Core
{
    public enum ConvoyPreset : byte { SmallMerchantConvoy = 0, TankerAndTroopConvoy = 1, CapitalTaskForce = 2 }

    public enum EscortStation : byte { Bow = 0, PortFlank = 1, StarboardFlank = 2, Rear = 3 }

    public struct ConvoySlot
    {
        public int Index;
        public ShipClassId ClassId;
        public bool IsEscort;
        public bool IsValuedAsset;
        public EscortStation Station; // escorts only
        public int Column;            // merchant grid column (0 = port wing), -1 for escorts
        public int Row;               // 0 = lead row
        public float3 LocalOffset;    // convoy frame: x = lateral (+starboard), z = along course (+ ahead)
        public float BaseCourseDeg;
    }

    /// <summary>
    /// Synchronized convoy zigzag scheduler: timed course legs (+25 deg / 0 / -25 deg / 0),
    /// plus an emergency turn offset when the convoy is attacked.
    /// </summary>
    public sealed class ZigzagScheduler
    {
        public float BaseCourseDeg = 180f;
        public float LegDurationSec = 300f;
        public float[] LegAnglesDeg = { 25f, 0f, -25f, 0f };
        public bool Enabled = true;
        public float ElapsedSec;
        public int LegIndex;

        public float EmergencyOffsetDeg;
        public float EmergencyRemainingSec;

        public float CurrentLegOffsetDeg => Enabled && LegAnglesDeg.Length > 0 ? LegAnglesDeg[((LegIndex % LegAnglesDeg.Length) + LegAnglesDeg.Length) % LegAnglesDeg.Length] : 0f;

        public float CurrentOffsetDeg => CurrentLegOffsetDeg + EmergencyOffsetDeg;

        public float CurrentCourseDeg => Instruments.Normalize360(BaseCourseDeg + CurrentOffsetDeg);

        public void Reset(float baseCourseDeg, float legDurationSec = 300f)
        {
            BaseCourseDeg = baseCourseDeg;
            LegDurationSec = math.max(1f, legDurationSec);
            ElapsedSec = 0f;
            LegIndex = 0;
            EmergencyOffsetDeg = 0f;
            EmergencyRemainingSec = 0f;
        }

        public float Step(float dt)
        {
            ElapsedSec += dt;
            if (Enabled && LegAnglesDeg.Length > 0)
            {
                while (ElapsedSec >= LegDurationSec)
                {
                    ElapsedSec -= LegDurationSec;
                    LegIndex = (LegIndex + 1) % LegAnglesDeg.Length;
                }
            }
            if (EmergencyRemainingSec > 0f)
            {
                EmergencyRemainingSec -= dt;
                if (EmergencyRemainingSec <= 0f)
                {
                    EmergencyRemainingSec = 0f;
                    EmergencyOffsetDeg = 0f;
                }
            }
            return CurrentCourseDeg;
        }

        public void TriggerEmergencyTurn(float sign, float angleDeg = 40f, float durationSec = 180f)
        {
            EmergencyOffsetDeg = (sign >= 0f ? 1f : -1f) * math.abs(angleDeg);
            EmergencyRemainingSec = durationSec;
        }

        public static float OffsetForTime(float timeSec, float legDurationSec, float[] legs)
        {
            if (legs == null || legs.Length == 0) return 0f;
            int idx = (int)math.floor(math.max(0f, timeSec) / math.max(1f, legDurationSec)) % legs.Length;
            return legs[idx];
        }

        public static float CourseForTime(float baseCourseDeg, float timeSec, float legDurationSec, float[] legs)
        {
            return Instruments.Normalize360(baseCourseDeg + OffsetForTime(timeSec, legDurationSec, legs));
        }
    }

    /// <summary>
    /// Pure C# convoy formation generator, valued-asset placement, zigzag scheduler and alarm/straggler logic.
    /// Convoy frame: +Z = ahead along base course, +X = starboard, origin at convoy centre.
    /// </summary>
    public sealed class ConvoyFormationSolver
    {
        public const int MaxShips = 32;
        public const float MinLateralSpacingMeters = 500f;
        public const float MaxLateralSpacingMeters = 800f;
        public const float MinLongitudinalSpacingMeters = 450f;
        public const float MaxLongitudinalSpacingMeters = 600f;
        public const float StragglerSpeedThreshold = 0.50f;

        public ConvoyPreset Preset;
        public float BaseCourseDeg = 180f;
        public float ConvoySpeedKts = 10f;
        public int Columns;
        public int Rows;
        public float LateralSpacing = 650f;
        public float LongitudinalSpacing = 525f;
        public int InnerColumnMin = 1;
        public int InnerColumnMax = 2;

        public readonly ConvoySlot[] Slots = new ConvoySlot[MaxShips];
        public int SlotCount;

        public readonly ZigzagScheduler Zigzag = new ZigzagScheduler();

        // Alarm / straggler / escort detachment state
        public bool AlarmActive;
        public float AttackedAtSec = -1f;
        public bool Scattered;
        public float EmergencyTurnSign;
        public int DetachedHunterCount;
        public readonly bool[] ShipIsStraggler = new bool[MaxShips];
        public readonly bool[] ShipIsHunter = new bool[MaxShips];
        public readonly float[] ShipSpeedRatio = new float[MaxShips];

        public bool IsInnerColumn(int column) => column >= InnerColumnMin && column <= InnerColumnMax;
        public int MerchantColumnCount => Columns;
        public int EscortCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < SlotCount; i++) if (Slots[i].IsEscort) n++;
                return n;
            }
        }

        public void Generate(ConvoyPreset preset, float baseCourseDeg = 180f, float convoySpeedKts = 10f)
        {
            Preset = preset;
            BaseCourseDeg = baseCourseDeg;
            ConvoySpeedKts = convoySpeedKts;
            SlotCount = 0;
            AlarmActive = false;
            AttackedAtSec = -1f;
            Scattered = false;
            EmergencyTurnSign = 0f;
            DetachedHunterCount = 0;
            for (int i = 0; i < MaxShips; i++)
            {
                ShipIsStraggler[i] = false;
                ShipIsHunter[i] = false;
                ShipSpeedRatio[i] = 1f;
            }

            switch (preset)
            {
                case ConvoyPreset.SmallMerchantConvoy:
                    Columns = 4; Rows = 2; LateralSpacing = 650f; LongitudinalSpacing = 525f;
                    InnerColumnMin = 1; InnerColumnMax = Columns - 2;
                    BuildSmallMerchant();
                    break;
                case ConvoyPreset.TankerAndTroopConvoy:
                    Columns = 5; Rows = 2; LateralSpacing = 700f; LongitudinalSpacing = 560f;
                    InnerColumnMin = 1; InnerColumnMax = Columns - 2;
                    BuildTankerAndTroop();
                    break;
                default:
                    Columns = 6; Rows = 2; LateralSpacing = 750f; LongitudinalSpacing = 580f;
                    InnerColumnMin = 1; InnerColumnMax = Columns - 2;
                    BuildCapitalTaskForce();
                    break;
            }

            BuildEscortScreen();
            Zigzag.Reset(baseCourseDeg, 300f);
        }

        private ConvoySlot AddMerchant(int column, int row, ShipClassId classId)
        {
            var def = ShipClassDefinition.Get(classId);
            bool military = classId != ShipClassId.LibertyFreighter && classId != ShipClassId.OilTanker && classId != ShipClassId.TroopTransport;
            var slot = new ConvoySlot
            {
                Index = SlotCount,
                ClassId = classId,
                IsEscort = false,
                IsValuedAsset = (def.Role == ShipClassRole.Merchant && classId != ShipClassId.LibertyFreighter) || military,
                Column = column,
                Row = row,
                Station = 0,
                LocalOffset = new float3((column - (Columns - 1) * 0.5f) * LateralSpacing, 0f, ((Rows - 1) * 0.5f - row) * LongitudinalSpacing),
                BaseCourseDeg = BaseCourseDeg
            };
            Slots[SlotCount] = slot;
            return Slots[SlotCount++];
        }

        private void BuildSmallMerchant()
        {
            // 4 columns x 2 rows: valued assets in inner columns 1..2, freighters on outer wings 0 and 3.
            AddMerchant(0, 0, ShipClassId.LibertyFreighter);
            AddMerchant(0, 1, ShipClassId.LibertyFreighter);
            AddMerchant(1, 0, ShipClassId.OilTanker);
            AddMerchant(1, 1, ShipClassId.LibertyFreighter);
            AddMerchant(2, 0, ShipClassId.TroopTransport);
            AddMerchant(2, 1, ShipClassId.OilTanker);
            AddMerchant(3, 0, ShipClassId.LibertyFreighter);
            AddMerchant(3, 1, ShipClassId.LibertyFreighter);
        }

        private void BuildTankerAndTroop()
        {
            // 5 columns x 2 rows: inner 1..3 valued, outer wings 0 and 4 freighters.
            AddMerchant(0, 0, ShipClassId.LibertyFreighter);
            AddMerchant(0, 1, ShipClassId.LibertyFreighter);
            AddMerchant(1, 0, ShipClassId.OilTanker);
            AddMerchant(1, 1, ShipClassId.OilTanker);
            AddMerchant(2, 0, ShipClassId.TroopTransport);
            AddMerchant(2, 1, ShipClassId.TroopTransport);
            AddMerchant(3, 0, ShipClassId.OilTanker);
            AddMerchant(3, 1, ShipClassId.OilTanker);
            AddMerchant(4, 0, ShipClassId.LibertyFreighter);
            AddMerchant(4, 1, ShipClassId.LibertyFreighter);
        }

        private void BuildCapitalTaskForce()
        {
            // 6 columns x 2 rows: inner 1..4 hold Battleship, Carrier, Troop Transport and Tankers; outer wings 0 and 5 freighters.
            AddMerchant(0, 0, ShipClassId.LibertyFreighter);
            AddMerchant(0, 1, ShipClassId.LibertyFreighter);
            AddMerchant(1, 0, ShipClassId.Battleship);
            AddMerchant(1, 1, ShipClassId.LibertyFreighter);
            AddMerchant(2, 0, ShipClassId.AircraftCarrier);
            AddMerchant(2, 1, ShipClassId.LibertyFreighter);
            AddMerchant(3, 0, ShipClassId.TroopTransport);
            AddMerchant(3, 1, ShipClassId.LibertyFreighter);
            AddMerchant(4, 0, ShipClassId.OilTanker);
            AddMerchant(4, 1, ShipClassId.LibertyFreighter);
            AddMerchant(5, 0, ShipClassId.LibertyFreighter);
            AddMerchant(5, 1, ShipClassId.LibertyFreighter);
        }

        private void BuildEscortScreen()
        {
            ShipClassId[] escorts;
            switch (Preset)
            {
                case ConvoyPreset.SmallMerchantConvoy:
                    escorts = new[] { ShipClassId.Corvette, ShipClassId.Frigate, ShipClassId.Corvette, ShipClassId.Destroyer };
                    break;
                case ConvoyPreset.TankerAndTroopConvoy:
                    escorts = new[] { ShipClassId.Corvette, ShipClassId.Frigate, ShipClassId.Frigate, ShipClassId.Destroyer, ShipClassId.Corvette };
                    break;
                default:
                    escorts = new[] { ShipClassId.Frigate, ShipClassId.Destroyer, ShipClassId.Destroyer, ShipClassId.Corvette };
                    break;
            }
            EscortStation[] order = { EscortStation.Bow, EscortStation.PortFlank, EscortStation.StarboardFlank, EscortStation.Rear };
            for (int i = 0; i < escorts.Length; i++)
            {
                EscortStation st = order[i % order.Length];
                float3 off = EscortStationOffset(st);
                Slots[SlotCount] = new ConvoySlot
                {
                    Index = SlotCount,
                    ClassId = escorts[i],
                    IsEscort = true,
                    IsValuedAsset = false,
                    Station = st,
                    Column = -1,
                    Row = -1,
                    LocalOffset = off,
                    BaseCourseDeg = BaseCourseDeg
                };
                SlotCount++;
            }
        }

        public float3 EscortStationOffset(EscortStation station)
        {
            float halfWidth = (Columns - 1) * 0.5f * LateralSpacing;
            float halfLength = (Rows - 1) * 0.5f * LongitudinalSpacing;
            switch (station)
            {
                case EscortStation.Bow: return new float3(0f, 0f, halfLength + 1200f);
                case EscortStation.PortFlank: return new float3(-halfWidth - 1100f, 0f, 0f);
                case EscortStation.StarboardFlank: return new float3(halfWidth + 1100f, 0f, 0f);
                default: return new float3(0f, 0f, -halfLength - 1100f);
            }
        }

        /// <summary>Lateral weave offset for escorts on flank stations (synchronized weaving screen).</summary>
        public float3 EscortWeaveOffsetState(EscortStation station, float timeSec)
        {
            float weave = Mathf_Sin(timeSec * 0.03f) * 450f;
            switch (station)
            {
                case EscortStation.PortFlank:
                case EscortStation.StarboardFlank:
                    return new float3(0f, 0f, weave);
                case EscortStation.Bow:
                case EscortStation.Rear:
                    return new float3(weave, 0f, 0f);
                default: return float3.zero;
            }
        }

        private static float Mathf_Sin(float x) => (float)System.Math.Sin(x);

        public void Step(float dt)
        {
            Zigzag.Step(dt);
        }

        /// <summary>Convoy alarm: emergency turn / scatter, and 1-2 escorts detach to hunt.</summary>
        public void OnAttacked(float timeSec)
        {
            if (AlarmActive) return;
            AlarmActive = true;
            AttackedAtSec = timeSec;
            Scattered = true;
            EmergencyTurnSign = (timeSec * 0.5f) % 2f < 1f ? 1f : -1f;
            Zigzag.TriggerEmergencyTurn(EmergencyTurnSign, 40f, 240f);

            int escortTotal = EscortCount;
            int desiredHunters = Preset == ConvoyPreset.SmallMerchantConvoy ? 1 : 2;
            desiredHunters = (int)math.min(desiredHunters, (int)math.max(0, escortTotal - 1));
            DetachedHunterCount = 0;
            for (int i = 0; i < SlotCount && DetachedHunterCount < desiredHunters; i++)
            {
                if (!Slots[i].IsEscort) continue;
                ShipIsHunter[i] = true;
                DetachedHunterCount++;
            }
        }

        /// <summary>Report a ship's speed as a fraction of its max speed. Below 50% it becomes a straggler.</summary>
        public void SetShipSpeed(int slot, float speedRatio)
        {
            if (slot < 0 || slot >= SlotCount) return;
            ShipSpeedRatio[slot] = speedRatio;
            if (Slots[slot].IsEscort) return;
            if (speedRatio < StragglerSpeedThreshold) ShipIsStraggler[slot] = true;
        }

        public int CountStragglers()
        {
            int n = 0;
            for (int i = 0; i < SlotCount; i++) if (ShipIsStraggler[i]) n++;
            return n;
        }

        public int CountHunters()
        {
            int n = 0;
            for (int i = 0; i < SlotCount; i++) if (ShipIsHunter[i]) n++;
            return n;
        }

        /// <summary>World-space formation slot offset given the convoy centre and current desired course (pure math).</summary>
        public float3 SlotWorldOffset(int slot, float3 convoyCentre, float courseDeg, float timeSec)
        {
            ConvoySlot s = Slots[slot];
            float3 local = s.LocalOffset;
            if (s.IsEscort) local += EscortWeaveOffsetState(s.Station, timeSec);
            if (ShipIsStraggler[slot])
            {
                // Straggler drops behind the convoy.
                local = new float3(local.x, 0f, -1400f - 300f * s.Row);
            }
            quaternion rot = quaternion.RotateY(math.radians(courseDeg));
            return convoyCentre + math.rotate(rot, local);
        }

        public static string PresetDisplayName(ConvoyPreset p)
        {
            switch (p)
            {
                case ConvoyPreset.SmallMerchantConvoy: return "Small Merchant Convoy";
                case ConvoyPreset.TankerAndTroopConvoy: return "Tanker & Troop Convoy";
                default: return "Capital Task Force";
            }
        }
    }
}
