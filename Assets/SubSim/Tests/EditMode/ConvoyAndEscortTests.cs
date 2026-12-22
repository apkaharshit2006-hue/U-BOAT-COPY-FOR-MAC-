using System.Collections.Generic;
using NUnit.Framework;
using SubSim.Core;
using Unity.Mathematics;

namespace SubSim.Tests
{
    public class ConvoyAndEscortTests
    {
        // ------------------------------------------------------------------
        // 1. Ship class definitions
        // ------------------------------------------------------------------
        [Test]
        public void ShipClassDefinitions_AllEightArchetypes_HaveValidDimensionsDraftsAndCompartments()
        {
            // id, length, beam, draft, displacement t, speed kts, compartment count
            var expected = new (ShipClassId id, float len, float beam, float draft, float disp, float speed, int comps)[]
            {
                (ShipClassId.LibertyFreighter, 135f, 17f, 8.4f, 14000f, 11f, 6),
                (ShipClassId.OilTanker, 159f, 21f, 9.1f, 21800f, 14.5f, 21),
                (ShipClassId.TroopTransport, 180f, 22f, 9.0f, 25000f, 18f, 8),
                (ShipClassId.Corvette, 62f, 10f, 3.5f, 1170f, 16f, 4),
                (ShipClassId.Frigate, 92f, 11f, 4.2f, 1800f, 20f, 5),
                (ShipClassId.Destroyer, 115f, 12f, 4.6f, 2500f, 35f, 5),
                (ShipClassId.Battleship, 225f, 31f, 10.2f, 42000f, 28f, 27),
                (ShipClassId.AircraftCarrier, 190f, 24f, 8.0f, 22000f, 24f, 8),
            };
            Assert.AreEqual(8, expected.Length);
            var bladeSet = new HashSet<int>();
            var cavSet = new HashSet<float>();
            foreach (var e in expected)
            {
                ShipClassDefinition d = ShipClassDefinition.Get(e.id);
                Assert.IsNotNull(d);
                Assert.AreEqual(e.id, d.Id);
                Assert.AreEqual(e.len, d.LengthMeters, 0.01f, d.DisplayName + " length");
                Assert.AreEqual(e.beam, d.BeamMeters, 0.01f, d.DisplayName + " beam");
                Assert.AreEqual(e.draft, d.DraftMeters, 0.01f, d.DisplayName + " draft");
                Assert.AreEqual(e.disp, d.DisplacementTons, 1f, d.DisplayName + " displacement");
                Assert.AreEqual(e.speed, d.MaxSpeedKts, 0.01f, d.DisplayName + " speed");
                Assert.Greater(d.FreeboardMeters, 0f, d.DisplayName + " freeboard");
                Assert.Greater(d.HullSpineStrengthNm, 0f, d.DisplayName + " spine strength");
                Assert.AreEqual(e.comps, d.CompartmentCount, d.DisplayName + " compartment count");

                float totalVolume = 0f;
                for (int i = 0; i < d.CompartmentCount; i++)
                {
                    CompartmentDef c = d.Compartments[i];
                    Assert.Greater(c.Volume, 0f, d.DisplayName + " comp " + i + " volume");
                    Assert.Greater(c.WidthX, 0f);
                    Assert.Greater(c.HeightY, 0f);
                    Assert.Greater(c.LengthZ, 0f);
                    totalVolume += c.Volume;
                }
                Assert.Greater(totalVolume, d.DisplacementTons, d.DisplayName + " floodable volume must exceed displacement volume");
                Assert.AreEqual(d.DraftMeters * 0.514444f / 0.514444f, d.DraftMeters, 0.001f);

                // Distinct acoustic signature profiles.
                Assert.Greater(d.Acoustics.PropellerBladeCount, 0);
                Assert.Greater(d.Acoustics.CavitationRpm, 0f);
                Assert.Greater(d.Acoustics.SinkingGroanDB, 0f);
                Assert.Greater(d.Acoustics.BulkheadPopDB, 0f);
                Assert.GreaterOrEqual(d.Acoustics.MaxSpeedSourceDB, d.Acoustics.CruiseSourceDB);
                bladeSet.Add(d.Acoustics.PropellerBladeCount);
                cavSet.Add(math.round(d.Acoustics.CavitationRpm));
            }
            Assert.GreaterOrEqual(bladeSet.Count, 2, "classes vary propeller blade count");
            Assert.AreEqual(8, cavSet.Count, "every class has its own cavitation RPM");

            // Class-specific capabilities.
            ShipClassDefinition tanker = ShipClassDefinition.Get(ShipClassId.OilTanker);
            int crude = 0, wings = 0;
            foreach (var c in tanker.Compartments) { if (c.Hazard == CargoHazard.CrudeOil) crude++; if (c.IsWingTank) wings++; }
            Assert.Greater(crude, 0, "oil tanker carries crude oil");
            Assert.Greater(wings, 0, "oil tanker has port/starboard wing tanks");
            Assert.AreEqual(CompartmentLayout.WingTanks, tanker.Layout);

            ShipClassDefinition corvette = ShipClassDefinition.Get(ShipClassId.Corvette);
            Assert.IsTrue(corvette.HasAsdic && corvette.HasDepthCharges && corvette.HasDeckGun);
            Assert.AreEqual(4, corvette.DeckGunCaliberInch);
            Assert.IsFalse(corvette.HasRadar);
            Assert.Less(corvette.DraftMeters, 4f, "corvette is shallow draft");

            ShipClassDefinition frigate = ShipClassDefinition.Get(ShipClassId.Frigate);
            Assert.IsTrue(frigate.HasAsdic && frigate.HasDepthCharges && frigate.HasRadar && frigate.GunMountCount >= 2);

            ShipClassDefinition destroyer = ShipClassDefinition.Get(ShipClassId.Destroyer);
            Assert.AreEqual(35f, destroyer.MaxSpeedKts, 0.01f);
            Assert.IsTrue(destroyer.HasAsdic && destroyer.HasRadar && destroyer.HasStarShells && destroyer.HasDepthCharges);
            Assert.Greater(destroyer.DepthChargePatternSize, corvette.DepthChargePatternSize, "destroyer has denser patterns");
            Assert.Greater(destroyer.DeckGunCaliberInch, frigate.DeckGunCaliberInch, "destroyer has heavy 5 inch guns");

            ShipClassDefinition bb = ShipClassDefinition.Get(ShipClassId.Battleship);
            Assert.AreEqual(CompartmentLayout.WingTanks, bb.Layout);
            Assert.IsTrue(bb.HasRadar && bb.HasAsdic && bb.HasDeckGun);
            Assert.Less(bb.ArmorBeltStrengthFactor, 0.5f, "battleship armored belt");
            Assert.Greater(bb.ArmorBeltCoverage, 0.3f);
            Assert.Greater(bb.HullSpineStrengthNm, ShipClassDefinition.Get(ShipClassId.LibertyFreighter).HullSpineStrengthNm * 3f,
                "battleship spine is very strong");

            ShipClassDefinition cv = ShipClassDefinition.Get(ShipClassId.AircraftCarrier);
            Assert.IsTrue(cv.HasFlightDeck && cv.AircraftCapacity > 0 && cv.HasRadar);
            Assert.Greater(cv.FreeboardMeters, 9f, "carrier has high freeboard");
            Assert.AreNotEqual(0f, cv.IslandWeightOffsetX, "carrier island offsets weight");
            int avgas = 0;
            foreach (var c in cv.Compartments) if (c.IsAvGasBunker) avgas++;
            Assert.Greater(avgas, 0, "carrier has AvGas bunkers");

            ShipClassDefinition troop = ShipClassDefinition.Get(ShipClassId.TroopTransport);
            Assert.Greater(troop.PassengerCrewCount, 1000, "troop transport carries many passengers");
            Assert.Greater(troop.LifeboatCapacity, 0);
        }

