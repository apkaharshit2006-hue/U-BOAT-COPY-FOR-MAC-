using Unity.Mathematics;

namespace SubSim.Core
{
    public enum ShipClassId : byte
    {
        LibertyFreighter = 0,
        OilTanker = 1,
        TroopTransport = 2,
        Corvette = 3,
        Frigate = 4,
        Destroyer = 5,
        Battleship = 6,
        AircraftCarrier = 7
    }

    public enum ShipClassRole : byte { Merchant = 0, Escort = 1, Capital = 2, Carrier = 3 }

    public enum CargoHazard : byte { None = 0, AmmoCargo = 1, CrudeOil = 2, AvGas = 3 }

    public enum CompartmentLayout : byte { Standard = 0, WingTanks = 1 }

    public struct CompartmentDef
    {
        public byte Id;
        public byte ZoneIndex;
        public byte LateralIndex; // 0 port, 1 centre, 2 starboard
        public float LocalZ;      // along ship, +Z = bow, relative to midships
        public float WidthX;
        public float LengthZ;
        public float HeightY;
        public float BottomLocalY;
        public CargoHazard Hazard;
        public bool IsMagazine;
        public bool IsFuelBunker;
        public bool IsAvGasBunker;
        public bool IsWingTank;
        public float Volume => WidthX * HeightY * LengthZ;
    }

    public struct AcousticSignatureProfile
    {
        public byte PropellerBladeCount;
        public float CavitationRpm;
        public float CruiseSpeedKts;
        public float CruiseSourceDB;
        public float MaxSpeedSourceDB;
        public float SinkingGroanDB;
        public float BulkheadPopDB;
        public float HullSnapDB;
        public float RadarSignatureDB;
        public float3 SignalFreqBandHz; // dominant propeller / machinery bands
    }

