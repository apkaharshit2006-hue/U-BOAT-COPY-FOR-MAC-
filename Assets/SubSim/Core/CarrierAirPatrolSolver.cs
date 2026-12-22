using Unity.Mathematics;

namespace SubSim.Core
{
    public enum AirPatrolState : byte
    {
        Paused = 0,
        Ready = 1,
        Outbound = 2,
        PatrolSearch = 3,
        Diving = 4,
        Returning = 5,
        Recovering = 6
    }

    public enum AirOpsPauseReason : byte { None = 0, HeavyRoll = 1, HeavyPitch = 2, FlightDeckDamaged = 3 }

    public struct AirBombOrder
    {
        public float3 Position;
        public float3 Velocity;
        public float YieldTNTKg;
        public float3 Datum;
    }

    /// <summary>
    /// Carrier ASW air patrol: launches patrol aircraft that fly expanding search loops 5-20 km around the convoy,
    /// emit radar pulses (detectable by Metox/Naxos RWR), spot a surfaced or shallow U-boat with feather wake
    /// and dive to drop depth bombs, marking the datum for destroyers/frigates.
    /// Air operations pause when flight-deck roll or pitch exceeds 12 deg or the deck is heavily damaged.
    /// </summary>
    public sealed class CarrierAirPatrolSolver
    {
        public const float MinPatrolRadiusMeters = 5000f;
        public const float MaxPatrolRadiusMeters = 20000f;
        public const float MaxFlightDeckRollDeg = 12f;
        public const float MaxFlightDeckPitchDeg = 12f;
        public const int MaxPendingBombs = 8;

        public AirPatrolState State { get; private set; } = AirPatrolState.Ready;
        public AirOpsPauseReason PauseReason { get; private set; } = AirOpsPauseReason.None;
        public float StateTime;
        public float TotalTime;

        public float LaunchIntervalSec = 25f;
        public float PatrolDurationSec = 120f;
        public float OutboundSpeedMps = 75f;
        public float PatrolSpeedMps = 65f;
        public float DiveSpeedMps = 95f;
        public float PatrolRadiusMeters = 12000f;
        public float PatrolAltitudeMeters = 420f;
        public float OrbitAngleRad;
        public float DetectRangeMeters = 7000f;
        public float ShallowDepthThresholdMeters = 8f;
        public float FeatherWakeSpeedKts = 8f;
        public float BombYieldKg = 100f;
        public float BombReleaseDelay = 1.2f;
        public float DropCooldownSec = 20f;

        public float3 CarrierPosition;
        public float3 AircraftPosition;
        public float3 AircraftVelocity;
        public float AltitudeAboveSea;
        public bool Airborne;

        // Radar / detection output
        public float RadarPulseTimer;
        public float RadarPulseInterval = 6f;
        public bool RadarPulseThisTick;
        public bool HasDatum;
        public float3 Datum;
        public int RadarPulseCount;
        public int BombsDropped;
        public bool SpottedSub;
        public bool BombDropThisTick;
        public float3 BombDropPosition;

        private float _launchTimer;
        private float _dropCooldown;
        private bool _bombReleased;
        private float _releaseTimer;

        public readonly AirBombOrder[] PendingBombs = new AirBombOrder[MaxPendingBombs];
        public int PendingBombCount;

        public bool FlightDeckOperational { get; private set; } = true;
        public bool CanLaunch => FlightDeckOperational && (State == AirPatrolState.Ready || State == AirPatrolState.Recovering);

        public void Configure(ShipClassDefinition def)
        {
            if (def == null) return;
            MaxDeckAngles(def.FlightDeckMaxRollDeg, def.FlightDeckMaxPitchDeg);
            LaunchIntervalSec = math.clamp(60f - def.AircraftCapacity * 1.5f, 15f, 45f);
        }

        private float _maxRoll = MaxFlightDeckRollDeg;
        private float _maxPitch = MaxFlightDeckPitchDeg;
        private void MaxDeckAngles(float roll, float pitch)
        {
            _maxRoll = roll > 0f ? roll : MaxFlightDeckRollDeg;
            _maxPitch = pitch > 0f ? pitch : MaxFlightDeckPitchDeg;
        }

        public static bool CheckFlightDeckOperational(float carrierRollDeg, float carrierPitchDeg, bool deckDamaged)
        {
            return !deckDamaged && math.abs(carrierRollDeg) <= MaxFlightDeckRollDeg && math.abs(carrierPitchDeg) <= MaxFlightDeckPitchDeg;
        }