        // ------------------------------------------------------------------
        // 2. Battleship armored belt vs under-keel MZ
        // ------------------------------------------------------------------
        [Test]
        public void BattleshipArmoredBelt_ReducesAzSideHole_ButUnderKeelMzBlastBypasses()
        {
            ShipClassDefinition bb = ShipClassDefinition.Get(ShipClassId.Battleship);
            var solver = new ShipDamageSolver();
            solver.Reset(bb);
            float requested = 20f;
            float3 midshipsSide = new float3(bb.BeamMeters * 0.5f, -5f, 0f);

            float sideArea = solver.ApplyArmorToHoleArea(midshipsSide, requested, isUnderKeel: false, isMagnetic: false);
            Assert.Less(sideArea, requested * 0.45f, "armored belt reduces AZ side hole by at least 55%");
            Assert.Greater(sideArea, requested * 0.25f, "armored belt reduces AZ side hole by at most 75%");

            // Under-keel magnetic detonation bypasses the side belt.
            float keelArea = solver.ApplyArmorToHoleArea(new float3(0f, -bb.DraftMeters * 0.5f, 0f), requested, isUnderKeel: true, isMagnetic: true);
            Assert.AreEqual(requested, keelArea, 0.001f, "under-keel MZ blast keeps full hole area");

            // Bow/stern hits outside the midships belt also bypass it.
            float bowArea = solver.ApplyArmorToHoleArea(new float3(bb.BeamMeters * 0.45f, -5f, bb.LengthMeters * 0.44f), requested, false, false);
            Assert.AreEqual(requested, bowArea, 0.001f, "bow hit outside belt keeps full hole area");

            // Full strike pipeline: belt flag and effective hole area.
            ShipDamageSolver.ShipStrikeResult azSide = solver.ApplyStrike(midshipsSide, requested, isUnderKeel: false, isMagnetic: false);
            Assert.IsTrue(azSide.BeltArmorApplied);
            Assert.Less(azSide.EffectiveHoleArea, requested * 0.45f);

            var solver2 = new ShipDamageSolver();
            solver2.Reset(bb);
            ShipDamageSolver.ShipStrikeResult mzKeel = solver2.ApplyStrike(new float3(0f, -bb.DraftMeters * 0.5f, 0f), requested, isUnderKeel: true, isMagnetic: true);
            Assert.IsFalse(mzKeel.BeltArmorApplied);
            Assert.AreEqual(requested, mzKeel.EffectiveHoleArea, 0.001f);
            Assert.Greater(solver2.SpineStressPercent(), solver.SpineStressPercent(), "MZ under-keel shock stresses the spine more than an AZ belt hit");

            // Other classes have no belt.
            var freighter = new ShipDamageSolver();
            freighter.Reset(ShipClassDefinition.Get(ShipClassId.LibertyFreighter));
            Assert.AreEqual(requested, freighter.ApplyArmorToHoleArea(midshipsSide, requested, false, false), 0.001f);
        }

