using Unity.Mathematics;

namespace SubSim.Core
{
    public enum EscortAIState : byte
    {
        ScreenPatrol = 0,
        InvestigateContact = 1,
        AttackRun = 2,
        SurfaceEngagement = 3,
        ReturnToScreen = 4
    }

    public struct EscortContact
    {
        public bool HasContact;      // ASDIC / hydrophone contact
        public bool SubSpotted;      // visual, radar or star-shell illumination
        public float3 SubPosition;
        public float3 SubVelocity;
        public float SubDepth;
        public bool SubSurfaced;
        public float BearingDeg;
        public float RangeMeters;
        public float Confidence;     // 0..1
    }

    public struct DepthChargeDropOrder
    {
        public float3 Position;
        public float SetDepthMeters;
        public float YieldTNTKg;
        public bool IsHedgehog;
    }

    /// <summary>
    /// Escort state machine: ScreenPatrol -> InvestigateContact -> AttackRun (lead + depth-charge pattern)
    /// -> SurfaceEngagement (deck gun + star shells) -> ReturnToScreen. Pure C#, no engine references.
    /// </summary>
    public sealed class EscortHunterAI
    {
        public const int MaxPendingDrops = 16;

        public EscortAIState State { get; private set; } = EscortAIState.ScreenPatrol;
        public float StateTime;
        public float TotalTime;

        public float3 Datum;
        public float3 LeadTargetPosition;
        public float EstimatedDepth = 30f;
        public float LeadTimeSec;
        public float3 LastContactPosition;
        public float LastContactConfidence;

        // Sensors
        public bool HasAsdic = true;
        public bool HasRadar;
        public bool HasDepthCharges = true;
        public bool HasDeckGun = true;
        public bool HasStarShells;
        public float AsdicRangeMeters = 2500f;
        public float GunRangeMeters = 1500f;
        public float ShipSpeedMps = 6f;

        public float PingTimer;
        public float PingInterval = 6f;
        public float PingActiveTime;
        public float PingSweepDeg;
        public float PingConeDeg = 20f;
        public bool PingActive => PingActiveTime > 0f;
        public int PingCount;

        // Investigate / attack tuning
        public float InvestigateConfirmTime = 3f;
        public float LostContactTimeout = 15f;
        public float PatternDropInterval = 0.35f;
        public float DropSpacingMeters = 45f;
        public int PatternSize = 5;
        public float ChargeYieldKg = 180f;
        public float ReturnDurationSec = 8f;
        public float SurfaceDurationSec = 12f;

        // Depth charge pattern state
        public float DropTimer;
        public int DropsRemaining;
        public int DropsReleased;
        public int PatternsReleased;
        public float CurrentPatternDepth;

        public readonly DepthChargeDropOrder[] PendingDrops = new DepthChargeDropOrder[MaxPendingDrops];
        public int PendingDropCount;

        // Surface engagement
        public float GunCooldown;
        public float GunInterval = 1.5f;
        public int ShellsFired;
        public float StarShellInterval = 5f;
        public float StarShellCooldown = 2f;
        public int StarShellsFired;
        public bool FiredThisTick;
        public bool FiredStarShellThisTick;

        // Screen return
        public float DistanceToScreenStation = 1e6f;

        private float _lostContactTime;

        public void Configure(ShipClassDefinition def)
        {
            if (def == null) return;
            HasAsdic = def.HasAsdic;
            HasRadar = def.HasRadar;
            HasDepthCharges = def.HasDepthCharges;
            HasDeckGun = def.HasDeckGun;
            HasStarShells = def.HasStarShells;
            AsdicRangeMeters = math.max(800f, def.AsdicRangeMeters);
            GunRangeMeters = def.DeckGunCaliberInch >= 12 ? 6000f : (def.DeckGunCaliberInch >= 5 ? 2600f : 1800f);
            ShipSpeedMps = math.max(3f, def.MaxSpeedMps * 0.65f);
            PatternSize = math.max(1, def.DepthChargePatternSize);
            ChargeYieldKg = def.DepthChargeYieldKg > 0f ? def.DepthChargeYieldKg : 180f;
            EstimatedDepth = 30f;
        }

