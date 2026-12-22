using System.Collections.Generic;
using SubSim.Core;
using UnityEngine;

namespace SubSim.Runtime
{
    public sealed class ShipVisual
    {
        public GameObject Root;
        public GameObject BowHalf;
        public GameObject SternHalf;
        public readonly List<Transform> Turrets = new List<Transform>();
        public readonly List<Transform> BarrelPivots = new List<Transform>();
    }

    /// <summary>
    /// Builds distinct low-poly ship silhouettes (+Z bow, Y = 0 waterline) from Unity primitives for all 8 classes.
    /// Also builds pre-sliced BowHalf / SternHalf visuals with capped flat faces for dual-rigidbody spine-break sinking.
    /// </summary>
    public static class ProceduralShipBuilder
    {
        private static readonly Color MerchantHull = new Color(0.20f, 0.16f, 0.13f);
        private static readonly Color TankerHull = new Color(0.16f, 0.15f, 0.14f);
        private static readonly Color WarshipHull = new Color(0.34f, 0.38f, 0.41f);
        private static readonly Color DeckWood = new Color(0.33f, 0.26f, 0.19f);
        private static readonly Color DeckSteel = new Color(0.25f, 0.27f, 0.29f);
        private static readonly Color SuperLight = new Color(0.66f, 0.67f, 0.63f);
        private static readonly Color LinerWhite = new Color(0.84f, 0.84f, 0.80f);
        private static readonly Color FunnelDark = new Color(0.11f, 0.11f, 0.12f);
        private static readonly Color FunnelBand = new Color(0.62f, 0.12f, 0.10f);
        private static readonly Color GunMetal = new Color(0.20f, 0.22f, 0.23f);
        private static readonly Color FlightDeck = new Color(0.26f, 0.23f, 0.19f);
        private static readonly Color PlaneColor = new Color(0.30f, 0.36f, 0.42f);
        private static readonly Color DarkGrey = new Color(0.08f, 0.08f, 0.09f);

        public static ShipVisual Build(ShipClassDefinition def, Transform shipRoot)
        {
            var vis = new ShipVisual();
            var rootGo = new GameObject("Visual");
            rootGo.transform.SetParent(shipRoot, false);
            vis.Root = rootGo;

            float L = def.LengthMeters, B = def.BeamMeters, D = def.DraftMeters, F = def.FreeboardMeters;
            Color hullColor = def.Role == ShipClassRole.Escort || def.Role == ShipClassRole.Capital || def.Role == ShipClassRole.Carrier
                ? WarshipHull
                : (def.Id == ShipClassId.OilTanker ? TankerHull : MerchantHull);
            if (def.Role == ShipClassRole.Capital) hullColor = new Color(0.30f, 0.34f, 0.37f);
            if (def.Role == ShipClassRole.Carrier) hullColor = new Color(0.28f, 0.32f, 0.36f);

            BuildBaseHull(rootGo.transform, def, L, B, D, F, hullColor);

            switch (def.Id)
            {
                case ShipClassId.LibertyFreighter: BuildLiberty(rootGo.transform, L, B, D, F, hullColor); break;
                case ShipClassId.OilTanker: BuildOilTanker(rootGo.transform, L, B, D, F, hullColor); break;
                case ShipClassId.TroopTransport: BuildTroopTransport(rootGo.transform, L, B, D, F, hullColor); break;
                case ShipClassId.Corvette: BuildCorvette(rootGo.transform, L, B, D, F, hullColor, vis); break;
                case ShipClassId.Frigate: BuildFrigate(rootGo.transform, L, B, D, F, hullColor, vis); break;
                case ShipClassId.Destroyer: BuildDestroyer(rootGo.transform, L, B, D, F, hullColor, vis); break;
                case ShipClassId.Battleship: BuildBattleship(rootGo.transform, L, B, D, F, hullColor, vis); break;
                case ShipClassId.AircraftCarrier: BuildCarrier(rootGo.transform, L, B, D, F, hullColor, vis); break;
            }

            BuildHalves(def, shipRoot, vis, hullColor);
            vis.BowHalf.SetActive(false);
            vis.SternHalf.SetActive(false);
            return vis;
        }

        // ------------------------------------------------------------------
        // Primitive helpers
        // ------------------------------------------------------------------
        private static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Color color)
        {
            return Tweak.Primitive(PrimitiveType.Cube, parent, name, pos, size, color, true);
        }

        private static GameObject Cyl(Transform parent, string name, Vector3 pos, float diameter, float height, Color color)
        {
            return Tweak.Primitive(PrimitiveType.Cylinder, parent, name, pos, new Vector3(diameter, height * 0.5f, diameter), color, true);
        }