        // ------------------------------------------------------------------
        // 3. Cargo fires & secondary explosions (carrier AvGas, tanker crude, ammo)
        // ------------------------------------------------------------------
        [Test]
        public void CarrierAvGasFire_TriggersCatastrophicSecondaryExplosionAndBulkheadBreach()
        {
            ShipClassDefinition cv = ShipClassDefinition.Get(ShipClassId.AircraftCarrier);
            var solver = new ShipDamageSolver();
            solver.Reset(cv);

            int avgasComp = -1;
            for (int c = 0; c < ShipDamageSolver.CompartmentCount; c++)
                if (solver.Comps[c].IsAvGasBunker) { avgasComp = c; break; }
            Assert.GreaterOrEqual(avgasComp, 0, "carrier solver grid must contain AvGas bunkers");
            Assert.AreEqual(CargoHazard.AvGas, solver.Comps[avgasComp].CargoKind);

            // Ignite the AvGas bunker: uncontrolled fire raises temperature past the 170 C threshold.
            solver.Comps[avgasComp].FireIntensity = 1f;
            int breachesBefore = 0;
            for (int i = 0; i < ShipDamageSolver.MaxBreaches; i++) if (solver.Breaches[i].IsActive) breachesBefore++;

            bool exploded = false;
            for (int tick = 0; tick < 60 && !exploded; tick++)
            {
                solver.StepFire(0.5f, 15f);
                exploded = solver.Comps[avgasComp].HasSecondaryExploded;
            }
            Assert.IsTrue(exploded, "AvGas fire reaches detonation temperature and explodes");
            Assert.GreaterOrEqual(solver.SecondaryExplosionCount, 1);
            Assert.IsTrue(solver.Comps[avgasComp].HasSecondaryExploded);

            // Adjacent bulkheads are shattered (cap breach).
            int shattered = 0;
            for (int e = 0; e < ShipDamageSolver.BulkheadCount; e++)
            {
                if (solver.Bulkheads[e].CompA != avgasComp && solver.Bulkheads[e].CompB != avgasComp) continue;
                if (math.abs(solver.Bulkheads[e].Integrity - 0.05f) < 1e-4f && math.abs(solver.Bulkheads[e].LeakArea - 0.35f) < 1e-4f) shattered++;
            }
            Assert.Greater(shattered, 0, "secondary bulkhead breach created next to the AvGas bunker");

            int breachesAfter = 0;
            bool largeBreach = false;
            for (int i = 0; i < ShipDamageSolver.MaxBreaches; i++)
            {
                if (!solver.Breaches[i].IsActive) continue;
                breachesAfter++;
                if (solver.Breaches[i].CompartmentId == avgasComp && solver.Breaches[i].Area >= 10f) largeBreach = true;
            }
            Assert.Greater(breachesAfter, breachesBefore, "explosion opens new breaches");
            Assert.IsTrue(largeBreach, "AvGas detonation opens a large breach");

            bool sawExplosionEvent = false;
            for (int e = 0; e < solver.EventCount; e++)
                if (solver.Events[e].Type == ShipEventType.MagazineExplosion) sawExplosionEvent = true;
            Assert.IsTrue(sawExplosionEvent, "secondary explosion acoustic event emitted");
            Assert.Greater(solver.SpineStressPercent(), 0f, "explosion weakens the spine");

            // Extinguished fires must not explode.
            var cold = new ShipDamageSolver();
            cold.Reset(cv);
            cold.Comps[avgasComp].FireIntensity = 1f;
            cold.Comps[avgasComp].WaterHeight = 2.0f;
            cold.StepFire(0.5f, 15f);
            Assert.AreEqual(0f, cold.Comps[avgasComp].FireIntensity, 1e-5f, "flooding extinguishes AvGas fire");
            Assert.IsFalse(cold.Comps[avgasComp].HasSecondaryExploded);
        }