        public void ForceState(EscortAIState state)
        {
            EnterState(state);
        }

        private void EnterState(EscortAIState state)
        {
            State = state;
            StateTime = 0f;
            _lostContactTime = 0f;
            if (state == EscortAIState.AttackRun)
            {
                DropsRemaining = HasDepthCharges ? PatternSize : 0;
                DropTimer = 0f;
                CurrentPatternDepth = math.clamp(EstimatedDepth, 10f, 220f);
                LeadTimeSec = 0f;
            }
            else if (state == EscortAIState.SurfaceEngagement)
            {
                GunCooldown = 0f;
                StarShellCooldown = 0.5f;
            }
        }

        public bool TryConsumeDrop(out DepthChargeDropOrder order)
        {
            if (PendingDropCount <= 0)
            {
                order = default;
                return false;
            }
            order = PendingDrops[0];
            for (int i = 1; i < PendingDropCount; i++) PendingDrops[i - 1] = PendingDrops[i];
            PendingDropCount--;
            return true;
        }

        /// <summary>Returns ASDIC ping cone active flag; the runtime sweeps the cone direction.</summary>
        public bool Step(float dt, in EscortContact contact, bool night = false)
        {
            StateTime += dt;
            TotalTime += dt;
            FiredThisTick = false;
            FiredStarShellThisTick = false;

            if (contact.HasContact)
            {
                LastContactPosition = contact.SubPosition;
                LastContactConfidence = contact.Confidence;
                _lostContactTime = 0f;
            }
            else
            {
                _lostContactTime += dt;
            }

            // ASDIC ping sweep (directional ping cone).
            if (HasAsdic)
            {
                if (PingActiveTime > 0f) PingActiveTime -= dt;
                PingTimer -= dt;
                if (PingTimer <= 0f)
                {
                    PingTimer = PingInterval;
                    PingActiveTime = 1.2f;
                    PingSweepDeg += 35f;
                    if (PingSweepDeg > 180f) PingSweepDeg -= 360f;
                    PingCount++;
                }
            }

            switch (State)
            {
                case EscortAIState.ScreenPatrol:
                    if (contact.SubSpotted && contact.SubSurfaced && HasDeckGun && contact.RangeMeters <= GunRangeMeters)
                    {
                        LeadTargetPosition = contact.SubPosition;
                        EnterState(EscortAIState.SurfaceEngagement);
                    }
                    else if (contact.HasContact && contact.Confidence >= 0.25f && contact.RangeMeters <= AsdicRangeMeters * 1.6f)
                    {
                        Datum = contact.SubPosition;
                        EstimatedDepth = math.max(5f, contact.SubDepth);
                        EnterState(EscortAIState.InvestigateContact);
                    }
                    break;

                case EscortAIState.InvestigateContact:
                    if (contact.HasContact)
                    {
                        Datum = contact.SubPosition;
                        EstimatedDepth = math.max(5f, contact.SubDepth);
                    }
                    if (contact.SubSpotted && contact.SubSurfaced && HasDeckGun && contact.RangeMeters <= GunRangeMeters)
                    {
                        LeadTargetPosition = contact.SubPosition;
                        EnterState(EscortAIState.SurfaceEngagement);
                    }
                    else if (StateTime >= InvestigateConfirmTime && HasDepthCharges)
                    {
                        EnterState(EscortAIState.AttackRun);
                    }
                    else if (_lostContactTime >= LostContactTimeout)
                    {
                        EnterState(EscortAIState.ReturnToScreen);
                    }
                    break;

                case EscortAIState.AttackRun:
                    if (contact.SubSpotted && contact.SubSurfaced && HasDeckGun && contact.RangeMeters <= GunRangeMeters)
                    {
                        LeadTargetPosition = contact.SubPosition;
                        EnterState(EscortAIState.SurfaceEngagement);
                        break;
                    }
                    {
                        // Calculate lead over the sub datum.
                        float3 subPos = contact.HasContact ? contact.SubPosition : Datum;
                        float3 subVel = contact.HasContact ? contact.SubVelocity : float3.zero;
                        float range = math.length(subPos - Datum);
                        float tLead = math.clamp(contact.RangeMeters / math.max(3f, ShipSpeedMps), 0f, 12f);
                        LeadTimeSec = tLead;
                        LeadTargetPosition = subPos + subVel * tLead;
                        Datum = LeadTargetPosition;
                        if (contact.HasContact) EstimatedDepth = math.max(5f, contact.SubDepth);

                        if (DropsRemaining > 0 && HasDepthCharges)
                        {
                            DropTimer -= dt;
                            while (DropTimer <= 0f && DropsRemaining > 0 && PendingDropCount < MaxPendingDrops)
                            {
                                int released = PatternsReleased * PatternSize + (PatternSize - DropsRemaining);
                                int lane = released % 3 - 1;
                                float rank = (released / 3) * DropSpacingMeters;
                                float3 offset = new float3(lane * DropSpacingMeters, 0f, -rank);
                                PendingDrops[PendingDropCount++] = new DepthChargeDropOrder
                                {
                                    Position = LeadTargetPosition + offset,
                                    SetDepthMeters = CurrentPatternDepth,
                                    YieldTNTKg = ChargeYieldKg,
                                    IsHedgehog = false
                                };
                                DropsReleased++;
                                DropsRemaining--;
                                DropTimer += PatternDropInterval;
                                if (DropsRemaining <= 0)
                                {
                                    PatternsReleased++;
                                    // Simulated sonar estimate refinement after each pattern.
                                    CurrentPatternDepth = math.clamp(EstimatedDepth + (PatternsReleased % 2 == 0 ? 5f : -4f), 10f, 220f);
                                }
                            }
                        }
                        else if (StateTime >= 4f)
                        {
                            EnterState(EscortAIState.ReturnToScreen);
                        }
                    }
                    break;

                case EscortAIState.SurfaceEngagement:
                    if (HasDeckGun)
                    {
                        GunCooldown -= dt;
                        if (GunCooldown <= 0f)
                        {
                            GunCooldown = GunInterval;
                            ShellsFired++;
                            FiredThisTick = true;
                        }
                    }
                    if (night && HasStarShells)
                    {
                        StarShellCooldown -= dt;
                        if (StarShellCooldown <= 0f)
                        {
                            StarShellCooldown = StarShellInterval;
                            StarShellsFired++;
                            FiredStarShellThisTick = true;
                        }
                    }
                    if (contact.SubSpotted && contact.SubSurfaced && contact.RangeMeters <= GunRangeMeters && StateTime < SurfaceDurationSec)
                    {
                        LeadTargetPosition = contact.SubPosition;
                    }
                    else if ((!contact.SubSurfaced && _lostContactTime > 2f) || StateTime >= SurfaceDurationSec)
                    {
                        if (contact.HasContact)
                        {
                            Datum = contact.SubPosition;
                            EstimatedDepth = math.max(5f, contact.SubDepth);
                            EnterState(EscortAIState.InvestigateContact);
                        }
                        else
                        {
                            EnterState(EscortAIState.ReturnToScreen);
                        }
                    }
                    break;

                case EscortAIState.ReturnToScreen:
                    if (contact.HasContact && contact.Confidence >= 0.4f && contact.RangeMeters <= AsdicRangeMeters)
                    {
                        Datum = contact.SubPosition;
                        EstimatedDepth = math.max(5f, contact.SubDepth);
                        EnterState(EscortAIState.InvestigateContact);
                    }
                    else if (DistanceToScreenStation <= 350f || StateTime >= ReturnDurationSec)
                    {
                        EnterState(EscortAIState.ScreenPatrol);
                    }
                    break;
            }

            _ = night;
            return PingActive;
        }
    }
}