        private static GameObject Sphere(Transform parent, string name, Vector3 pos, Vector3 size, Color color)
        {
            return Tweak.Primitive(PrimitiveType.Sphere, parent, name, pos, size, color, true);
        }

        private static void Barrel(Transform parent, Vector3 pos, float length, float diameter, float pitchUpDeg = 3f)
        {
            var b = Cyl(parent, "Barrel", pos + new Vector3(0f, 0f, length * 0.45f), diameter, length, GunMetal);
            b.transform.localRotation = Quaternion.Euler(-90f + pitchUpDeg, 0f, 0f);
            b.transform.localPosition = pos + new Vector3(0f, Mathf.Sin(pitchUpDeg * Mathf.Deg2Rad) * length * 0.45f, Mathf.Cos(pitchUpDeg * Mathf.Deg2Rad) * length * 0.45f);
        }

        private static Transform MakeTurret(Transform parent, ShipVisual vis, int index, Vector3 pos, float baseDiam, float baseHeight, int barrels, float barrelLen, float barrelDiam)
        {
            var t = new GameObject("Turret_" + index);
            t.transform.SetParent(parent, false);
            t.transform.localPosition = pos;
            Cyl(t.transform, "TurretBase", new Vector3(0f, baseHeight * 0.5f, 0f), baseDiam, baseHeight, SuperLight);
            if (barrels == 1)
            {
                Barrel(t.transform, new Vector3(0f, baseHeight * 0.7f, baseDiam * 0.25f), barrelLen, barrelDiam);
            }
            else
            {
                float spacing = baseDiam * 0.18f;
                for (int i = 0; i < barrels; i++)
                {
                    float x = (i - (barrels - 1) * 0.5f) * spacing;
                    Barrel(t.transform, new Vector3(x, baseHeight * 0.7f, baseDiam * 0.25f), barrelLen, barrelDiam);
                }
            }
            vis.Turrets.Add(t.transform);
            return t.transform;
        }

        private static void Mast(Transform parent, float x, float z, float deckY, float height, float diameter = 0.45f, bool radar = false)
        {
            Cyl(parent, "Mast", new Vector3(x, deckY + height * 0.5f, z), diameter, height, DarkGrey);
            if (radar)
            {
                Box(parent, "RadarYard", new Vector3(x, deckY + height * 0.82f, z), new Vector3(3.2f, 0.35f, 0.4f), DarkGrey);
                Box(parent, "RadarAntenna", new Vector3(x, deckY + height * 0.95f, z), new Vector3(1.8f, 0.9f, 0.25f), SuperLight);
            }
        }

        private static void Funnel(Transform parent, float x, float z, float deckY, float radius, float height, bool band = true)
        {
            Cyl(parent, "Funnel", new Vector3(x, deckY + height * 0.5f, z), radius * 2f, height, FunnelDark);
            if (band)
                Cyl(parent, "FunnelBand", new Vector3(x, deckY + height * 0.78f, z), radius * 2.05f, height * 0.14f, FunnelBand);
        }

        // ------------------------------------------------------------------
        // Common base hull
        // ------------------------------------------------------------------
        private static void BuildBaseHull(Transform parent, ShipClassDefinition def, float L, float B, float D, float F, Color hullColor)
        {
            bool steelDeck = def.Role != ShipClassRole.Merchant || def.Id == ShipClassId.OilTanker;
            Color deck = steelDeck ? DeckSteel : DeckWood;
            float yMid = (F - D) * 0.5f;
            float h = F + D;
            var hull = new GameObject("Hull");
            hull.transform.SetParent(parent, false);
            Box(hull.transform, "HullMain", new Vector3(0f, yMid, 0f), new Vector3(B * 0.92f, h, L * 0.84f), hullColor);
            Box(hull.transform, "HullBowShoulder", new Vector3(0f, yMid, L * 0.44f), new Vector3(B * 0.66f, h, L * 0.10f), hullColor);
            Box(hull.transform, "HullBowTip", new Vector3(0f, yMid + h * 0.03f, L * 0.485f), new Vector3(B * 0.34f, h * 0.96f, L * 0.05f), hullColor);
            Box(hull.transform, "HullStern", new Vector3(0f, yMid, -L * 0.455f), new Vector3(B * 0.22f, h, L * 0.09f), hullColor);
            Box(hull.transform, "Deck", new Vector3(0f, F + 0.12f, 0f), new Vector3(B * 0.90f, 0.28f, L * 0.86f), deck);
            Box(hull.transform, "WaterlineBoot", new Vector3(0f, 0.02f, 0f), new Vector3(B * 0.93f, 0.35f, L * 0.85f), FunnelBand);
        }