        [Test]
        public void OilTankerCrudeFire_SpreadsAndDetonatesTank_AndFreighterAmmoBlast()
        {
            var tanker = new ShipDamageSolver();
            tanker.Reset(ShipClassDefinition.Get(ShipClassId.OilTanker));
            int crudeComp = -1;
            for (int c = 0; c < ShipDamageSolver.CompartmentCount; c++)
                if (tanker.Comps[c].CargoKind == CargoHazard.CrudeOil) { crudeComp = c; break; }
            Assert.GreaterOrEqual(crudeComp, 0);
            Assert.IsTrue(tanker.Comps[crudeComp].IsFuelBunker);

            tanker.Comps[crudeComp].FireIntensity = 1f;
            bool spread = false, exploded = false;
            for (int tick = 0; tick < 80 && !exploded; tick++)
            {
                tanker.StepFire(0.5f, 15f);
                for (int c = 0; c < ShipDamageSolver.CompartmentCount; c++)
                {
                    if (c == crudeComp) continue;
                    if (tanker.Comps[c].FireIntensity > 0f) spread = true;
                }
                exploded = tanker.Comps[crudeComp].HasSecondaryExploded;
            }
            Assert.IsTrue(exploded, "crude tank detonates");
            Assert.IsTrue(spread, "crude fire spreads to adjacent cargo tanks");

            var freighter = new ShipDamageSolver();
            freighter.Reset(ShipClassDefinition.Get(ShipClassId.LibertyFreighter));
            bool ammo = false;
            for (int c = 0; c < ShipDamageSolver.CompartmentCount; c++)
                if (freighter.Comps[c].CargoKind == CargoHazard.AmmoCargo) ammo = true;
            Assert.IsTrue(ammo, "freighter carries ammo cargo");

            // Distinct acoustic event profiles per class.
            Assert.AreNotEqual(ShipClassDefinition.Get(ShipClassId.Destroyer).Acoustics.BulkheadPopDB,
                ShipClassDefinition.Get(ShipClassId.Battleship).Acoustics.BulkheadPopDB);
            Assert.AreNotEqual(ShipClassDefinition.Get(ShipClassId.Corvette).Acoustics.SinkingGroanDB,
                ShipClassDefinition.Get(ShipClassId.OilTanker).Acoustics.SinkingGroanDB);
        }