    /// <summary>Immutable archetype definition for a WWII ship class (dimensions, compartments, hazards, sensors).</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class ShipClassDefinition
    {
        public ShipClassId Id;
        public string DisplayName = "";
        public ShipClassRole Role;

        // Physical dimensions
        public float LengthMeters;
        public float BeamMeters;
        public float DraftMeters;
        public float FreeboardMeters;
        public float DisplacementTons;
        public float MaxSpeedKts;
        public float CruiseSpeedKts;

        // Structure
        public CompartmentLayout Layout;
        public int LongitudinalZones;
        public int LateralColumns;
        public CompartmentDef[] Compartments = new CompartmentDef[0];
        public float HullSpineStrengthNm;
        public float ArmorBeltStrengthFactor = 1f; // hole area multiplier for AZ side hits in belt; 1 = no belt
        public float ArmorBeltCoverage = 0f;        // fraction of length (centred midships) covered by belt
        public float FlammableCargoSpreadRate = 0.10f;

        // Crew / evacuation
        public int PassengerCrewCount;
        public int LifeboatCapacity;
        public float EmergencyEvacListDeg = 15f;

        // Sensors & weapons
        public bool HasAsdic;
        public float AsdicRangeMeters;
        public int AsdicTier;
        public bool HasRadar;
        public float RadarRangeMeters;
        public RadarBand RadarBand;
        public bool HasDepthCharges;
        public int DepthChargeRackSize;
        public int DepthChargePatternSize;
        public float DepthChargeYieldKg;
        public bool HasDeckGun;
        public int DeckGunCaliberInch;
        public int GunMountCount;
        public bool HasStarShells;
        public bool HasTorpedoTubes;
        public int TorpedoTubes;

        // Carrier aviation
        public bool HasFlightDeck;
        public int AircraftCapacity;
        public float FlightDeckMaxRollDeg = 12f;
        public float FlightDeckMaxPitchDeg = 12f;
        public float IslandWeightOffsetX;

        public float HullDepthMeters => DraftMeters + FreeboardMeters;
        public float DisplacementKg => DisplacementTons * 1000f;
        public float MaxSpeedMps => MaxSpeedKts * 0.514444f;
        public float CruiseSpeedMps => CruiseSpeedKts * 0.514444f;
        public int CompartmentCount => Compartments.Length;

        public float TotalCompartmentVolume()
        {
            float v = 0f;
            for (int i = 0; i < Compartments.Length; i++) v += Compartments[i].Volume;
            return v;
        }

        public AcousticSignatureProfile Acoustics;

        public float SourceDbAtSpeedKts(float speedKts)
        {
            float t = math.clamp(speedKts / math.max(1f, MaxSpeedKts), 0f, 1.15f);
            return math.lerp(Acoustics.CruiseSourceDB, Acoustics.MaxSpeedSourceDB, t);
        }

        public static readonly ShipClassId[] All =
        {
            ShipClassId.LibertyFreighter, ShipClassId.OilTanker, ShipClassId.TroopTransport, ShipClassId.Corvette,
            ShipClassId.Frigate, ShipClassId.Destroyer, ShipClassId.Battleship, ShipClassId.AircraftCarrier
        };

        private static ShipClassDefinition[] cache;

        public static ShipClassDefinition Get(ShipClassId id)
        {
            if (cache == null) BuildAll();
            return cache[(int)id];
        }

        public static ShipClassDefinition FromArchetype(ShipArchetype a)
        {
            switch (a)
            {
                case ShipArchetype.Tanker: return Get(ShipClassId.OilTanker);
                case ShipArchetype.Destroyer: return Get(ShipClassId.Destroyer);
                default: return Get(ShipClassId.LibertyFreighter);
            }
        }

        public static ShipArchetype ToArchetype(ShipClassId id)
        {
            switch (id)
            {
                case ShipClassId.OilTanker: return ShipArchetype.Tanker;
                case ShipClassId.Destroyer:
                case ShipClassId.Corvette:
                case ShipClassId.Frigate: return ShipArchetype.Destroyer;
                default: return ShipArchetype.CargoFreighter;
            }
        }

        private static void BuildAll()
        {
            cache = new ShipClassDefinition[8];
            cache[0] = BuildLiberty();
            cache[1] = BuildOilTanker();
            cache[2] = BuildTroopTransport();
            cache[3] = BuildCorvette();
            cache[4] = BuildFrigate();
            cache[5] = BuildDestroyer();
            cache[6] = BuildBattleship();
            cache[7] = BuildCarrier();
        }

        private static CompartmentDef[] BuildCompartments(int zones, int columns, float length, float beam, float hullDepth, float bottomY,
            System.Func<int, int, CargoHazard> hazard, System.Func<int, int, bool> magazine, System.Func<int, int, bool> fuel,
            System.Func<int, int, bool> avgas, System.Func<int, int, bool> wingTank)
        {
            var list = new CompartmentDef[zones * columns];
            float zoneLen = length / zones;
            float colW = beam / columns;
            int id = 0;
            for (int z = 0; z < zones; z++)
            {
                float localZ = length * 0.5f - (z + 0.5f) * zoneLen;
                for (int l = 0; l < columns; l++)
                {
                    int lateral = columns == 1 ? 1 : l;
                    float x = columns == 1 ? 0f : (l - 1) * colW;
                    list[id] = new CompartmentDef
                    {
                        Id = (byte)id,
                        ZoneIndex = (byte)z,
                        LateralIndex = (byte)lateral,
                        LocalZ = localZ,
                        WidthX = colW * 0.92f,
                        LengthZ = zoneLen * 0.96f,
                        HeightY = hullDepth,
                        BottomLocalY = bottomY,
                        Hazard = hazard != null ? hazard(z, l) : CargoHazard.None,
                        IsMagazine = magazine != null && magazine(z, l),
                        IsFuelBunker = fuel != null && fuel(z, l),
                        IsAvGasBunker = avgas != null && avgas(z, l),
                        IsWingTank = wingTank != null && wingTank(z, l)
                    };
                    _ = x;
                    id++;
                }
            }
            return list;
        }

        private static ShipClassDefinition BuildLiberty()
        {
            const float L = 135f, B = 17f, draft = 8.4f, freeboard = 3.6f;
            var d = new ShipClassDefinition
            {
                Id = ShipClassId.LibertyFreighter,
                DisplayName = "Liberty Freighter",
                Role = ShipClassRole.Merchant,
                LengthMeters = L, BeamMeters = B, DraftMeters = draft, FreeboardMeters = freeboard,
                DisplacementTons = 14000f, MaxSpeedKts = 11f, CruiseSpeedKts = 9f,
                Layout = CompartmentLayout.Standard,
                LongitudinalZones = 6, LateralColumns = 1,
                HullSpineStrengthNm = 1.8e9f,
                ArmorBeltStrengthFactor = 1f,
                FlammableCargoSpreadRate = 0.18f,
                PassengerCrewCount = 45, LifeboatCapacity = 60,
                HasDeckGun = true, DeckGunCaliberInch = 4, GunMountCount = 1,
                Acoustics = new AcousticSignatureProfile
                {
                    PropellerBladeCount = 4, CavitationRpm = 125f, CruiseSpeedKts = 9f,
                    CruiseSourceDB = 128f, MaxSpeedSourceDB = 138f, SinkingGroanDB = 152f,
                    BulkheadPopDB = 150f, HullSnapDB = 172f, SignalFreqBandHz = new float3(28f, 56f, 112f)
                }
            };
            // Center-heavy holds: zone 2 carries ammunition cargo.
            d.Compartments = BuildCompartments(6, 1, L, B, draft * 1.20f + freeboard, -draft * 1.05f,
                (z, l) => z == 2 ? CargoHazard.AmmoCargo : CargoHazard.None,
                (z, l) => z == 2, null, null, null);
            return d;
        }

        private static ShipClassDefinition BuildOilTanker()
        {
            const float L = 159f, B = 21f, draft = 9.1f, freeboard = 3.2f;
            var d = new ShipClassDefinition
            {
                Id = ShipClassId.OilTanker,
                DisplayName = "T2 Oil Tanker",
                Role = ShipClassRole.Merchant,
                LengthMeters = L, BeamMeters = B, DraftMeters = draft, FreeboardMeters = freeboard,
                DisplacementTons = 21800f, MaxSpeedKts = 14.5f, CruiseSpeedKts = 10f,
                Layout = CompartmentLayout.WingTanks,
                LongitudinalZones = 7, LateralColumns = 3,
                HullSpineStrengthNm = 2.0e9f,
                ArmorBeltStrengthFactor = 1f,
                FlammableCargoSpreadRate = 0.65f,
                PassengerCrewCount = 55, LifeboatCapacity = 70,
                HasDeckGun = true, DeckGunCaliberInch = 4, GunMountCount = 1,
                Acoustics = new AcousticSignatureProfile
                {
                    PropellerBladeCount = 4, CavitationRpm = 112f, CruiseSpeedKts = 10f,
                    CruiseSourceDB = 131f, MaxSpeedSourceDB = 143f, SinkingGroanDB = 156f,
                    BulkheadPopDB = 153f, HullSnapDB = 176f, SignalFreqBandHz = new float3(24f, 48f, 96f)
                }
            };
            // Zones 1..5 are crude oil tank blocks: port/centre/starboard, wing tanks on the sides.
            d.Compartments = BuildCompartments(7, 3, L, B, draft * 1.12f + freeboard, -draft * 1.02f,
                (z, l) => (z >= 1 && z <= 5) ? CargoHazard.CrudeOil : CargoHazard.None,
                null,
                (z, l) => z >= 1 && z <= 5,
                null,
                (z, l) => z >= 1 && z <= 5 && l != 1);
            return d;
        }

        private static ShipClassDefinition BuildTroopTransport()
        {
            const float L = 180f, B = 22f, draft = 9.0f, freeboard = 10.5f;
            var d = new ShipClassDefinition
            {
                Id = ShipClassId.TroopTransport,
                DisplayName = "Troop Transport",
                Role = ShipClassRole.Merchant,
                LengthMeters = L, BeamMeters = B, DraftMeters = draft, FreeboardMeters = freeboard,
                DisplacementTons = 25000f, MaxSpeedKts = 18f, CruiseSpeedKts = 12f,
                Layout = CompartmentLayout.Standard,
                LongitudinalZones = 8, LateralColumns = 1,
                HullSpineStrengthNm = 2.4e9f,
                ArmorBeltStrengthFactor = 1f,
                FlammableCargoSpreadRate = 0.14f,
                PassengerCrewCount = 1800, LifeboatCapacity = 1600, EmergencyEvacListDeg = 15f,
                HasDeckGun = true, DeckGunCaliberInch = 5, GunMountCount = 1,
                Acoustics = new AcousticSignatureProfile
                {
                    PropellerBladeCount = 4, CavitationRpm = 138f, CruiseSpeedKts = 12f,
                    CruiseSourceDB = 137f, MaxSpeedSourceDB = 150f, SinkingGroanDB = 158f,
                    BulkheadPopDB = 154f, HullSnapDB = 180f, SignalFreqBandHz = new float3(32f, 64f, 128f)
                }
            };
            d.Compartments = BuildCompartments(8, 1, L, B, draft * 1.08f + freeboard * 0.55f, -draft * 1.02f,
                null, (z, l) => z == 4, null, null, null);
            return d;
        }

        private static ShipClassDefinition BuildCorvette()
        {
            const float L = 62f, B = 10f, draft = 3.5f, freeboard = 2.6f;
            var d = new ShipClassDefinition
            {
                Id = ShipClassId.Corvette,
                DisplayName = "Flower-class Corvette",
                Role = ShipClassRole.Escort,
                LengthMeters = L, BeamMeters = B, DraftMeters = draft, FreeboardMeters = freeboard,
                DisplacementTons = 1170f, MaxSpeedKts = 16f, CruiseSpeedKts = 10f,
                Layout = CompartmentLayout.Standard,
                LongitudinalZones = 4, LateralColumns = 1,
                HullSpineStrengthNm = 5.5e8f,
                ArmorBeltStrengthFactor = 1f,
                PassengerCrewCount = 85, LifeboatCapacity = 90,
                HasAsdic = true, AsdicRangeMeters = 2200f, AsdicTier = 1,
                HasDepthCharges = true, DepthChargeRackSize = 40, DepthChargePatternSize = 5, DepthChargeYieldKg = 140f,
                HasDeckGun = true, DeckGunCaliberInch = 4, GunMountCount = 1,
                HasStarShells = false,
                Acoustics = new AcousticSignatureProfile
                {
                    PropellerBladeCount = 3, CavitationRpm = 185f, CruiseSpeedKts = 10f,
                    CruiseSourceDB = 137f, MaxSpeedSourceDB = 152f, SinkingGroanDB = 154f,
                    BulkheadPopDB = 150f, HullSnapDB = 170f, SignalFreqBandHz = new float3(36f, 72f, 144f)
                }
            };
            d.Compartments = BuildCompartments(4, 1, L, B, draft * 1.30f + freeboard, -draft * 1.05f,
                null, (z, l) => z == 1, null, null, null);
            return d;
        }

        private static ShipClassDefinition BuildFrigate()
        {
            const float L = 92f, B = 11f, draft = 4.2f, freeboard = 3.2f;
            var d = new ShipClassDefinition
            {
                Id = ShipClassId.Frigate,
                DisplayName = "River-class Frigate",
                Role = ShipClassRole.Escort,
                LengthMeters = L, BeamMeters = B, DraftMeters = draft, FreeboardMeters = freeboard,
                DisplacementTons = 1800f, MaxSpeedKts = 20f, CruiseSpeedKts = 11f,
                Layout = CompartmentLayout.Standard,
                LongitudinalZones = 5, LateralColumns = 1,
                HullSpineStrengthNm = 8.5e8f,
                ArmorBeltStrengthFactor = 1f,
                PassengerCrewCount = 145, LifeboatCapacity = 150,
                HasAsdic = true, AsdicRangeMeters = 2800f, AsdicTier = 2,
                HasRadar = true, RadarRangeMeters = 16000f, RadarBand = RadarBand.Metric_1_5m,
                HasDepthCharges = true, DepthChargeRackSize = 80, DepthChargePatternSize = 7, DepthChargeYieldKg = 180f,
                HasDeckGun = true, DeckGunCaliberInch = 4, GunMountCount = 2,
                HasStarShells = true,
                Acoustics = new AcousticSignatureProfile
                {
                    PropellerBladeCount = 3, CavitationRpm = 195f, CruiseSpeedKts = 11f,
                    CruiseSourceDB = 139f, MaxSpeedSourceDB = 154f, SinkingGroanDB = 156f,
                    BulkheadPopDB = 152f, HullSnapDB = 172f, SignalFreqBandHz = new float3(40f, 80f, 160f)
                }
            };
            d.Compartments = BuildCompartments(5, 1, L, B, draft * 1.25f + freeboard, -draft * 1.05f,
                null, (z, l) => z == 1 || z == 3, null, null, null);
            return d;
        }

        private static ShipClassDefinition BuildDestroyer()
        {
            const float L = 115f, B = 12f, draft = 4.6f, freeboard = 3.4f;
            var d = new ShipClassDefinition
            {
                Id = ShipClassId.Destroyer,
                DisplayName = "Fleet Destroyer",
                Role = ShipClassRole.Escort,
                LengthMeters = L, BeamMeters = B, DraftMeters = draft, FreeboardMeters = freeboard,
                DisplacementTons = 2500f, MaxSpeedKts = 35f, CruiseSpeedKts = 12f,
                Layout = CompartmentLayout.Standard,
                LongitudinalZones = 5, LateralColumns = 1,
                HullSpineStrengthNm = 1.1e9f,
                ArmorBeltStrengthFactor = 1f,
                PassengerCrewCount = 260, LifeboatCapacity = 200,
                HasAsdic = true, AsdicRangeMeters = 3400f, AsdicTier = 3,
                HasRadar = true, RadarRangeMeters = 24000f, RadarBand = RadarBand.Centimetric_10cm,
                HasDepthCharges = true, DepthChargeRackSize = 120, DepthChargePatternSize = 10, DepthChargeYieldKg = 200f,
                HasDeckGun = true, DeckGunCaliberInch = 5, GunMountCount = 4,
                HasStarShells = true,
                HasTorpedoTubes = true, TorpedoTubes = 8,
                Acoustics = new AcousticSignatureProfile
                {
                    PropellerBladeCount = 3, CavitationRpm = 240f, CruiseSpeedKts = 12f,
                    CruiseSourceDB = 144f, MaxSpeedSourceDB = 162f, SinkingGroanDB = 158f,
                    BulkheadPopDB = 154f, HullSnapDB = 174f, SignalFreqBandHz = new float3(45f, 90f, 180f)
                }
            };
            d.Compartments = BuildCompartments(5, 1, L, B, draft * 1.30f + freeboard, -draft * 1.05f,
                null, (z, l) => z == 1 || z == 3, null, null, null);
            return d;
        }

        private static ShipClassDefinition BuildBattleship()
        {
            const float L = 225f, B = 31f, draft = 10.2f, freeboard = 6.5f;
            var d = new ShipClassDefinition
            {
                Id = ShipClassId.Battleship,
                DisplayName = "Battleship",
                Role = ShipClassRole.Capital,
                LengthMeters = L, BeamMeters = B, DraftMeters = draft, FreeboardMeters = freeboard,
                DisplacementTons = 42000f, MaxSpeedKts = 28f, CruiseSpeedKts = 15f,
                Layout = CompartmentLayout.WingTanks,
                LongitudinalZones = 9, LateralColumns = 3,
                HullSpineStrengthNm = 8.5e9f, // very high: needs multiple hits or under-keel blasts to snap
                ArmorBeltStrengthFactor = 0.30f, // AZ side hits in belt keep 30% hole area (70% reduction)
                ArmorBeltCoverage = 0.58f,
                FlammableCargoSpreadRate = 0.20f,
                PassengerCrewCount = 2700, LifeboatCapacity = 2400,
                HasAsdic = true, AsdicRangeMeters = 2600f, AsdicTier = 2,
                HasRadar = true, RadarRangeMeters = 32000f, RadarBand = RadarBand.Centimetric_10cm,
                HasDeckGun = true, DeckGunCaliberInch = 15, GunMountCount = 9,
                HasStarShells = true,
                Acoustics = new AcousticSignatureProfile
                {
                    PropellerBladeCount = 4, CavitationRpm = 150f, CruiseSpeedKts = 15f,
                    CruiseSourceDB = 148f, MaxSpeedSourceDB = 164f, SinkingGroanDB = 162f,
                    BulkheadPopDB = 160f, HullSnapDB = 186f, RadarSignatureDB = 170f, SignalFreqBandHz = new float3(20f, 40f, 80f)
                }
            };
            // Fore and aft main magazines (zone 1 and 7 centre), wing fuel tanks at zones 3 and 5.
            d.Compartments = BuildCompartments(9, 3, L, B, draft * 1.20f + freeboard, -draft * 1.02f,
                (z, l) => (l == 1 && (z == 1 || z == 7)) ? CargoHazard.AmmoCargo : CargoHazard.None,
                (z, l) => l == 1 && (z == 1 || z == 7),
                (z, l) => l != 1 && (z == 3 || z == 5),
                null,
                (z, l) => l != 1 && (z == 3 || z == 5));
            return d;
        }

        private static ShipClassDefinition BuildCarrier()
        {
            const float L = 190f, B = 24f, draft = 8.0f, freeboard = 12.5f;
            var d = new ShipClassDefinition
            {
                Id = ShipClassId.AircraftCarrier,
                DisplayName = "Aircraft Carrier",
                Role = ShipClassRole.Carrier,
                LengthMeters = L, BeamMeters = B, DraftMeters = draft, FreeboardMeters = freeboard,
                DisplacementTons = 22000f, MaxSpeedKts = 24f, CruiseSpeedKts = 14f,
                Layout = CompartmentLayout.Standard,
                LongitudinalZones = 8, LateralColumns = 1,
                HullSpineStrengthNm = 3.6e9f,
                ArmorBeltStrengthFactor = 1f,
                FlammableCargoSpreadRate = 0.50f,
                PassengerCrewCount = 1500, LifeboatCapacity = 1400,
                HasAsdic = true, AsdicRangeMeters = 2400f, AsdicTier = 1,
                HasRadar = true, RadarRangeMeters = 28000f, RadarBand = RadarBand.Centimetric_10cm,
                HasDeckGun = true, DeckGunCaliberInch = 5, GunMountCount = 8,
                HasStarShells = true,
                HasFlightDeck = true, AircraftCapacity = 24, FlightDeckMaxRollDeg = 12f, FlightDeckMaxPitchDeg = 12f,
                IslandWeightOffsetX = 0.5f, // island superstructure offset (starboard)
                Acoustics = new AcousticSignatureProfile
                {
                    PropellerBladeCount = 4, CavitationRpm = 142f, CruiseSpeedKts = 14f,
                    CruiseSourceDB = 145f, MaxSpeedSourceDB = 160f, SinkingGroanDB = 160f,
                    BulkheadPopDB = 158f, HullSnapDB = 184f, RadarSignatureDB = 165f, SignalFreqBandHz = new float3(22f, 44f, 88f)
                }
            };
            // Volatile AvGas bunkers at zones 2 and 5 (centre).
            d.Compartments = BuildCompartments(8, 1, L, B, draft * 1.10f + freeboard * 0.55f, -draft * 1.02f,
                (z, l) => (z == 2 || z == 5) ? CargoHazard.AvGas : CargoHazard.None,
                null,
                (z, l) => z == 2 || z == 5,
                (z, l) => z == 2 || z == 5,
                null);
            return d;
        }
    }
}
