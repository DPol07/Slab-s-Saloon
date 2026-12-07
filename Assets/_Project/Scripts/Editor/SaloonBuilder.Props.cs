using SlabsSaloon.Environment;
using SlabsSaloon.Table;
using UnityEngine;
using static SlabsSaloon.EditorTools.BuildKit;

namespace SlabsSaloon.EditorTools
{
    public static partial class SaloonBuilder
    {
        const float TableTopY = 0.795f;
        const float FeltY = 0.81f;
        const float SeatRadius = 2.42f;

        // ================================================================== Centre card table

        static CardTable BuildCardTable(Transform parent)
        {
            var root = Group("CardTable", parent);
            var table = root.AddComponent<CardTable>();
            table.feltHeight = FeltY;
            var t = root.transform;

            // Round rug that frames the table
            Cyl("Rug", t, new Vector3(0f, 0.006f, 0f), 6.4f, 0.012f, mRug);

            // Pedestal and four carved feet
            var baseT = Group("Pedestal", t).transform;
            MeshObj("Column", baseT, SaloonAssets.Lathe("TablePedestal", new[]
            {
                new Vector2(0f, 0.04f), new Vector2(0.36f, 0.04f), new Vector2(0.36f, 0.08f), new Vector2(0.3f, 0.12f),
                new Vector2(0.16f, 0.2f), new Vector2(0.12f, 0.3f), new Vector2(0.15f, 0.36f), new Vector2(0.19f, 0.4f),
                new Vector2(0.15f, 0.44f), new Vector2(0.11f, 0.52f), new Vector2(0.11f, 0.6f), new Vector2(0.17f, 0.64f),
                new Vector2(0.3f, 0.68f), new Vector2(0.3f, 0.7f), new Vector2(0f, 0.7f)
            }, 32), mWoodPolished, Vector3.zero, collider: true);
            for (int i = 0; i < 4; i++)
            {
                float a = 45f + i * 90f;
                var foot = Group("Foot", baseT, Vector3.zero, new Vector3(0f, a, 0f)).transform;
                WBox("Leg", foot, new Vector3(0f, 0.08f, 0.5f), new Vector3(0.14f, 0.12f, 0.62f), mWoodPolished, new Vector3(-6f, 0f, 0f), collider: false);
                Sphere("Paw", foot, new Vector3(0f, 0.055f, 0.82f), new Vector3(0.14f, 0.11f, 0.16f), mBrass);
            }

            // Top: apron, polished slab, padded leather rail, felt, brass inlays
            Cyl("Apron", t, new Vector3(0f, 0.69f, 0f), 3.5f, 0.14f, mWoodDark);
            Cyl("TopSlab", t, new Vector3(0f, TableTopY - 0.03f, 0f), 4.0f, 0.06f, mWoodPolished, collider: true);
            MeshObj("EdgeBead", t, SaloonAssets.Torus("TableEdgeBead", 1.995f, 0.03f, 96, 8), mWoodPolished, new Vector3(0f, TableTopY - 0.03f, 0f));
            MeshObj("LeatherRail", t, SaloonAssets.Torus("TableRail", 1.83f, 0.09f, 96, 14), mLeather, new Vector3(0f, TableTopY + 0.01f, 0f));
            Cyl("Felt", t, new Vector3(0f, FeltY - 0.01f, 0f), 3.5f, 0.02f, mFelt);
            MeshObj("BrassInlay", t, SaloonAssets.Torus("TableInlay", 1.64f, 0.012f, 96, 6), mBrass, new Vector3(0f, FeltY, 0f));
            MeshObj("Medallion", t, SaloonAssets.Torus("TableMedallion", 0.42f, 0.01f, 48, 6), mBrass, new Vector3(0f, FeltY, 0f));
            Cyl("MedallionFelt", t, new Vector3(0f, FeltY + 0.001f, 0f), 0.82f, 0.003f, mFeltDark);

            // Draw pile and discard pile in the centre
            WBox("DrawPile", t, new Vector3(0.11f, FeltY + 0.012f, 0.02f), new Vector3(0.066f, 0.024f, 0.092f), mCardBack, new Vector3(0f, 12f, 0f), collider: false);
            WBox("DiscardPile", t, new Vector3(-0.12f, FeltY + 0.004f, -0.02f), new Vector3(0.066f, 0.008f, 0.092f), mPaper, new Vector3(0f, -20f, 0f), collider: false);

            // Seven seats
            table.seats = new PlayerSeat[CardTable.MaxSeats];
            for (int i = 0; i < CardTable.MaxSeats; i++)
            {
                float ang = (-90f + i * 360f / CardTable.MaxSeats) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                var seatGo = Group($"Seat_{i + 1}", t, dir * SeatRadius);
                seatGo.transform.rotation = Quaternion.LookRotation(-dir, Vector3.up);
                var seat = seatGo.AddComponent<PlayerSeat>();
                seat.seatIndex = i;
                seat.usedInPrototype = i < table.prototypePlayerCount;

                BuildCaptainChair(seatGo.transform);

                var view = Group("SeatView", seatGo.transform, new Vector3(0f, 1.2f, -0.02f)).transform;
                var lookTarget = new Vector3(0f, FeltY, 0f) - dir * 0.25f;
                view.rotation = Quaternion.LookRotation(lookTarget - view.position, Vector3.up);
                seat.seatView = view;

                var anchor = Group("CardAnchor", t, dir * 1.18f + Vector3.up * (FeltY + 0.002f)).transform;
                anchor.rotation = Quaternion.LookRotation(-dir, Vector3.up);
                anchor.SetParent(seatGo.transform, true);
                seat.cardAnchor = anchor;
                WBox("PlayerMat", anchor, Vector3.zero, new Vector3(0.82f, 0.003f, 0.46f), mFeltDark, collider: false);
                MeshObj("MatTrim", anchor, SaloonAssets.Torus("SeatMarker", 0.05f, 0.006f, 24, 6), mBrass, new Vector3(0f, 0.002f, -0.3f));

                // A few chip stacks to the player's right
                var right = Vector3.Cross(Vector3.up, -dir);
                var chipBase = dir * 1.42f + right * 0.48f;
                var chipMats = new[] { mChipRed, mChipWhite, mChipBlue, mChipBlack };
                for (int c = 0; c < 3; c++)
                {
                    int n = 4 + (i * 3 + c * 5) % 7;
                    float hgt = n * 0.0034f;
                    var p = chipBase + Quaternion.Euler(0f, c * 50f, 0f) * (right * 0.045f) + Vector3.up * (FeltY + hgt * 0.5f);
                    Cyl($"Chips_{c}", seatGo.transform, seatGo.transform.InverseTransformPoint(p), 0.039f, hgt, chipMats[(i + c) % chipMats.Length]);
                }

                var stand = Group("StandPoint", t, dir * (SeatRadius + 0.85f) + Vector3.up * 0.02f).transform;
                stand.SetParent(seatGo.transform, true);
                seat.standPoint = stand;

                table.seats[i] = seat;
            }
            return table;
        }