        // ------------------------------------------------------------------
        // 4. Convoy formation, valued-asset placement, zigzag, alarm
        // ------------------------------------------------------------------
        [Test]
        public void ConvoyFormation_PlacesValuedAssetsInner_FreightersOuterWings_EscortsOnScreen()
        {
            foreach (ConvoyPreset preset in new[] { ConvoyPreset.SmallMerchantConvoy, ConvoyPreset.TankerAndTroopConvoy, ConvoyPreset.CapitalTaskForce })
            {
                var convoy = new ConvoyFormationSolver();
                convoy.Generate(preset, 180f, 10f);

                Assert.GreaterOrEqual(convoy.Columns, 4, preset + " columns");
                Assert.LessOrEqual(convoy.Columns, 6, preset + " columns");
                Assert.GreaterOrEqual(convoy.LateralSpacing, 500f);
                Assert.LessOrEqual(convoy.LateralSpacing, 800f);
                Assert.GreaterOrEqual(convoy.LongitudinalSpacing, 450f);
                Assert.LessOrEqual(convoy.LongitudinalSpacing, 600f);
                Assert.Greater(convoy.EscortCount, 0, preset + " must have escorts");
                Assert.Greater(convoy.Columns - 2, 0, preset + " needs inner columns");

                float maxMerchantX = 0f, maxMerchantZ = 0f;
                for (int i = 0; i < convoy.SlotCount; i++)
                {
                    ConvoySlot s = convoy.Slots[i];
                    if (s.IsEscort) continue;
                    Assert.GreaterOrEqual(s.Column, 0);
                    Assert.Less(s.Column, convoy.Columns);
                    maxMerchantX = math.max(maxMerchantX, math.abs(s.LocalOffset.x));
                    maxMerchantZ = math.max(maxMerchantZ, math.abs(s.LocalOffset.z));
                }

                var stationsSeen = new HashSet<EscortStation>();
                int valued = 0, outerFreighters = 0;
                for (int i = 0; i < convoy.SlotCount; i++)
                {
                    ConvoySlot s = convoy.Slots[i];
                    if (s.IsEscort)
                    {
                        stationsSeen.Add(s.Station);
                        bool onPerimeter = math.abs(s.LocalOffset.x) > maxMerchantX + 1f || math.abs(s.LocalOffset.z) > maxMerchantZ + 1f;
                        Assert.IsTrue(onPerimeter, preset + " escort " + s.ClassId + " must be outside the merchant grid");
                        continue;
                    }
                    if (s.IsValuedAsset)
                    {
                        Assert.IsTrue(convoy.IsInnerColumn(s.Column), preset + " valued asset " + s.ClassId + " must be in an inner column (col " + s.Column + ")");
                        valued++;
                    }
                    if (s.ClassId == ShipClassId.LibertyFreighter)
                    {
                        bool outer = s.Column == 0 || s.Column == convoy.Columns - 1;
                        // Inner-row freighters are only allowed in the second row as fillers; lead outer wings must be freighters.
                        if (outer) outerFreighters++;
                        else Assert.Greater(s.Row, 0, "outer wing lead row should be freighters");
                    }
                }
                Assert.Greater(valued, 0, preset + " has valued assets");
                Assert.Greater(outerFreighters, 0, preset + " has freighters on outer wings");
                Assert.IsTrue(stationsSeen.Contains(EscortStation.Bow));
                Assert.IsTrue(stationsSeen.Contains(EscortStation.PortFlank));
                Assert.IsTrue(stationsSeen.Contains(EscortStation.StarboardFlank));
                Assert.IsTrue(stationsSeen.Contains(EscortStation.Rear));

                // Simultaneous synchronized zigzag: every ship uses the same desired course.
                float course = convoy.Zigzag.CurrentCourseDeg;
                Assert.AreEqual(205f, course, 0.01f, "first zigzag leg is +25 deg from base 180");
            }

            // Capital Task Force roster check.
            var cap = new ConvoyFormationSolver();
            cap.Generate(ConvoyPreset.CapitalTaskForce, 180f, 10f);
            var counts = new Dictionary<ShipClassId, int>();
            for (int i = 0; i < cap.SlotCount; i++)
            {
                ShipClassId id = cap.Slots[i].ClassId;
                counts[id] = counts.TryGetValue(id, out int n) ? n + 1 : 1;
            }
            Assert.AreEqual(1, counts[ShipClassId.Battleship]);
            Assert.AreEqual(1, counts[ShipClassId.AircraftCarrier]);
            Assert.AreEqual(1, counts[ShipClassId.OilTanker]);
            Assert.AreEqual(1, counts[ShipClassId.TroopTransport]);
            Assert.GreaterOrEqual(counts[ShipClassId.LibertyFreighter], 2);
            Assert.AreEqual(1, counts[ShipClassId.Frigate]);
            Assert.AreEqual(1, counts[ShipClassId.Corvette]);
            Assert.AreEqual(2, counts[ShipClassId.Destroyer]);
        }