        public bool TryConsumeBomb(out AirBombOrder order)
        {
            if (PendingBombCount <= 0)
            {
                order = default;
                return false;
            }
            order = PendingBombs[0];
            for (int i = 1; i < PendingBombCount; i++) PendingBombs[i - 1] = PendingBombs[i];
            PendingBombCount--;
            return true;
        }

        public void ResetSortie()
        {
            Airborne = false;
            PendingBombCount = 0;
            DaysReset();
        }

        private void DaysReset()
        {
            _launchTimer = 0f;
            _bombReleased = false;
            _releaseTimer = 0f;
        }

        public void ForceLaunch()
        {
            if (!FlightDeckOperational) return;
            State = AirPatrolState.Outbound;
            StateTime = 0f;
            Airborne = true;
            OrbitAngleRad = 0f;
            PatrolRadiusMeters = MinPatrolRadiusMeters;
            AircraftPosition = CarrierPosition + new float3(MinPatrolRadiusMeters, PatrolAltitudeMeters, 0f);
            AircraftVelocity = float3.zero;
        }

        /// <summary>Advance the patrol aircraft and flight-deck availability.</summary>
        public void Step(float dt, float3 carrierPos, float carrierRollDeg, float carrierPitchDeg, bool deckDamaged,
            float3 subPos, float3 subVelocity, float subDepthMeters, float subSpeedKts, bool subSurfaced)
        {
            CarrierPosition = carrierPos;
            StateTime += dt;
            TotalTime += dt;
            RadarPulseThisTick = false;
            BombDropThisTick = false;
            SpottedSub = false;

            // Flight deck state: heavy roll/pitch or damage pauses air operations.
            AirOpsPauseReason reason = AirOpsPauseReason.None;
            if (math.abs(carrierRollDeg) > _maxRoll) reason = AirOpsPauseReason.HeavyRoll;
            else if (math.abs(carrierPitchDeg) > _maxPitch) reason = AirOpsPauseReason.HeavyPitch;
            else if (deckDamaged) reason = AirOpsPauseReason.FlightDeckDamaged;

            FlightDeckOperational = reason == AirOpsPauseReason.None;
            if (!FlightDeckOperational)
            {
                PauseReason = reason;
                // Airborne aircraft returns to the carrier; no new launches while the deck is unsafe.
                if (Airborne)
                {
                    State = AirPatrolState.Returning;
                    MoveAircraft(dt, PatrolSpeedMps, headingToCarrier: true, orbit: false);
                }
                else
                {
                    State = AirPatrolState.Paused;
                }
                return;
            }

            if (State == AirPatrolState.Paused)
            {
                PauseReason = AirOpsPauseReason.None;
                State = AirPatrolState.Ready;
                StateTime = 0f;
            }
            if (PauseReason != AirOpsPauseReason.None) PauseReason = AirOpsPauseReason.None;

            switch (State)
            {
                case AirPatrolState.Ready:
                    _dropCooldown = math.max(0f, _dropCooldown - dt);
                    _launchTimer += dt;
                    if (_launchTimer >= LaunchIntervalSec && _dropCooldown <= 0f)
                    {
                        _launchTimer = 0f;
                        ForceLaunch();
                    }
                    break;

                case AirPatrolState.Outbound:
                    // Fly out to the start of the expanding search box.
                    {
                        float dist = MinPatrolRadiusMeters;
                        float rad = OrbitAngleRad;
                        float3 target = carrierPos + new float3(Mathf_Cos(rad) * dist, PatrolAltitudeMeters, Mathf_Sin(rad) * dist);
                        float3 d = target - AircraftPosition;
                        float len = math.length(d);
                        if (len <= OutboundSpeedMps * dt * 1.5f || StateTime > 40f)
                        {
                            State = AirPatrolState.PatrolSearch;
                            StateTime = 0f;
                            PatrolRadiusMeters = MinPatrolRadiusMeters;
                        }
                        else
                        {
                            AircraftVelocity = d / math.max(0.001f, len) * OutboundSpeedMps;
                            AircraftPosition += AircraftVelocity * dt;
                        }
                        AltitudeAboveSea = AircraftPosition.y;
                    }
                    break;

                case AirPatrolState.PatrolSearch:
                    {
                        // Expanding search loop 5 km -> 20 km.
                        float t = math.clamp(StateTime / math.max(1f, PatrolDurationSec), 0f, 1f);
                        PatrolRadiusMeters = math.lerp(MinPatrolRadiusMeters, MaxPatrolRadiusMeters, t);
                        OrbitAngleRad += (PatrolSpeedMps / math.max(1000f, PatrolRadiusMeters)) * dt;
                        float3 target = carrierPos + new float3(Mathf_Cos(OrbitAngleRad) * PatrolRadiusMeters, PatrolAltitudeMeters, Mathf_Sin(OrbitAngleRad) * PatrolRadiusMeters);
                        float3 d = target - AircraftPosition;
                        AircraftVelocity = d / dt;
                        AircraftPosition = target;
                        AltitudeAboveSea = AircraftPosition.y;

                        // Radar pulses (RWR-detectable).
                        RadarPulseTimer -= dt;
                        if (RadarPulseTimer <= 0f)
                        {
                            RadarPulseTimer = RadarPulseInterval;
                            RadarPulseThisTick = true;
                            RadarPulseCount++;
                        }

                        // Visual spotting: surfaced or shallow with feather wake.
                        float3 flat = new float3(subPos.x - AircraftPosition.x, 0f, subPos.z - AircraftPosition.z);
                        float horiz = math.length(flat);
                        bool wake = subSurfaced || (subDepthMeters <= ShallowDepthThresholdMeters && subSpeedKts >= FeatherWakeSpeedKts);
                        if (wake && horiz <= DetectRangeMeters)
                        {
                            SpottedSub = true;
                            HasDatum = true;
                            Datum = subPos;
                            if (_dropCooldown <= 0f)
                            {
                                State = AirPatrolState.Diving;
                                StateTime = 0f;
                                _bombReleased = false;
                                _releaseTimer = 0f;
                            }
                        }
                        else if (StateTime >= PatrolDurationSec)
                        {
                            State = AirPatrolState.Returning;
                            StateTime = 0f;
                        }
                    }
                    break;

                case AirPatrolState.Diving:
                    {
                        // Dive on the datum and release depth bombs.
                        float3 target = (HasDatum ? Datum : subPos) + new float3(0f, 60f, 0f);
                        float3 d = target - AircraftPosition;
                        float len = math.length(d);
                        if (len > 1f)
                        {
                            AircraftVelocity = d / len * DiveSpeedMps;
                            AircraftPosition += AircraftVelocity * dt;
                        }
                        AltitudeAboveSea = AircraftPosition.y;
                        _releaseTimer += dt;
                        if (!_bombReleased && (len <= 120f || _releaseTimer >= BombReleaseDelay))
                        {
                            _bombReleased = true;
                            BombDropThisTick = true;
                            BombDropPosition = Datum;
                            BombsDropped++;
                            _dropCooldown = DropCooldownSec;
                            if (PendingBombCount < MaxPendingBombs)
                            {
                                float3 bombVel = (Datum - AircraftPosition) / math.max(0.5f, math.sqrt(2f * math.max(1f, AircraftPosition.y) / 9.81f));
                                PendingBombs[PendingBombCount++] = new AirBombOrder
                                {
                                    Position = AircraftPosition,
                                    Velocity = bombVel,
                                    YieldTNTKg = BombYieldKg,
                                    Datum = Datum
                                };
                            }
                            State = AirPatrolState.Returning;
                            StateTime = 0f;
                        }
                        else if (_releaseTimer > 10f)
                        {
                            State = AirPatrolState.Returning;
                            StateTime = 0f;
                        }
                    }
                    break;

                case AirPatrolState.Returning:
                    MoveAircraft(dt, OutboundSpeedMps, headingToCarrier: true, orbit: false);
                    if (math.length(new float3(AircraftPosition.x - carrierPos.x, 0f, AircraftPosition.z - carrierPos.z)) < 900f || StateTime > 60f)
                    {
                        State = AirPatrolState.Recovering;
                        StateTime = 0f;
                        AircraftPosition = carrierPos + new float3(0f, 30f, 0f);
                        AircraftVelocity = float3.zero;
                        Airborne = false;
                    }
                    break;

                case AirPatrolState.Recovering:
                    if (StateTime >= 4f)
                    {
                        State = AirPatrolState.Ready;
                        StateTime = 0f;
                        _launchTimer = 0f;
                        HasDatum = false;
                    }
                    break;
            }
        }

        private void MoveAircraft(float dt, float speed, bool headingToCarrier, bool orbit)
        {
            float3 d = CarrierPosition + new float3(0f, PatrolAltitudeMeters, 0f) - AircraftPosition;
            float len = math.length(d);
            if (len < 1f) return;
            AircraftVelocity = d / len * speed;
            AircraftPosition += AircraftVelocity * dt;
            AltitudeAboveSea = AircraftPosition.y;
            _ = headingToCarrier; _ = orbit;
        }

        private static float Mathf_Cos(float x) => (float)System.Math.Cos(x);
        private static float Mathf_Sin(float x) => (float)System.Math.Sin(x);
    }
}