        /// <summary>High-backed captain's chair. Local +Z faces the table; origin on the floor under the seat.</summary>
        static void BuildCaptainChair(Transform parent)
        {
            var chair = Group("CaptainChair", parent).transform;
            var col = chair.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.55f, -0.02f);
            col.size = new Vector3(0.6f, 1.1f, 0.55f);

            var leg = SaloonAssets.Lathe("ChairLeg", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.022f, 0f), new Vector2(0.026f, 0.08f), new Vector2(0.02f, 0.16f),
                new Vector2(0.028f, 0.22f), new Vector2(0.02f, 0.28f), new Vector2(0.024f, 0.44f), new Vector2(0f, 0.44f)
            }, 10);
            foreach (var p in new[] { new Vector2(-0.22f, 0.2f), new Vector2(0.22f, 0.2f), new Vector2(-0.22f, -0.2f), new Vector2(0.22f, -0.2f) })
                MeshObj("Leg", chair, leg, mWoodDark, new Vector3(p.x, 0f, p.y));
            WBox("Stretcher", chair, new Vector3(0f, 0.15f, 0f), new Vector3(0.44f, 0.025f, 0.025f), mWoodDark, collider: false);

            WBox("Seat", chair, new Vector3(0f, 0.46f, 0f), new Vector3(0.54f, 0.05f, 0.5f), mWoodMed, collider: false);
            WBox("Cushion", chair, new Vector3(0f, 0.5f, 0.01f), new Vector3(0.46f, 0.04f, 0.43f), mLeather, collider: false);

            // Back
            WBox("PostL", chair, new Vector3(-0.23f, 0.78f, -0.22f), new Vector3(0.045f, 0.62f, 0.045f), mWoodDark, new Vector3(-6f, 0f, 0f), collider: false);
            WBox("PostR", chair, new Vector3(0.23f, 0.78f, -0.22f), new Vector3(0.045f, 0.62f, 0.045f), mWoodDark, new Vector3(-6f, 0f, 0f), collider: false);
            WBox("TopRail", chair, new Vector3(0f, 1.1f, -0.255f), new Vector3(0.58f, 0.12f, 0.05f), mWoodPolished, new Vector3(-6f, 0f, 0f), collider: false);
            for (int s = 0; s < 5; s++)
            {
                float x = -0.16f + s * 0.08f;
                Cyl("Spindle", chair, new Vector3(x, 0.77f, -0.225f), 0.022f, 0.56f, mWoodDark, new Vector3(-6f, 0f, 0f));
            }
            // Arms
            for (int side = -1; side <= 1; side += 2)
            {
                WBox("Arm", chair, new Vector3(side * 0.26f, 0.72f, -0.01f), new Vector3(0.06f, 0.035f, 0.46f), mWoodPolished, collider: false);
                Cyl("ArmPost", chair, new Vector3(side * 0.26f, 0.6f, 0.17f), 0.03f, 0.22f, mWoodDark);
            }
        }

        static void BuildSimpleChair(Transform parent, Vector3 pos, float yaw)
        {
            var chair = Group("Chair", parent, pos, new Vector3(0f, yaw, 0f)).transform;
            var col = chair.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.45f, 0f);
            col.size = new Vector3(0.45f, 0.9f, 0.45f);
            foreach (var p in new[] { new Vector2(-0.18f, 0.17f), new Vector2(0.18f, 0.17f), new Vector2(-0.18f, -0.17f), new Vector2(0.18f, -0.17f) })
                WBox("Leg", chair, new Vector3(p.x, 0.22f, p.y), new Vector3(0.035f, 0.44f, 0.035f), mWoodDark, collider: false);
            WBox("Seat", chair, new Vector3(0f, 0.45f, 0f), new Vector3(0.42f, 0.04f, 0.4f), mWoodMed, collider: false);
            WBox("BackL", chair, new Vector3(-0.18f, 0.7f, -0.18f), new Vector3(0.035f, 0.5f, 0.035f), mWoodDark, collider: false);
            WBox("BackR", chair, new Vector3(0.18f, 0.7f, -0.18f), new Vector3(0.035f, 0.5f, 0.035f), mWoodDark, collider: false);
            WBox("BackRail", chair, new Vector3(0f, 0.9f, -0.18f), new Vector3(0.42f, 0.08f, 0.03f), mWoodMed, collider: false);
            WBox("BackSlat", chair, new Vector3(0f, 0.68f, -0.18f), new Vector3(0.36f, 0.05f, 0.02f), mWoodMed, collider: false);
        }

        // ================================================================== Chandelier over the table

        static void BuildChandelier(Transform parent)
        {
            const float ringY = 3.55f;
            var root = Group("Chandelier", parent).transform;

            Cyl("Chain", root, new Vector3(0f, (H + 4.25f) * 0.5f, 0f), 0.035f, H - 4.25f, mIron);
            MeshObj("Hub", root, SaloonAssets.Lathe("ChandelierHub", new[]
            {
                new Vector2(0f, -0.1f), new Vector2(0.05f, -0.08f), new Vector2(0.08f, 0f), new Vector2(0.05f, 0.08f), new Vector2(0f, 0.1f)
            }, 16), mBrass, new Vector3(0f, 4.2f, 0f));
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f * Mathf.Deg2Rad;
                var end = new Vector3(Mathf.Cos(a) * 0.8f, ringY, Mathf.Sin(a) * 0.8f);
                var start = new Vector3(0f, 4.2f, 0f);
                var mid = (start + end) * 0.5f;
                var rod = Cyl("Rod", root, mid, 0.018f, Vector3.Distance(start, end), mIron);
                rod.transform.up = (end - start).normalized;
            }

            MeshObj("Ring", root, SaloonAssets.Torus("ChandelierRing", 0.8f, 0.035f, 64, 10), mIron, new Vector3(0f, ringY, 0f));
            MeshObj("RingInner", root, SaloonAssets.Torus("ChandelierRingInner", 0.62f, 0.018f, 48, 8), mBrass, new Vector3(0f, ringY - 0.06f, 0f));

            const int candles = 10;
            for (int i = 0; i < candles; i++)
            {
                float a = i * Mathf.PI * 2f / candles;
                var p = new Vector3(Mathf.Cos(a) * 0.8f, ringY, Mathf.Sin(a) * 0.8f);
                Cyl("Cup", root, p + Vector3.up * 0.04f, 0.07f, 0.03f, mBrass);
                Cyl("Candle", root, p + Vector3.up * 0.11f, 0.035f, 0.12f, mIvory);
                Sphere("Flame", root, p + Vector3.up * 0.2f, new Vector3(0.022f, 0.045f, 0.022f), mFlame);
            }

            // Central oil lamp with glowing glass bowl
            MeshObj("LampBowl", root, SaloonAssets.Lathe("ChandelierBowl", new[]
            {
                new Vector2(0f, -0.2f), new Vector2(0.1f, -0.18f), new Vector2(0.18f, -0.1f), new Vector2(0.2f, 0f),
                new Vector2(0.14f, 0.06f), new Vector2(0f, 0.07f)
            }, 24), mLampGlow, new Vector3(0f, ringY - 0.08f, 0f));
            MeshObj("LampCollar", root, SaloonAssets.Torus("ChandelierCollar", 0.16f, 0.02f, 32, 6), mBrass, new Vector3(0f, ringY - 0.02f, 0f));

            NoShadows(root.gameObject);

            // Key light for the table: warm spot straight down, soft shadows.
            var spotGo = Group("TableSpotLight", root, new Vector3(0f, ringY - 0.3f, 0f), new Vector3(90f, 0f, 0f));
            var spot = spotGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1f, 0.74f, 0.45f);
            spot.intensity = 22f;
            spot.range = 9f;
            spot.spotAngle = 92f;
            spot.innerSpotAngle = 48f;
            spot.shadows = LightShadows.Soft;
            spot.shadowStrength = 0.85f;
            spotGo.AddComponent<LightFlicker>().amount = 0.04f;

            var glow = PointLight("CandleGlow", root, new Vector3(0f, ringY + 0.25f, 0f), CandleLight, 3.5f, 9f);
            glow.gameObject.AddComponent<LightFlicker>().amount = 0.12f;
        }

        // ================================================================== Bar

        static void BuildBar(Transform parent)
        {
            var bar = Group("Bar", parent).transform;
            const float cx = 2f, len = 11f;
            const float frontZ = 5.95f;

            // Counter
            var counter = Group("Counter", bar).transform;
            WBox("Body", counter, new Vector3(cx, 0.55f, frontZ + 0.38f), new Vector3(len, 1.0f, 0.76f), mWoodDark);
            WBox("Kick", counter, new Vector3(cx, 0.06f, frontZ + 0.4f), new Vector3(len, 0.12f, 0.72f), mWoodDark, collider: false);
            WBox("Top", counter, new Vector3(cx, 1.085f, frontZ + 0.33f), new Vector3(len + 0.2f, 0.07f, 0.95f), mWoodPolished, collider: false);
            WBox("TopLip", counter, new Vector3(cx, 1.04f, frontZ - 0.13f), new Vector3(len + 0.2f, 0.05f, 0.04f), mWoodPolished, collider: false);
            int panels = 10;
            for (int i = 0; i < panels; i++)
            {
                float x = cx - len * 0.5f + len / panels * (i + 0.5f);
                WBox("FrontPanel", counter, new Vector3(x, 0.6f, frontZ - 0.015f), new Vector3(len / panels - 0.18f, 0.62f, 0.03f), mWoodRed, collider: false);
                WBox("Pilaster", counter, new Vector3(cx - len * 0.5f + len / panels * i, 0.58f, frontZ - 0.02f), new Vector3(0.08f, 0.9f, 0.04f), mWoodPolished, collider: false);
            }
            Cyl("FootRail", counter, new Vector3(cx, 0.2f, frontZ - 0.28f), 0.055f, len - 0.2f, mBrass, new Vector3(0f, 0f, 90f));
            for (int i = 0; i < 7; i++)
            {
                float x = cx - len * 0.5f + 0.4f + i * (len - 0.8f) / 6f;
                WBox("RailBracket", counter, new Vector3(x, 0.2f, frontZ - 0.14f), new Vector3(0.03f, 0.03f, 0.28f), mBrass, collider: false);
            }

            // Stools
            var stoolMesh = SaloonAssets.Lathe("BarStool", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.2f, 0f), new Vector2(0.2f, 0.03f), new Vector2(0.06f, 0.06f),
                new Vector2(0.035f, 0.12f), new Vector2(0.03f, 0.7f), new Vector2(0.08f, 0.72f), new Vector2(0f, 0.72f)
            }, 20);
            var seatMesh = SaloonAssets.Lathe("BarStoolSeat", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.17f, 0f), new Vector2(0.19f, 0.03f), new Vector2(0.18f, 0.07f),
                new Vector2(0.12f, 0.09f), new Vector2(0f, 0.095f)
            }, 24);
            for (int i = 0; i < 6; i++)
            {
                var p = new Vector3(cx - 4.2f + i * 1.65f, 0f, frontZ - 0.62f);
                var stool = Group("BarStool", bar, p).transform;
                MeshObj("Base", stool, stoolMesh, mBrass, Vector3.zero, collider: true);
                MeshObj("Seat", stool, seatMesh, mLeather, new Vector3(0f, 0.72f, 0f));
                MeshObj("FootRing", stool, SaloonAssets.Torus("StoolFootRing", 0.16f, 0.012f, 32, 6), mBrass, new Vector3(0f, 0.3f, 0f));
            }

            // Back bar
            var back = Group("BackBar", bar).transform;
            const float bz = D * 0.5f - 0.32f;
            WBox("Cabinet", back, new Vector3(cx, 0.5f, bz), new Vector3(len, 1.0f, 0.6f), mWoodDark);
            WBox("CabinetTop", back, new Vector3(cx, 1.02f, bz - 0.02f), new Vector3(len + 0.1f, 0.05f, 0.66f), mWoodPolished, collider: false);
            for (int i = 0; i < 8; i++)
            {
                float x = cx - len * 0.5f + len / 8f * (i + 0.5f);
                WBox("Door", back, new Vector3(x, 0.5f, bz - 0.31f), new Vector3(len / 8f - 0.1f, 0.78f, 0.025f), mWoodRed, collider: false);
                Sphere("Knob", back, new Vector3(x + 0.25f, 0.6f, bz - 0.33f), Vector3.one * 0.035f, mBrass);
            }
            // Mirror flanked by columns and shelves
            WBox("MirrorFrame", back, new Vector3(cx, 2.0f, D * 0.5f - 0.06f), new Vector3(4.6f, 1.8f, 0.06f), mWoodRed, collider: false);
            WBox("Mirror", back, new Vector3(cx, 2.0f, D * 0.5f - 0.1f), new Vector3(4.3f, 1.55f, 0.02f), mMirror, collider: false);
            foreach (float x in new[] { cx - 2.45f, cx + 2.45f })
                WBox("Column", back, new Vector3(x, 2.0f, D * 0.5f - 0.15f), new Vector3(0.2f, 2.0f, 0.2f), mWoodPolished, collider: false);
            WBox("Cornice", back, new Vector3(cx, 3.08f, D * 0.5f - 0.2f), new Vector3(len + 0.4f, 0.22f, 0.4f), mWoodRed, collider: false);
            WBox("CorniceTrim", back, new Vector3(cx, 3.2f, D * 0.5f - 0.2f), new Vector3(len + 0.5f, 0.05f, 0.44f), mWoodPolished, collider: false);

            var bottleSpots = new System.Collections.Generic.List<Vector3>();
            foreach (float sx in new[] { cx - 4.0f, cx + 4.0f })
            {
                for (int s = 0; s < 3; s++)
                {
                    float y = 1.45f + s * 0.5f;
                    WBox("Shelf", back, new Vector3(sx, y, D * 0.5f - 0.2f), new Vector3(2.8f, 0.04f, 0.3f), mWoodPolished, collider: false);
                    for (int b = 0; b < 9; b++)
                        bottleSpots.Add(new Vector3(sx - 1.25f + b * 0.31f, y + 0.02f, D * 0.5f - 0.2f));
                }
            }
            for (int b = 0; b < 14; b++)
                bottleSpots.Add(new Vector3(cx - len * 0.5f + 0.5f + b * 0.75f, 1.045f, bz + 0.05f));

            var rng = new System.Random(7);
            foreach (var p in bottleSpots)
            {
                if (rng.NextDouble() < 0.18) continue;
                BuildBottle(back, p, rng.Next(0, 6), (float)rng.NextDouble() * 360f);
            }

            // Items on the counter
            var items = Group("CounterItems", bar).transform;
            BuildBottle(items, new Vector3(-1.6f, 1.12f, frontZ + 0.25f), 0, 20f);
            BuildGlass(items, new Vector3(-1.35f, 1.12f, frontZ + 0.15f));
            BuildGlass(items, new Vector3(-1.2f, 1.12f, frontZ + 0.3f));
            BuildGlass(items, new Vector3(1.4f, 1.12f, frontZ + 0.2f));
            BuildBottle(items, new Vector3(3.1f, 1.12f, frontZ + 0.3f), 2, 0f);
            // Cash register
            var reg = Group("CashRegister", items, new Vector3(6.4f, 1.12f, frontZ + 0.45f), new Vector3(0f, 180f, 0f)).transform;
            WBox("Body", reg, new Vector3(0f, 0.15f, 0f), new Vector3(0.45f, 0.3f, 0.4f), mBrass, collider: false);
            WBox("Top", reg, new Vector3(0f, 0.38f, 0.08f), new Vector3(0.4f, 0.18f, 0.12f), mBrass, new Vector3(-15f, 0f, 0f), collider: false);
            WBox("Drawer", reg, new Vector3(0f, 0.05f, -0.21f), new Vector3(0.42f, 0.08f, 0.02f), mWoodRed, collider: false);

            // Hanging lamps over the bar
            foreach (float x in new[] { cx - 2.6f, cx + 2.6f })
                BuildHangingLamp(bar, new Vector3(x, 2.85f, frontZ + 0.3f));

            // Sign above the back bar
            BuildBarSign(bar, new Vector3(cx, 3.85f, D * 0.5f - 0.08f));
        }

        static void BuildBottle(Transform parent, Vector3 pos, int kind, float yaw)
        {
            Mesh mesh;
            Material mat;
            switch (kind % 3)
            {
                case 0:
                    mesh = SaloonAssets.Lathe("BottleWhiskey", new[]
                    {
                        new Vector2(0f, 0f), new Vector2(0.038f, 0f), new Vector2(0.04f, 0.015f), new Vector2(0.04f, 0.17f),
                        new Vector2(0.03f, 0.2f), new Vector2(0.013f, 0.23f), new Vector2(0.012f, 0.29f), new Vector2(0.015f, 0.295f), new Vector2(0f, 0.3f)
                    }, 14);
                    break;
                case 1:
                    mesh = SaloonAssets.Lathe("BottleWine", new[]
                    {
                        new Vector2(0f, 0f), new Vector2(0.034f, 0f), new Vector2(0.036f, 0.2f), new Vector2(0.03f, 0.24f),
                        new Vector2(0.013f, 0.28f), new Vector2(0.012f, 0.34f), new Vector2(0f, 0.345f)
                    }, 14);
                    break;
                default:
                    mesh = SaloonAssets.Lathe("BottleSquat", new[]
                    {
                        new Vector2(0f, 0f), new Vector2(0.045f, 0f), new Vector2(0.05f, 0.06f), new Vector2(0.046f, 0.12f),
                        new Vector2(0.02f, 0.15f), new Vector2(0.016f, 0.19f), new Vector2(0f, 0.195f)
                    }, 14);
                    break;
            }
            mat = (kind / 3) switch { 0 => mBottleAmber, _ => (kind % 2 == 0 ? mBottleGreen : mBottleClear) };
            if (kind == 0 || kind == 3) mat = mBottleAmber;
            var go = MeshObj("Bottle", parent, mesh, mat, pos, new Vector3(0f, yaw, 0f));
            NoShadows(go);
        }

        static void BuildGlass(Transform parent, Vector3 pos)
        {
            var go = MeshObj("Glass", parent, SaloonAssets.Lathe("ShotGlass", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.026f, 0f), new Vector2(0.03f, 0.07f), new Vector2(0.027f, 0.07f),
                new Vector2(0.023f, 0.012f), new Vector2(0f, 0.012f)
            }, 14), mBottleClear, pos);
            NoShadows(go);
        }

        static void BuildHangingLamp(Transform parent, Vector3 pos)
        {
            var lamp = Group("HangingLamp", parent, pos).transform;
            Cyl("Chain", lamp, new Vector3(0f, (H - pos.y) * 0.5f, 0f), 0.02f, H - pos.y, mIron);
            MeshObj("Shade", lamp, SaloonAssets.Lathe("LampShade", new[]
            {
                new Vector2(0.03f, 0.1f), new Vector2(0.06f, 0.08f), new Vector2(0.18f, -0.04f), new Vector2(0.24f, -0.1f),
                new Vector2(0.24f, -0.12f), new Vector2(0.23f, -0.12f), new Vector2(0.17f, -0.06f), new Vector2(0.05f, 0.06f), new Vector2(0.03f, 0.08f)
            }, 24), mBrass, Vector3.zero);
            Sphere("Bulb", lamp, new Vector3(0f, -0.07f, 0f), Vector3.one * 0.1f, mLampGlow);
            NoShadows(lamp.gameObject);
            var l = PointLight("Light", lamp, new Vector3(0f, -0.15f, 0f), CandleLight, 4.2f, 6.5f);
            l.gameObject.AddComponent<LightFlicker>().amount = 0.06f;
        }

        static void BuildBarSign(Transform parent, Vector3 pos)
        {
            var sign = Group("Sign", parent, pos).transform;
            WBox("Board", sign, Vector3.zero, new Vector3(5.2f, 0.8f, 0.06f), mWoodDark, collider: false);
            WBox("BorderTop", sign, new Vector3(0f, 0.37f, -0.035f), new Vector3(5.2f, 0.04f, 0.02f), mSignText, collider: false);
            WBox("BorderBottom", sign, new Vector3(0f, -0.37f, -0.035f), new Vector3(5.2f, 0.04f, 0.02f), mSignText, collider: false);
            WBox("BorderL", sign, new Vector3(-2.58f, 0f, -0.035f), new Vector3(0.04f, 0.78f, 0.02f), mSignText, collider: false);
            WBox("BorderR", sign, new Vector3(2.58f, 0f, -0.035f), new Vector3(0.04f, 0.78f, 0.02f), mSignText, collider: false);

            var textGo = Group("Text", sign, new Vector3(0f, 0.01f, -0.05f));
            var tm = textGo.AddComponent<TextMesh>();
            tm.text = "SLAB'S SALOON";
            tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.fontSize = 96;
            tm.fontStyle = FontStyle.Bold;
            tm.characterSize = 0.042f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(0.98f, 0.78f, 0.38f);
            textGo.GetComponent<MeshRenderer>().sharedMaterial = TextMaterial(tm.font);

            // Longhorn skull above the sign
            var skull = Group("Longhorn", parent, pos + new Vector3(0f, 0.75f, 0.02f)).transform;
            WBox("Skull", skull, new Vector3(0f, -0.05f, -0.05f), new Vector3(0.22f, 0.32f, 0.1f), mIvory, collider: false);
            for (int side = -1; side <= 1; side += 2)
            {
                Capsule("Horn", skull, new Vector3(side * 0.42f, 0.08f, -0.06f), new Vector3(0.07f, 0.36f, 0.07f), mIvory, new Vector3(0f, 0f, side * 72f));
                Capsule("HornTip", skull, new Vector3(side * 0.78f, 0.22f, -0.06f), new Vector3(0.05f, 0.14f, 0.05f), mIvory, new Vector3(0f, 0f, side * 20f));
            }
        }

        static Material _textMaterial;

        /// <summary>Depth-tested material for legacy TextMesh signs (the built-in font material draws through walls).</summary>
        static Material TextMaterial(Font font)
        {
            if (_textMaterial != null) return _textMaterial;
            string path = $"{SaloonAssets.MatDir}/M_SignText3D.mat";
            _textMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
            if (_textMaterial == null)
            {
                _textMaterial = new Material(Shader.Find("SlabsSaloon/Text3D")) { name = "M_SignText3D" };
                UnityEditor.AssetDatabase.CreateAsset(_textMaterial, path);
            }
            _textMaterial.mainTexture = font.material.mainTexture;
            UnityEditor.EditorUtility.SetDirty(_textMaterial);
            return _textMaterial;
        }

        // ================================================================== Piano corner

        static void BuildPianoCorner(Transform parent)
        {
            // Root sits against the west wall, near the north-west corner; local +Z faces into the room (+X world).
            var corner = Group("PianoCorner", parent, new Vector3(-W * 0.5f + 0.42f, 0f, 5.3f), new Vector3(0f, 90f, 0f)).transform;
            var piano = Group("UprightPiano", corner).transform;
            var col = piano.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.65f, 0.1f);
            col.size = new Vector3(1.6f, 1.3f, 0.85f);

            WBox("Case", piano, new Vector3(0f, 0.68f, 0f), new Vector3(1.55f, 1.28f, 0.58f), mWoodRed, collider: false);
            WBox("Lid", piano, new Vector3(0f, 1.34f, 0f), new Vector3(1.62f, 0.04f, 0.64f), mWoodPolished, collider: false);
            WBox("Plinth", piano, new Vector3(0f, 0.05f, 0.02f), new Vector3(1.6f, 0.1f, 0.62f), mWoodDark, collider: false);
            WBox("UpperPanel", piano, new Vector3(0f, 1.1f, 0.295f), new Vector3(1.3f, 0.36f, 0.02f), mWoodPolished, collider: false);
            WBox("LowerPanel", piano, new Vector3(0f, 0.35f, 0.295f), new Vector3(1.3f, 0.42f, 0.02f), mWoodPolished, collider: false);
            WBox("Keybed", piano, new Vector3(0f, 0.72f, 0.42f), new Vector3(1.46f, 0.08f, 0.3f), mWoodRed, collider: false);
            WBox("CheekL", piano, new Vector3(-0.71f, 0.8f, 0.42f), new Vector3(0.05f, 0.12f, 0.3f), mWoodRed, collider: false);
            WBox("CheekR", piano, new Vector3(0.71f, 0.8f, 0.42f), new Vector3(0.05f, 0.12f, 0.3f), mWoodRed, collider: false);
            WBox("Fallboard", piano, new Vector3(0f, 0.86f, 0.3f), new Vector3(1.36f, 0.1f, 0.03f), mWoodPolished, collider: false);
            WBox("WhiteKeys", piano, new Vector3(0f, 0.775f, 0.47f), new Vector3(1.36f, 0.025f, 0.17f), mIvory, collider: false);
            // Black keys: 2-3 pattern
            const int whites = 52;
            float kw = 1.36f / whites;
            int[] pattern = { 1, 1, 0, 1, 1, 1, 0 }; // after A, B(no), C, D, E(no), F, G
            for (int k = 0; k < whites - 1; k++)
            {
                if (pattern[k % 7] == 0) continue;
                float x = -0.68f + kw * (k + 1);
                WBox("BlackKey", piano, new Vector3(x, 0.795f, 0.445f), new Vector3(kw * 0.55f, 0.02f, 0.1f), mEbony, collider: false);
            }
            WBox("MusicDesk", piano, new Vector3(0f, 1.02f, 0.33f), new Vector3(0.8f, 0.2f, 0.02f), mWoodPolished, new Vector3(-12f, 0f, 0f), collider: false);
            WBox("SheetMusic", piano, new Vector3(-0.1f, 1.06f, 0.345f), new Vector3(0.42f, 0.28f, 0.004f), mPaper, new Vector3(-12f, 4f, 0f), collider: false);
            foreach (float x in new[] { -0.66f, 0.66f })
                Cyl("Leg", piano, new Vector3(x, 0.36f, 0.5f), 0.07f, 0.72f, mWoodRed);
            WBox("PedalL", piano, new Vector3(-0.06f, 0.06f, 0.33f), new Vector3(0.04f, 0.02f, 0.1f), mBrass, collider: false);
            WBox("PedalR", piano, new Vector3(0.06f, 0.06f, 0.33f), new Vector3(0.04f, 0.02f, 0.1f), mBrass, collider: false);
            for (int side = -1; side <= 1; side += 2)
            {
                var sconce = Group("Sconce", piano, new Vector3(side * 0.58f, 1.0f, 0.33f)).transform;
                WBox("Arm", sconce, new Vector3(0f, 0f, 0.05f), new Vector3(0.02f, 0.02f, 0.1f), mBrass, collider: false);
                Cyl("Cup", sconce, new Vector3(0f, 0.02f, 0.1f), 0.05f, 0.02f, mBrass);
                Cyl("Candle", sconce, new Vector3(0f, 0.08f, 0.1f), 0.025f, 0.1f, mIvory);
                Sphere("Flame", sconce, new Vector3(0f, 0.15f, 0.1f), new Vector3(0.016f, 0.035f, 0.016f), mFlame);
            }

            // Oil lamp on the piano lid
            var oil = Group("OilLamp", piano, new Vector3(0.5f, 1.36f, 0f)).transform;
            MeshObj("Base", oil, SaloonAssets.Lathe("OilLampBase", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.07f, 0f), new Vector2(0.06f, 0.03f), new Vector2(0.03f, 0.06f),
                new Vector2(0.08f, 0.12f), new Vector2(0.06f, 0.17f), new Vector2(0f, 0.17f)
            }, 18), mBrass, Vector3.zero);
            MeshObj("Chimney", oil, SaloonAssets.Lathe("OilLampChimney", new[]
            {
                new Vector2(0f, 0.17f), new Vector2(0.035f, 0.17f), new Vector2(0.05f, 0.22f), new Vector2(0.025f, 0.32f), new Vector2(0f, 0.32f)
            }, 18), mLampGlow, Vector3.zero);
            var ol = PointLight("Light", oil, new Vector3(0f, 0.3f, 0.15f), CandleLight, 3.5f, 6f);
            ol.gameObject.AddComponent<LightFlicker>().amount = 0.12f;
            NoShadows(oil.gameObject);

            // Bench
            var bench = Group("PianoBench", corner, new Vector3(0f, 0f, 0.98f)).transform;
            var bc = bench.gameObject.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.25f, 0f);
            bc.size = new Vector3(0.9f, 0.5f, 0.36f);
            WBox("Top", bench, new Vector3(0f, 0.5f, 0f), new Vector3(0.9f, 0.06f, 0.36f), mWoodRed, collider: false);
            WBox("Cushion", bench, new Vector3(0f, 0.545f, 0f), new Vector3(0.84f, 0.035f, 0.3f), mCloth, collider: false);
            foreach (var p in new[] { new Vector2(-0.4f, 0.14f), new Vector2(0.4f, 0.14f), new Vector2(-0.4f, -0.14f), new Vector2(0.4f, -0.14f) })
                WBox("Leg", bench, new Vector3(p.x, 0.24f, p.y), new Vector3(0.04f, 0.48f, 0.04f), mWoodDark, collider: false);

            // Painting above the piano, a potted cactus and a little side stool with a hat
            var frame = Group("Painting", corner, new Vector3(0f, 2.55f, -0.38f)).transform;
            WBox("Frame", frame, Vector3.zero, new Vector3(1.5f, 1.0f, 0.04f), mBrass, collider: false);
            Quad("Canvas", frame, new Vector3(0f, 0f, 0.022f), new Vector2(1.36f, 0.86f), mPainting, new Vector3(0f, 180f, 0f));
            BuildPottedCactus(corner, new Vector3(1.15f, 0f, 0.2f));
            BuildHat(corner, new Vector3(-0.55f, 1.36f, 0.05f), 25f);
        }

        // ================================================================== Side tables + clutter

        static void BuildSideTables(Transform parent)
        {
            var root = Group("SideTables", parent).transform;
            var spots = new[]
            {
                (pos: new Vector3(-7.3f, 0f, -5.4f), chairs: 3, seed: 1),
                (pos: new Vector3(7.3f, 0f, -5.4f), chairs: 3, seed: 2),
                (pos: new Vector3(7.2f, 0f, 1.3f), chairs: 2, seed: 3),
                (pos: new Vector3(-7.0f, 0f, 0.9f), chairs: 2, seed: 4),
            };
            var pedestal = SaloonAssets.Lathe("SideTablePedestal", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.26f, 0f), new Vector2(0.24f, 0.04f), new Vector2(0.06f, 0.1f),
                new Vector2(0.045f, 0.3f), new Vector2(0.06f, 0.4f), new Vector2(0.045f, 0.68f), new Vector2(0.12f, 0.72f), new Vector2(0f, 0.72f)
            }, 20);
            foreach (var s in spots)
            {
                var rng = new System.Random(s.seed * 31);
                var t = Group("SideTable", root, s.pos).transform;
                MeshObj("Pedestal", t, pedestal, mWoodDark, Vector3.zero, collider: true);
                Cyl("Top", t, new Vector3(0f, 0.74f, 0f), 0.95f, 0.04f, mWoodMed, collider: true);
                MeshObj("Edge", t, SaloonAssets.Torus("SideTableEdge", 0.475f, 0.02f, 48, 6), mWoodPolished, new Vector3(0f, 0.74f, 0f));

                float start = (float)rng.NextDouble() * 360f;
                for (int c = 0; c < s.chairs; c++)
                {
                    float a = (start + c * 360f / s.chairs + (float)rng.NextDouble() * 20f) * Mathf.Deg2Rad;
                    var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    float yaw = Quaternion.LookRotation(-dir).eulerAngles.y + ((float)rng.NextDouble() - 0.5f) * 30f;
                    BuildSimpleChair(t, dir * 0.78f, yaw);
                }

                switch (s.seed % 3)
                {
                    case 0:
                        BuildBottle(t, new Vector3(0.1f, 0.76f, 0.05f), 0, 10f);
                        BuildGlass(t, new Vector3(-0.15f, 0.76f, 0.1f));
                        BuildGlass(t, new Vector3(0.05f, 0.76f, -0.2f));
                        break;
                    case 1:
                        Cyl("CandleHolder", t, new Vector3(0f, 0.77f, 0f), 0.1f, 0.02f, mBrass);
                        Cyl("Candle", t, new Vector3(0f, 0.84f, 0f), 0.04f, 0.13f, mIvory);
                        Sphere("Flame", t, new Vector3(0f, 0.93f, 0f), new Vector3(0.018f, 0.04f, 0.018f), mFlame);
                        BuildGlass(t, new Vector3(0.2f, 0.76f, 0.12f));
                        for (int k = 0; k < 5; k++)
                            WBox("Card", t, new Vector3(-0.2f + k * 0.04f, 0.762f + k * 0.001f, -0.12f), new Vector3(0.063f, 0.002f, 0.088f),
                                k % 2 == 0 ? mPaper : mCardBack, new Vector3(0f, rng.Next(-40, 40), 0f), collider: false);
                        break;
                    default:
                        BuildBottle(t, new Vector3(-0.1f, 0.76f, 0.0f), 4, 0f);
                        BuildGlass(t, new Vector3(0.15f, 0.76f, 0.15f));
                        BuildHat(t, new Vector3(0.12f, 0.76f, -0.18f), 70f);
                        break;
                }
            }
        }

        static void BuildBarrel(Transform parent, Vector3 pos, float yaw)
        {
            var b = Group("Barrel", parent, pos, new Vector3(0f, yaw, 0f)).transform;
            MeshObj("Body", b, SaloonAssets.Lathe("Barrel", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.27f, 0f), new Vector2(0.3f, 0.2f), new Vector2(0.32f, 0.45f),
                new Vector2(0.3f, 0.7f), new Vector2(0.27f, 0.9f), new Vector2(0.25f, 0.9f), new Vector2(0f, 0.89f)
            }, 24), mWoodMed, Vector3.zero, collider: true);
            foreach (var (y, r) in new[] { (0.1f, 0.287f), (0.3f, 0.315f), (0.6f, 0.315f), (0.8f, 0.287f) })
                MeshObj("Hoop", b, SaloonAssets.Torus($"BarrelHoop_{r:0.000}", r, 0.012f, 32, 6), mIron, new Vector3(0f, y, 0f));
        }

        static void BuildCrate(Transform parent, Vector3 pos, float yaw, float size = 0.6f)
        {
            var c = Group("Crate", parent, pos, new Vector3(0f, yaw, 0f)).transform;
            WBox("Box", c, new Vector3(0f, size * 0.5f, 0f), Vector3.one * size, mWoodMed);
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f;
                var edge = Group("Edge", c, Vector3.zero, new Vector3(0f, a, 0f)).transform;
                WBox("Slat", edge, new Vector3(0f, size * 0.5f, size * 0.5f + 0.005f), new Vector3(size, 0.07f, 0.02f), mWoodDark, collider: false);
                WBox("Corner", edge, new Vector3(size * 0.5f - 0.03f, size * 0.5f, size * 0.5f + 0.005f), new Vector3(0.06f, size, 0.02f), mWoodDark, collider: false);
            }
        }

        static void BuildPottedCactus(Transform parent, Vector3 pos)
        {
            var p = Group("PottedCactus", parent, pos).transform;
            MeshObj("Pot", p, SaloonAssets.Lathe("ClayPot", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.14f, 0f), new Vector2(0.18f, 0.28f), new Vector2(0.2f, 0.3f), new Vector2(0.17f, 0.3f), new Vector2(0f, 0.28f)
            }, 18), mRock, Vector3.zero, collider: true);
            Capsule("Trunk", p, new Vector3(0f, 0.6f, 0f), new Vector3(0.18f, 0.35f, 0.18f), mCactus);
            Capsule("Arm", p, new Vector3(0.12f, 0.7f, 0f), new Vector3(0.1f, 0.14f, 0.1f), mCactus, new Vector3(0f, 0f, -30f));
        }

        static void BuildHat(Transform parent, Vector3 pos, float yaw)
        {
            var h = Group("CowboyHat", parent, pos, new Vector3(0f, yaw, 0f)).transform;
            MeshObj("Hat", h, SaloonAssets.Lathe("CowboyHat", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.19f, 0.015f), new Vector2(0.2f, 0.025f), new Vector2(0.18f, 0.02f),
                new Vector2(0.1f, 0.015f), new Vector2(0.095f, 0.11f), new Vector2(0.05f, 0.125f), new Vector2(0f, 0.11f)
            }, 24), mSaddle, Vector3.zero, scale: new Vector3(1f, 1f, 1.25f));
        }

        // ================================================================== Decorations

        static void BuildDecorations(Transform parent)
        {
            var deco = Group("Decorations", parent).transform;

            // Wanted posters (pos, yaw facing into the room)
            var posters = new (Vector3 p, float yaw, float tilt)[]
            {
                (new Vector3(-3.7f, 1.85f, -D * 0.5f + 0.01f), 0f, 3f),
                (new Vector3(-4.3f, 1.7f, -D * 0.5f + 0.01f), 0f, -4f),
                (new Vector3(3.9f, 1.8f, -D * 0.5f + 0.01f), 0f, 2f),
                (new Vector3(W * 0.5f - 0.01f, 1.85f, 3.6f), -90f, -3f),
                (new Vector3(-W * 0.5f + 0.01f, 1.75f, -5.4f + 1.1f), 90f, 4f),
            };
            foreach (var (p, yaw, tilt) in posters)
            {
                var g = Group("WantedPoster", deco, p, new Vector3(0f, yaw, tilt)).transform;
                Quad("Paper", g, new Vector3(0f, 0f, 0.003f), new Vector2(0.42f, 0.58f), mPoster, new Vector3(0f, 180f, 0f));
                Sphere("Nail", g, new Vector3(0f, 0.26f, 0.006f), Vector3.one * 0.012f, mIron);
            }

            // Painting on the east wall
            var east = Group("Painting_East", deco, new Vector3(W * 0.5f - 0.02f, 2.55f, 5.6f), new Vector3(0f, -90f, 0f)).transform;
            WBox("Frame", east, Vector3.zero, new Vector3(1.2f, 0.85f, 0.04f), mWoodRed, collider: false);
            Quad("Canvas", east, new Vector3(0f, 0f, 0.022f), new Vector2(1.06f, 0.71f), mPainting, new Vector3(0f, 180f, 0f));

            // Clock above the entrance
            var clock = Group("Clock", deco, new Vector3(0f, 3.7f, -D * 0.5f + 0.02f)).transform;
            WBox("Case", clock, new Vector3(0f, 0f, 0.04f), new Vector3(0.55f, 0.55f, 0.08f), mWoodRed, collider: false);
            Cyl("Face", clock, new Vector3(0f, 0f, 0.085f), 0.44f, 0.01f, mIvory, new Vector3(90f, 0f, 0f));
            WBox("HandH", clock, new Vector3(0.05f, 0.03f, 0.095f), new Vector3(0.12f, 0.015f, 0.005f), mEbony, new Vector3(0f, 0f, 30f), collider: false);
            WBox("HandM", clock, new Vector3(0f, 0.08f, 0.097f), new Vector3(0.012f, 0.17f, 0.005f), mEbony, new Vector3(0f, 0f, -10f), collider: false);

            // Barrels, crates, spittoons
            BuildBarrel(deco, new Vector3(-4.25f, 0f, 7.2f), 10f);
            BuildBarrel(deco, new Vector3(-4.95f, 0f, 7.35f), 40f);
            BuildBarrel(deco, new Vector3(9.2f, 0f, -7.2f), 0f);
            BuildBarrel(deco, new Vector3(8.5f, 0f, -7.35f), 70f);
            BuildCrate(deco, new Vector3(-9.15f, 0f, -7.15f), 8f);
            BuildCrate(deco, new Vector3(-8.45f, 0f, -7.3f), -12f, 0.5f);
            BuildCrate(deco, new Vector3(-9.1f, 0.6f, -7.1f), 25f, 0.45f);
            BuildBarrel(deco, new Vector3(9.3f, 0f, 7.2f), 0f);

            var spittoon = SaloonAssets.Lathe("Spittoon", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.12f, 0f), new Vector2(0.15f, 0.07f), new Vector2(0.13f, 0.14f),
                new Vector2(0.07f, 0.17f), new Vector2(0.12f, 0.2f), new Vector2(0.11f, 0.2f), new Vector2(0.05f, 0.17f), new Vector2(0f, 0.16f)
            }, 20);
            MeshObj("Spittoon", deco, spittoon, mBrass, new Vector3(-1.2f, 0f, 5.05f));
            MeshObj("Spittoon", deco, spittoon, mBrass, new Vector3(4.9f, 0f, 5.05f));

            // Coat rack by the door with a hat
            var rack = Group("CoatRack", deco, new Vector3(-1.8f, 0f, -7.55f)).transform;
            MeshObj("Pole", rack, SaloonAssets.Lathe("CoatRackPole", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.2f, 0f), new Vector2(0.18f, 0.04f), new Vector2(0.03f, 0.08f),
                new Vector2(0.025f, 1.8f), new Vector2(0.04f, 1.85f), new Vector2(0f, 1.9f)
            }, 12), mWoodDark, Vector3.zero, collider: true);
            for (int i = 0; i < 4; i++)
                WBox("Hook", rack, Quaternion.Euler(0f, i * 90f, 0f) * new Vector3(0f, 1.72f, 0.08f), new Vector3(0.02f, 0.02f, 0.14f), mBrass,
                    new Vector3(-30f, i * 90f, 0f), collider: false);
            BuildHat(rack, new Vector3(0.1f, 1.75f, 0.12f), 0f);

            BuildPottedCactus(deco, new Vector3(1.6f, 0f, -7.55f));
        }
    }
}