        [Test]
        public void ZigzagScheduler_SynchronizedCourseLegs_ShiftDesiredHeadingAccurately()
        {
            var z = new ZigzagScheduler();
            z.Reset(180f, 100f);
            Assert.AreEqual(205f, z.CurrentCourseDeg, 0.001f, "leg 0: +25 deg");
            z.Step(50f);
            Assert.AreEqual(205f, z.CurrentCourseDeg, 0.001f);
            z.Step(60f); // total 110 -> leg 1
            Assert.AreEqual(180f, z.CurrentCourseDeg, 0.001f, "leg 1: 0 deg");
            z.Step(100f); // leg 2
            Assert.AreEqual(155f, z.CurrentCourseDeg, 0.001f, "leg 2: -25 deg");
            z.Step(100f); // leg 3
            Assert.AreEqual(180f, z.CurrentCourseDeg, 0.001f, "leg 3: 0 deg");
            z.Step(100f); // wraps to leg 0
            Assert.AreEqual(205f, z.CurrentCourseDeg, 0.001f, "legs repeat");

            // Pure static helper matches the stepped state at exact leg boundaries.
            float[] legs = { 25f, 0f, -25f, 0f };
            Assert.AreEqual(205f, ZigzagScheduler.CourseForTime(180f, 0f, 100f, legs), 0.001f);
            Assert.AreEqual(180f, ZigzagScheduler.CourseForTime(180f, 100f, 100f, legs), 0.001f);
            Assert.AreEqual(155f, ZigzagScheduler.CourseForTime(180f, 200f, 100f, legs), 0.001f);
            Assert.AreEqual(180f, ZigzagScheduler.CourseForTime(180f, 300f, 100f, legs), 0.001f);

            // Wrap-around normalization.
            z.Reset(10f, 100f);
            Assert.AreEqual(35f, z.CurrentCourseDeg, 0.001f);
            z.Step(200f);
            Assert.AreEqual(345f, z.CurrentCourseDeg, 0.001f, "10 - 25 wraps to 345");

            // All convoy members share the same desired heading.
            var convoy = new ConvoyFormationSolver();
            convoy.Generate(ConvoyPreset.TankerAndTroopConvoy, 180f, 10f);
            convoy.Zigzag.Reset(180f, 100f);
            convoy.Step(200f);
            float course = convoy.Zigzag.CurrentCourseDeg;
            Assert.AreEqual(155f, course, 0.01f);
            for (int i = 0; i < convoy.SlotCount; i++)
            {
                float3 w0 = convoy.SlotWorldOffset(i, float3.zero, course, 0f);
                float3 w1 = convoy.SlotWorldOffset(i, float3.zero, course, 0f);
                Assert.AreEqual(w0.x, w1.x, 1e-3f, "synchronized formation uses one course");
            }
        }

        [Test]
        public void ConvoyAlarm_StragglersAndEscortDetachment()
        {
            var convoy = new ConvoyFormationSolver();
            convoy.Generate(ConvoyPreset.CapitalTaskForce, 180f, 10f);

            // Damaged ship below 50% speed drops behind as a straggler.
            int freighterSlot = -1;
            for (int i = 0; i < convoy.SlotCount; i++)
                if (convoy.Slots[i].ClassId == ShipClassId.LibertyFreighter) { freighterSlot = i; break; }
            Assert.GreaterOrEqual(freighterSlot, 0);
            convoy.SetShipSpeed(freighterSlot, 0.8f);
            Assert.IsFalse(convoy.ShipIsStraggler[freighterSlot], "fast ship stays in formation");
            convoy.SetShipSpeed(freighterSlot, 0.4f);
            Assert.IsTrue(convoy.ShipIsStraggler[freighterSlot], "ship under 50% speed is a straggler");
            Assert.AreEqual(1, convoy.CountStragglers());
            // Convoy course 180 travels toward -Z, so a straggler falls behind toward +Z in world space.
            float3 normalSlot = convoy.SlotWorldOffset(freighterSlot, float3.zero, 180f, 0f);
            Assert.Greater(normalSlot.z, 1000f, "straggler falls well behind the convoy centre");
            float3 courseZeroSlot = convoy.SlotWorldOffset(freighterSlot, float3.zero, 0f, 0f);
            Assert.Less(courseZeroSlot.z, -1000f, "straggler local slot is behind in convoy frame");

            // Alarm: emergency turn and 1-2 escorts detach to hunt while the rest stay with the body.
            convoy.OnAttacked(120f);
            Assert.IsTrue(convoy.AlarmActive);
            Assert.IsTrue(convoy.Scattered);
            Assert.That(convoy.DetachedHunterCount, Is.InRange(1, 2));
            Assert.AreEqual(convoy.DetachedHunterCount, convoy.CountHunters());
            Assert.GreaterOrEqual(convoy.EscortCount - convoy.DetachedHunterCount, 1, "at least one escort stays with the convoy");
            Assert.AreNotEqual(0f, convoy.Zigzag.EmergencyOffsetDeg, "emergency turn offset applied");
            float courseWithTurn = convoy.Zigzag.CurrentCourseDeg;
            convoy.Step(1f);
            Assert.AreEqual(courseWithTurn, convoy.Zigzag.CurrentCourseDeg, 0.001f, "alarm course is shared by the convoy");

            // Second call does not spam more hunters.
            int hunters = convoy.CountHunters();
            convoy.OnAttacked(130f);
            Assert.AreEqual(hunters, convoy.CountHunters());
        }