        // ------------------------------------------------------------------
        // 1. Liberty Freighter: cargo holds, 3 masts/derricks, central bridge + funnel
        // ------------------------------------------------------------------
        private static void BuildLiberty(Transform p, float L, float B, float D, float F, Color hullColor)
        {
            // Cargo hatches / booms.
            for (int i = 0; i < 5; i++)
            {
                float z = Mathf.Lerp(-L * 0.36f, L * 0.36f, i / 4f);
                if (Mathf.Abs(z) < L * 0.08f) continue;
                Box(p, "Hatch_" + i, new Vector3(0f, F + 0.75f, z), new Vector3(B * 0.46f, 1.0f, L * 0.07f), new Color(0.24f, 0.22f, 0.19f));
            }
            float[] mastZ = { L * 0.34f, L * 0.02f, -L * 0.33f };
            for (int i = 0; i < mastZ.Length; i++)
            {
                Mast(p, 0f, mastZ[i], F, 15f, 0.5f);
                Box(p, "Derrick_" + i, new Vector3(B * 0.18f, F + 9f, mastZ[i] + 2.5f), new Vector3(0.35f, 0.35f, 9f), DarkGrey).transform.localRotation = Quaternion.Euler(22f, 0f, 0f);
                Box(p, "DerrickB_" + i, new Vector3(-B * 0.18f, F + 9f, mastZ[i] - 2.5f), new Vector3(0.35f, 0.35f, 9f), DarkGrey).transform.localRotation = Quaternion.Euler(-22f, 0f, 0f);
            }
            // Central bridge + funnel.
            Box(p, "Bridge", new Vector3(0f, F + 4.5f, -L * 0.08f), new Vector3(B * 0.52f, 8f, L * 0.08f), SuperLight);
            Box(p, "BridgeWing", new Vector3(0f, F + 7.4f, -L * 0.08f), new Vector3(B * 0.80f, 1.0f, L * 0.035f), SuperLight);
            Funnel(p, 0f, -L * 0.135f, F + 8.4f, 1.6f, 7f);
            Box(p, "Lifeboat", new Vector3(B * 0.33f, F + 3.4f, -L * 0.06f), new Vector3(1.4f, 1.2f, 5f), new Color(0.85f, 0.82f, 0.72f));
            Box(p, "Lifeboat2", new Vector3(-B * 0.33f, F + 3.4f, -L * 0.06f), new Vector3(1.4f, 1.2f, 5f), new Color(0.85f, 0.82f, 0.72f));
            Box(p, "SternGun", new Vector3(0f, F + 1.3f, -L * 0.41f), new Vector3(2.2f, 1.6f, 2.2f), SuperLight);
            Barrel(p, new Vector3(0f, F + 1.8f, -L * 0.40f), 4.5f, 0.35f);
        }

        // ------------------------------------------------------------------
        // 2. Oil Tanker: long low deck, pipe manifold spine, forward bridgehouse, aft engine house + funnel
        // ------------------------------------------------------------------
        private static void BuildOilTanker(Transform p, float L, float B, float D, float F, Color hullColor)
        {
            // Pipe manifold spine along the centre deck.
            Box(p, "PipeManifold", new Vector3(0f, F + 0.7f, 0f), new Vector3(1.2f, 0.8f, L * 0.52f), new Color(0.45f, 0.32f, 0.20f));
            Box(p, "PipeManifoldB", new Vector3(B * 0.14f, F + 0.6f, 0f), new Vector3(0.7f, 0.5f, L * 0.52f), new Color(0.40f, 0.28f, 0.18f));
            Box(p, "PipeManifoldC", new Vector3(-B * 0.14f, F + 0.6f, 0f), new Vector3(0.7f, 0.5f, L * 0.52f), new Color(0.40f, 0.28f, 0.18f));
            for (int i = 0; i < 5; i++)
            {
                float z = Mathf.Lerp(-L * 0.20f, L * 0.20f, i / 4f);
                Cyl(p, "TankHatch_" + i, new Vector3(0f, F + 1.3f, z), 1.4f, 0.8f, DarkGrey);
                Box(p, "Catwalk_" + i, new Vector3(0f, F + 1.0f, z), new Vector3(B * 0.76f, 0.18f, 0.8f), DarkGrey);
            }
            // Forward bridgehouse.
            Box(p, "BridgeHouse", new Vector3(0f, F + 4.0f, L * 0.33f), new Vector3(B * 0.56f, 8f, L * 0.09f), SuperLight);
            Box(p, "BridgeWing", new Vector3(0f, F + 7.4f, L * 0.33f), new Vector3(B * 0.82f, 1.0f, L * 0.035f), SuperLight);
            Mast(p, 0f, L * 0.33f, F + 8f, 9f, 0.4f);
            // Aft engine superstructure + funnel.
            Box(p, "EngineHouse", new Vector3(0f, F + 3.2f, -L * 0.34f), new Vector3(B * 0.58f, 6.2f, L * 0.10f), SuperLight);
            Funnel(p, 0f, -L * 0.36f, F + 6.2f, 1.7f, 7.5f);
            Box(p, "AftDeckHouse", new Vector3(0f, F + 2.4f, -L * 0.42f), new Vector3(B * 0.38f, 4.6f, L * 0.05f), SuperLight);
            Box(p, "Lifeboat", new Vector3(B * 0.34f, F + 3.2f, -L * 0.31f), new Vector3(1.4f, 1.2f, 5f), new Color(0.85f, 0.82f, 0.72f));
            Box(p, "Lifeboat2", new Vector3(-B * 0.34f, F + 3.2f, -L * 0.31f), new Vector3(1.4f, 1.2f, 5f), new Color(0.85f, 0.82f, 0.72f));
            Box(p, "SternGun", new Vector3(0f, F + 1.2f, -L * 0.44f), new Vector3(2.2f, 1.5f, 2.2f), SuperLight);
            Barrel(p, new Vector3(0f, F + 1.7f, -L * 0.43f), 4.5f, 0.35f);
        }