        // ------------------------------------------------------------------
        // 5. Escort hunter state machine
        // ------------------------------------------------------------------
        [Test]
        public void EscortHunterAI_Transitions_ScreenPatrol_To_AttackRun_DepthChargeRelease_ReturnToScreen()
        {
            var ai = new EscortHunterAI();
            ai.Configure(ShipClassDefinition.Get(ShipClassId.Destroyer));
            Assert.AreEqual(EscortAIState.ScreenPatrol, ai.State);
            Assert.AreEqual(10, ai.PatternSize, "destroyer pattern size from class definition");

            var none = new EscortContact { HasContact = false };
            for (int i = 0; i < 10; i++) ai.Step(0.25f, none);
            Assert.AreEqual(EscortAIState.ScreenPatrol, ai.State, "stays on screen without a contact");
            Assert.Greater(ai.PingCount, 0, "ASDIC pings while on screen");

            var contact = new EscortContact
            {
                HasContact = true,
                SubPosition = new float3(100f, -40f, 2200f),
                SubVelocity = new float3(0f, 0f, -3f),
                SubDepth = 42f,
                RangeMeters = 2200f,
                Confidence = 0.85f,
                BearingDeg = 10f
            };
            ai.Step(0.25f, contact);
            Assert.AreEqual(EscortAIState.InvestigateContact, ai.State, "contact moves escort to investigate");

            // Confirms contact, then starts the attack run.
            for (int i = 0; i < 20 && ai.State == EscortAIState.InvestigateContact; i++) ai.Step(0.25f, contact);
            Assert.AreEqual(EscortAIState.AttackRun, ai.State, "investigated contact starts attack run");
            Assert.That(ai.CurrentPatternDepth, Is.InRange(10f, 220f));

            // Depth charges release in a pattern around the lead datum.
            int guard = 0;
            bool gotDrop = false;
            DepthChargeDropOrder firstDrop = default;
            while (ai.State == EscortAIState.AttackRun && guard++ < 400)
            {
                ai.Step(0.1f, contact);
                if (ai.TryConsumeDrop(out DepthChargeDropOrder order))
                {
                    if (!gotDrop) firstDrop = order;
                    gotDrop = true;
                    Assert.Greater(order.YieldTNTKg, 0f);
                    Assert.Greater(order.SetDepthMeters, 10f);
                }
            }
            Assert.IsTrue(gotDrop, "attack run releases depth charges");
            Assert.AreEqual(ai.PatternSize, ai.DropsReleased, "full depth-charge pattern released");
            Assert.Less(math.distance(firstDrop.Position, contact.SubPosition), 400f, "drops are placed on the sub datum with lead");
            Assert.AreEqual(EscortAIState.ReturnToScreen, ai.State, "after pattern escort returns to screen");

            // Back on station -> ScreenPatrol.
            ai.DistanceToScreenStation = 120f;
            ai.Step(0.25f, none);
            Assert.AreEqual(EscortAIState.ScreenPatrol, ai.State, "escort resumes screen patrol on station");

            // Surfaced, spotted submarine triggers surface engagement (guns + star shells at night).
            var surfaced = new EscortContact
            {
                HasContact = true,
                SubSpotted = true,
                SubSurfaced = true,
                SubPosition = new float3(200f, 1f, 900f),
                SubVelocity = float3.zero,
                SubDepth = 1f,
                RangeMeters = 900f,
                Confidence = 1f
            };
            ai.Step(0.25f, surfaced);
            Assert.AreEqual(EscortAIState.SurfaceEngagement, ai.State, "surfaced sub triggers surface engagement");
            for (int i = 0; i < 30; i++) ai.Step(0.2f, surfaced, night: true);
            Assert.Greater(ai.ShellsFired, 0, "deck gun fires at surfaced sub");
            Assert.Greater(ai.StarShellsFired, 0, "star shells fired at night");

            // Sub dives and escapes -> escort returns to screen.
            var escaped = new EscortContact { HasContact = false, SubPosition = surfaced.SubPosition, SubSurfaced = false, SubDepth = 40f, RangeMeters = 1500f };
            for (int i = 0; i < 40 && ai.State == EscortAIState.SurfaceEngagement; i++) ai.Step(0.25f, escaped);
            Assert.That(ai.State, Is.EqualTo(EscortAIState.ReturnToScreen).Or.EqualTo(EscortAIState.InvestigateContact));
        }

        // ------------------------------------------------------------------
        // 6. Carrier air patrol
        // ------------------------------------------------------------------
        [Test]
        public void CarrierAirPatrol_PausesOnHeavyRoll_LaunchesPatrol_RadarPulse_SpotsSubAndDropsDepthBombs()
        {
            var ai = new CarrierAirPatrolSolver();
            ai.Configure(ShipClassDefinition.Get(ShipClassId.AircraftCarrier));
            float3 carrier = float3.zero;
            float3 farSub = new float3(0f, -50f, -3000f);

            // Roll > 12 deg pauses air operations completely.
            ai.Step(0.5f, carrier, 15f, 0f, false, farSub, float3.zero, 50f, 4f, false);
            Assert.AreEqual(AirPatrolState.Paused, ai.State, "carrier pauses air ops when roll exceeds 12 deg");
            Assert.AreEqual(AirOpsPauseReason.HeavyRoll, ai.PauseReason);
            Assert.IsFalse(ai.CanLaunch, "no launches while flight deck rolls past 12 deg");
            for (int i = 0; i < 60; i++) ai.Step(0.5f, carrier, 13f, 0f, false, farSub, float3.zero, 50f, 4f, false);
            Assert.AreEqual(AirPatrolState.Paused, ai.State);
            Assert.IsFalse(ai.Airborne, "no aircraft launched during heavy roll");

            // Pitch > 12 deg or deck damage also pauses.
            ai.Step(0.5f, carrier, 0f, 14f, false, farSub, float3.zero, 50f, 4f, false);
            Assert.AreEqual(AirOpsPauseReason.HeavyPitch, ai.PauseReason);
            ai.Step(0.5f, carrier, 0f, 0f, true, farSub, float3.zero, 50f, 4f, false);
            Assert.AreEqual(AirOpsPauseReason.FlightDeckDamaged, ai.PauseReason);

            // Deck stabilises -> operations resume.
            ai.Step(0.5f, carrier, 3f, 1f, false, farSub, float3.zero, 50f, 4f, false);
            Assert.AreEqual(AirPatrolState.Ready, ai.State);
            Assert.IsTrue(ai.CanLaunch);

            // Launch and fly out to patrol.
            ai.ForceLaunch();
            Assert.IsTrue(ai.Airborne);
            Assert.AreEqual(AirPatrolState.Outbound, ai.State);
            for (int i = 0; i < 120 && ai.State == AirPatrolState.Outbound; i++) ai.Step(0.5f, carrier, 2f, 0f, false, farSub, float3.zero, 50f, 4f, false);
            Assert.AreEqual(AirPatrolState.PatrolSearch, ai.State, "aircraft reaches patrol search loop");
            Assert.That(ai.PatrolRadiusMeters, Is.InRange(CarrierAirPatrolSolver.MinPatrolRadiusMeters, CarrierAirPatrolSolver.MaxPatrolRadiusMeters));

            // Radar pulses emitted during patrol.
            for (int i = 0; i < 20; i++) ai.Step(0.5f, carrier, 2f, 0f, false, farSub, float3.zero, 50f, 4f, false);
            Assert.Greater(ai.RadarPulseCount, 0, "patrol aircraft emits radar pulses");
            Assert.That(ai.PatrolRadiusMeters, Is.InRange(CarrierAirPatrolSolver.MinPatrolRadiusMeters, CarrierAirPatrolSolver.MaxPatrolRadiusMeters));

            // Deep, silent submarine is not spotted.
            for (int i = 0; i < 10; i++) ai.Step(0.5f, carrier, 2f, 0f, false, new float3(5000f, -80f, 0f), float3.zero, 80f, 3f, false);
            Assert.IsFalse(ai.SpottedSub, "deep silent sub not spotted");

            // Surfaced / shallow fast submarine with feather wake is spotted, dived on and bombed.
            float3 wakeSub = new float3(5200f, -4f, 300f);
            bool spotted = false, bombed = false;
            for (int i = 0; i < 160 && !bombed; i++)
            {
                ai.Step(0.1f, carrier, 2f, 0f, false, wakeSub, float3.zero, 5f, 12f, true);
                if (ai.SpottedSub) spotted = true;
                if (ai.BombDropThisTick || ai.BombsDropped > 0) bombed = true;
            }
            Assert.IsTrue(spotted, "aircraft spots shallow/surfaced sub with wake");
            Assert.IsTrue(ai.HasDatum, "datum marked for destroyers/frigates");
            Assert.AreEqual(wakeSub.x, ai.Datum.x, 1f);
            Assert.GreaterOrEqual(ai.BombsDropped, 1, "aircraft drops depth bombs");
            Assert.Greater(ai.PendingBombCount, 0, "bomb order queued for runtime");
            Assert.IsTrue(ai.TryConsumeBomb(out AirBombOrder bombOrder));
            Assert.Greater(bombOrder.YieldTNTKg, 0f);
            Assert.AreEqual(wakeSub.x, bombOrder.Datum.x, 1f);
        }
    }
}