        // ------------------------------------------------------------------
        // 3. Troop Transport: tall multi-deck liner superstructure, twin funnels, rows of lifeboats
        // ------------------------------------------------------------------
        private static void BuildTroopTransport(Transform p, float L, float B, float D, float F, Color hullColor)
        {
            float deckBase = F;
            // Stacked superstructure decks (white/grey liner).
            Box(p, "SuperDeck1", new Vector3(0f, deckBase + 3f, -L * 0.02f), new Vector3(B * 0.74f, 5f, L * 0.56f), LinerWhite);
            Box(p, "SuperDeck2", new Vector3(0f, deckBase + 7f, -L * 0.03f), new Vector3(B * 0.64f, 4f, L * 0.46f), LinerWhite);
            Box(p, "SuperDeck3", new Vector3(0f, deckBase + 10.5f, -L * 0.05f), new Vector3(B * 0.50f, 3.4f, L * 0.30f), LinerWhite);
            Box(p, "Bridge", new Vector3(0f, deckBase + 13.6f, L * 0.06f), new Vector3(B * 0.44f, 3.0f, L * 0.08f), SuperLight);
            Box(p, "BridgeRoof", new Vector3(0f, deckBase + 15.2f, L * 0.06f), new Vector3(B * 0.56f, 0.4f, L * 0.06f), SuperLight);

            // Twin funnels.
            Funnel(p, 0f, -L * 0.13f, deckBase + 12.2f, 2.2f, 11f);
            Funnel(p, 0f, -L * 0.21f, deckBase + 12.2f, 2.2f, 11f);
            Mast(p, 0f, L * 0.28f, deckBase + 1f, 14f, 0.45f);
            Mast(p, 0f, -L * 0.30f, deckBase + 1f, 12f, 0.4f);

            // Rows of deck lifeboats on both sides (2 decks x 6 boats).
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 6; i++)
                {
                    float z = Mathf.Lerp(-L * 0.23f, L * 0.19f, i / 5f);
                    Box(p, "LifeboatA", new Vector3(side * B * 0.39f, deckBase + 2.0f, z), new Vector3(1.6f, 1.3f, 6.5f), new Color(0.90f, 0.86f, 0.74f));
                    if (i % 2 == 0)
                        Box(p, "LifeboatB", new Vector3(side * B * 0.34f, deckBase + 6.0f, z), new Vector3(1.5f, 1.2f, 6f), new Color(0.90f, 0.86f, 0.74f));
                }
            }
            // Cargo kingposts forward and aft.
            for (int i = 0; i < 2; i++)
            {
                float z = i == 0 ? L * 0.38f : -L * 0.39f;
                Cyl(p, "Kingpost", new Vector3(0f, deckBase + 4f, z), 0.6f, 8f, DarkGrey);
                Box(p, "Derrick", new Vector3(B * 0.12f, deckBase + 5.5f, z), new Vector3(0.35f, 0.35f, 8f), DarkGrey).transform.localRotation = Quaternion.Euler(20f, 0f, 0f);
            }
            Box(p, "SternGun", new Vector3(0f, F + 1.3f, -L * 0.43f), new Vector3(2.6f, 1.8f, 2.6f), SuperLight);
            Barrel(p, new Vector3(0f, F + 1.9f, -L * 0.42f), 5f, 0.4f);
        }

        // ------------------------------------------------------------------
        // 4. Corvette: short wide-bow escort, single forward gun, bridge, depth charge racks at stern
        // ------------------------------------------------------------------
        private static void BuildCorvette(Transform p, float L, float B, float D, float F, Color hullColor, ShipVisual vis)
        {
            Box(p, "FlaredBow", new Vector3(0f, F * 0.55f, L * 0.40f), new Vector3(B * 0.72f, F + D * 0.5f, L * 0.16f), hullColor);
            Box(p, "Bridge", new Vector3(0f, F + 2.8f, L * 0.03f), new Vector3(B * 0.62f, 4.4f, L * 0.16f), SuperLight);
            Box(p, "BridgeTop", new Vector3(0f, F + 5.4f, L * 0.05f), new Vector3(B * 0.42f, 1.2f, L * 0.08f), SuperLight);
            Mast(p, 0f, L * 0.04f, F + 6f, 9f, 0.35f, true);
            Funnel(p, 0f, -L * 0.08f, F + 1.6f, 1.0f, 4.5f);
            Box(p, "AftHouse", new Vector3(0f, F + 1.5f, -L * 0.24f), new Vector3(B * 0.46f, 2.6f, L * 0.16f), SuperLight);
            // Single forward gun on raised bandstand.
            Cyl(p, "GunBandstand", new Vector3(0f, F + 0.9f, L * 0.27f), 2.4f, 1.2f, SuperLight);
            MakeTurret(p, vis, 0, new Vector3(0f, F + 1.5f, L * 0.27f), 2.2f, 1.5f, 1, 4.6f, 0.32f);
            // Depth charge racks at stern.
            for (int side = -1; side <= 1; side += 2)
            {
                Box(p, "DCRack", new Vector3(side * B * 0.24f, F + 0.85f, -L * 0.425f), new Vector3(0.9f, 0.8f, L * 0.07f), DarkGrey).transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);
                for (int i = 0; i < 3; i++)
                    Cyl(p, "DCBarrel", new Vector3(side * B * 0.24f, F + 1.2f, -L * 0.44f + i * 1.3f), 0.75f, 1.1f, new Color(0.18f, 0.20f, 0.18f));
            }
            Box(p, "Stern", new Vector3(0f, F * 0.55f, -L * 0.46f), new Vector3(B * 0.5f, F * 0.8f + D * 0.3f, L * 0.04f), hullColor);
        }

        // ------------------------------------------------------------------
        // 5. Frigate: longer flared bow, twin funnels/superstructure, forward/aft guns, depth charge throwers
        // ------------------------------------------------------------------
        private static void BuildFrigate(Transform p, float L, float B, float D, float F, Color hullColor, ShipVisual vis)
        {
            Box(p, "FlaredBow", new Vector3(0f, F * 0.6f, L * 0.40f), new Vector3(B * 0.74f, F + D * 0.45f, L * 0.15f), hullColor);
            Box(p, "ForeHouse", new Vector3(0f, F + 2.6f, L * 0.24f), new Vector3(B * 0.56f, 4.0f, L * 0.12f), SuperLight);
            Box(p, "Bridge", new Vector3(0f, F + 3.4f, L * 0.04f), new Vector3(B * 0.62f, 5.2f, L * 0.17f), SuperLight);
            Box(p, "BridgeTop", new Vector3(0f, F + 6.5f, L * 0.06f), new Vector3(B * 0.44f, 1.4f, L * 0.09f), SuperLight);
            Mast(p, 0f, L * 0.05f, F + 7.2f, 11f, 0.35f, true);
            Funnel(p, 0f, -L * 0.04f, F + 1.8f, 1.15f, 5.2f);
            Funnel(p, 0f, -L * 0.14f, F + 1.8f, 1.15f, 5.2f);
            Box(p, "AftHouse", new Vector3(0f, F + 1.9f, -L * 0.26f), new Vector3(B * 0.52f, 3.4f, L * 0.20f), SuperLight);
            // Forward gun on bandstand + aft gun.
            Cyl(p, "GunBandstandF", new Vector3(0f, F + 1.0f, L * 0.33f), 2.8f, 1.4f, SuperLight);
            MakeTurret(p, vis, 0, new Vector3(0f, F + 1.8f, L * 0.33f), 2.6f, 1.7f, 1, 5.2f, 0.36f);
            MakeTurret(p, vis, 1, new Vector3(0f, F + 3.5f, -L * 0.34f), 2.6f, 1.7f, 1, 5.2f, 0.36f);
            // Depth charge throwers at stern sides.
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 2; i++)
                {
                    Cyl(p, "DCThrower", new Vector3(side * B * 0.36f, F + 1.5f, -L * 0.30f - i * L * 0.03f), 0.9f, 1.1f, DarkGrey).transform.localRotation = Quaternion.Euler(0f, 0f, side * 35f);
                }
                Box(p, "DCRack", new Vector3(side * B * 0.22f, F + 0.9f, -L * 0.43f), new Vector3(1.0f, 0.8f, L * 0.06f), DarkGrey);
            }
        }

        // ------------------------------------------------------------------
        // 6. Destroyer: sleek fast hull, raked bow, 3 rotating main turrets, torpedo tubes, twin funnels, stern DC racks
        // ------------------------------------------------------------------
        private static void BuildDestroyer(Transform p, float L, float B, float D, float F, Color hullColor, ShipVisual vis)
        {
            // Raked bow wedge.
            var bow = Box(p, "RakedBow", new Vector3(0f, F * 0.55f, L * 0.40f), new Vector3(B * 0.70f, F + D * 0.35f, L * 0.18f), hullColor);
            bow.transform.localRotation = Quaternion.Euler(-7f, 0f, 0f);
            Box(p, "Bridge", new Vector3(0f, F + 2.9f, L * 0.11f), new Vector3(B * 0.60f, 4.2f, L * 0.12f), SuperLight);
            Box(p, "BridgeTop", new Vector3(0f, F + 5.4f, L * 0.12f), new Vector3(B * 0.44f, 1.2f, L * 0.07f), SuperLight);
            Mast(p, 0f, L * 0.115f, F + 6f, 12.5f, 0.35f, true);
            Funnel(p, 0f, L * 0.01f, F + 1.9f, 1.15f, 5.4f);
            Funnel(p, 0f, -L * 0.10f, F + 1.9f, 1.15f, 5.4f);
            Box(p, "AftDeckHouse", new Vector3(0f, F + 1.4f, -L * 0.19f), new Vector3(B * 0.52f, 2.6f, L * 0.17f), SuperLight);
            // Torpedo tubes midships (two sets of 4).
            for (int set = 0; set < 2; set++)
            {
                float z = -L * 0.015f - set * L * 0.045f;
                for (int i = 0; i < 4; i++)
                {
                    float x = (i - 1.5f) * 0.75f;
                    var tube = Cyl(p, "TorpedoTube", new Vector3(x, F + 1.0f, z), 0.55f, 5.5f, GunMetal);
                    tube.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                }
            }
            // 3 rotating main gun turrets (two forward, one aft).
            MakeTurret(p, vis, 0, new Vector3(0f, F + 1.4f, L * 0.32f), 2.7f, 1.7f, 2, 5.4f, 0.30f);
            MakeTurret(p, vis, 1, new Vector3(0f, F + 2.4f, L * 0.22f), 2.7f, 1.7f, 2, 5.4f, 0.30f);
            MakeTurret(p, vis, 2, new Vector3(0f, F + 1.6f, -L * 0.32f), 2.7f, 1.7f, 2, 5.4f, 0.30f);
            // Stern depth charge racks.
            for (int side = -1; side <= 1; side += 2)
            {
                Box(p, "DCRack", new Vector3(side * B * 0.25f, F + 0.9f, -L * 0.425f), new Vector3(1.0f, 0.8f, L * 0.06f), DarkGrey).transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);
                for (int i = 0; i < 3; i++)
                    Cyl(p, "DCBarrel", new Vector3(side * B * 0.25f, F + 1.25f, -L * 0.445f + i * 1.2f), 0.75f, 1.1f, new Color(0.17f, 0.19f, 0.17f));
            }
        }

        // ------------------------------------------------------------------
        // 7. Battleship: massive wide hull, armored citadel, tall pagoda mast, 3 large main turrets, secondary turrets
        // ------------------------------------------------------------------
        private static void BuildBattleship(Transform p, float L, float B, float D, float F, Color hullColor, ShipVisual vis)
        {
            Box(p, "Bulge", new Vector3(0f, (F - D) * 0.5f, 0f), new Vector3(B * 1.0f, F + D * 0.8f, L * 0.62f), hullColor);
            // Armored citadel.
            Box(p, "Citadel", new Vector3(0f, F + 3.2f, -L * 0.02f), new Vector3(B * 0.70f, 6.4f, L * 0.42f), new Color(0.28f, 0.31f, 0.33f));
            Box(p, "CitadelDeck", new Vector3(0f, F + 6.6f, -L * 0.02f), new Vector3(B * 0.66f, 0.5f, L * 0.38f), DeckSteel);
            // Tall pagoda / bridge tower with radar mast.
            Box(p, "Pagoda1", new Vector3(0f, F + 3.8f, L * 0.06f), new Vector3(B * 0.42f, 6.0f, L * 0.14f), SuperLight);
            Box(p, "Pagoda2", new Vector3(0f, F + 8.3f, L * 0.07f), new Vector3(B * 0.30f, 3.4f, L * 0.09f), SuperLight);
            Box(p, "Pagoda3", new Vector3(0f, F + 11.4f, L * 0.075f), new Vector3(B * 0.18f, 2.8f, L * 0.055f), SuperLight);
            Mast(p, 0f, L * 0.08f, F + 12.8f, 15f, 0.55f, true);
            // Two funnels.
            Funnel(p, 0f, -L * 0.10f, F + 6.6f, 2.3f, 9f);
            Funnel(p, 0f, -L * 0.17f, F + 6.6f, 2.3f, 9f);
            // Three large main gun turrets (two forward, one aft) with rotating barrels.
            MakeTurret(p, vis, 0, new Vector3(0f, F + 1.9f, L * 0.33f), 6.0f, 2.6f, 3, 12f, 0.65f);
            MakeTurret(p, vis, 1, new Vector3(0f, F + 4.8f, L * 0.23f), 6.0f, 2.6f, 3, 12f, 0.65f);
            MakeTurret(p, vis, 2, new Vector3(0f, F + 1.9f, -L * 0.30f), 6.0f, 2.6f, 3, 12f, 0.65f);
            // Secondary turrets along the citadel sides.
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    float z = Mathf.Lerp(-L * 0.15f, L * 0.12f, i / 2f);
                    MakeTurret(p, vis, 3 + (side > 0 ? 3 : 0) + i, new Vector3(side * B * 0.36f, F + 7.0f, z), 2.0f, 1.2f, 1, 4.5f, 0.28f);
                }
            }
            // Stern aircraft crane / boat deck.
            Box(p, "SternDeckHouse", new Vector3(0f, F + 1.6f, -L * 0.40f), new Vector3(B * 0.42f, 3.0f, L * 0.08f), SuperLight);
        }

        // ------------------------------------------------------------------
        // 8. Aircraft Carrier: wide overhanging flat flight deck, starboard island + radar mast, parked aircraft
        // ------------------------------------------------------------------
        private static void BuildCarrier(Transform p, float L, float B, float D, float F, Color hullColor, ShipVisual vis)
        {
            // Wide flat overhanging flight deck.
            float deckY = F + 1.0f;
            Box(p, "FlightDeck", new Vector3(0f, deckY, 0f), new Vector3(B * 1.45f, 1.1f, L * 0.98f), FlightDeck);
            Box(p, "FlightDeckEdge", new Vector3(0f, deckY + 0.55f, 0f), new Vector3(B * 1.47f, 0.25f, L * 0.99f), new Color(0.20f, 0.19f, 0.17f));
            // Deck gallery / supports under the overhang.
            for (int side = -1; side <= 1; side += 2)
            {
                Box(p, "DeckGallery", new Vector3(side * B * 0.62f, F - 0.6f, 0f), new Vector3(B * 0.22f, 2.0f, L * 0.72f), new Color(0.22f, 0.24f, 0.26f));
            }
            // Hull sides below flight deck.
            Box(p, "HangarWall", new Vector3(0f, F * 0.45f, 0f), new Vector3(B * 0.92f, F * 0.9f, L * 0.84f), hullColor);

            // Starboard island superstructure + radar mast + funnel.
            float ix = B * 0.40f;
            float iz = L * 0.05f;
            Box(p, "Island", new Vector3(ix, deckY + 5.0f, iz), new Vector3(5.5f, 11f, L * 0.13f), SuperLight);
            Box(p, "IslandBridge", new Vector3(ix, deckY + 11.0f, iz + L * 0.01f), new Vector3(6.5f, 2.2f, L * 0.06f), SuperLight);
            Funnel(p, ix, iz - L * 0.035f, deckY + 10.5f, 1.5f, 6.5f);
            Mast(p, ix, iz + L * 0.015f, deckY + 12.0f, 14f, 0.45f, true);
            // Parked low-poly aircraft silhouettes on the flight deck.
            Plane(p, new Vector3(-B * 0.30f, deckY + 1.4f, L * 0.20f), 0f);
            Plane(p, new Vector3(-B * 0.30f, deckY + 1.4f, L * 0.08f), 0f);
            Plane(p, new Vector3(-B * 0.30f, deckY + 1.4f, -L * 0.04f), 0f);
            Plane(p, new Vector3(-B * 0.30f, deckY + 1.4f, -L * 0.16f), 0f);
            Plane(p, new Vector3(B * 0.05f, deckY + 1.4f, -L * 0.14f), 0f);
            Plane(p, new Vector3(B * 0.05f, deckY + 1.4f, -L * 0.26f), 0f);
            Plane(p, new Vector3(-B * 0.05f, deckY + 1.4f, L * 0.33f), 180f);
            // Deck markings (dark strips).
            Box(p, "DeckStripe", new Vector3(0f, deckY + 0.62f, 0f), new Vector3(1.2f, 0.06f, L * 0.88f), new Color(0.86f, 0.84f, 0.74f));
            _ = vis;
        }

        private static void Plane(Transform parent, Vector3 pos, float yawDeg)
        {
            var plane = new GameObject("ParkedPlane");
            plane.transform.SetParent(parent, false);
            plane.transform.localPosition = pos;
            plane.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);
            Box(plane.transform, "Fuselage", Vector3.zero, new Vector3(1.1f, 0.9f, 6.5f), PlaneColor);
            Box(plane.transform, "Wings", new Vector3(0f, 0.35f, 0.4f), new Vector3(8.5f, 0.18f, 1.7f), PlaneColor);
            Box(plane.transform, "Tailplane", new Vector3(0f, 0.4f, -3f), new Vector3(3.2f, 0.15f, 0.9f), PlaneColor);
            Box(plane.transform, "Fin", new Vector3(0f, 1.0f, -3f), new Vector3(0.18f, 1.4f, 1.0f), PlaneColor);
            Box(plane.transform, "Canopy", new Vector3(0f, 0.7f, 1.2f), new Vector3(0.7f, 0.5f, 1.5f), DarkGrey);
        }

        // ------------------------------------------------------------------
        // Pre-sliced BowHalf / SternHalf with capped fracture faces
        // ------------------------------------------------------------------
        private static void BuildHalves(ShipClassDefinition def, Transform shipRoot, ShipVisual vis, Color hullColor)
        {
            float L = def.LengthMeters, B = def.BeamMeters, D = def.DraftMeters, F = def.FreeboardMeters;
            float yMid = (F - D) * 0.5f;
            float h = F + D;
            Color deck = def.Role == ShipClassRole.Merchant && def.Id != ShipClassId.OilTanker ? DeckWood : DeckSteel;

            // Bow half (+Z half): flat capped fracture face at z = 0.
            var bow = new GameObject("BowHalf");
            bow.transform.SetParent(shipRoot, false);
            Box(bow.transform, "BowHull", new Vector3(0f, yMid, L * 0.235f), new Vector3(B * 0.92f, h, L * 0.47f), hullColor);
            Box(bow.transform, "BowDeck", new Vector3(0f, F + 0.12f, L * 0.235f), new Vector3(B * 0.90f, 0.28f, L * 0.47f), deck);
            Box(bow.transform, "BowTip", new Vector3(0f, yMid + h * 0.03f, L * 0.485f), new Vector3(B * 0.34f, h * 0.9f, L * 0.05f), hullColor);
            Box(bow.transform, "FractureFaceBow", new Vector3(0f, yMid, 0.02f), new Vector3(B * 0.92f, h, 0.18f), new Color(0.10f, 0.09f, 0.08f));
            if (def.HasFlightDeck)
                Box(bow.transform, "BowDeck", new Vector3(0f, F + 1.0f, L * 0.24f), new Vector3(B * 1.45f, 1.1f, L * 0.49f), FlightDeck);
            else if (def.Id == ShipClassId.TroopTransport || def.Id == ShipClassId.LibertyFreighter || def.Id == ShipClassId.OilTanker)
                Box(bow.transform, "BowHouse", new Vector3(0f, F + 3.2f, L * 0.26f), new Vector3(B * 0.48f, 5.5f, L * 0.12f), SuperLight);
            else
                Box(bow.transform, "BowHouse", new Vector3(0f, F + 2.6f, L * 0.20f), new Vector3(B * 0.52f, 4.5f, L * 0.12f), SuperLight);
            vis.BowHalf = bow;

            // Stern half (-Z half): flat capped fracture face at z = 0.
            var stern = new GameObject("SternHalf");
            stern.transform.SetParent(shipRoot, false);
            Box(stern.transform, "SternHull", new Vector3(0f, yMid, -L * 0.235f), new Vector3(B * 0.92f, h, L * 0.47f), hullColor);
            Box(stern.transform, "SternDeck", new Vector3(0f, F + 0.12f, -L * 0.235f), new Vector3(B * 0.90f, 0.28f, L * 0.47f), deck);
            Box(stern.transform, "SternTail", new Vector3(0f, yMid, -L * 0.485f), new Vector3(B * 0.3f, h * 0.85f, L * 0.05f), hullColor);
            Box(stern.transform, "FractureFaceStern", new Vector3(0f, yMid, -0.02f), new Vector3(B * 0.92f, h, 0.18f), new Color(0.10f, 0.09f, 0.08f));
            if (def.HasFlightDeck)
                Box(stern.transform, "SternDeck", new Vector3(0f, F + 1.0f, -L * 0.24f), new Vector3(B * 1.45f, 1.1f, L * 0.49f), FlightDeck);
            Box(stern.transform, "SternHouse", new Vector3(0f, F + 2.6f, -L * 0.26f), new Vector3(B * 0.50f, 4.5f, L * 0.16f), SuperLight);
            Cyl(stern.transform, "SternFunnel", new Vector3(0f, F + 7.5f, -L * 0.31f), 2.4f, 6f, FunnelDark);
            vis.SternHalf = stern;
        }
    }
}
