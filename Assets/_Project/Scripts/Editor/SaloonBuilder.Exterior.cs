using SlabsSaloon.Environment;
using UnityEngine;
using static SlabsSaloon.EditorTools.BuildKit;

namespace SlabsSaloon.EditorTools
{
    public static partial class SaloonBuilder
    {
        // ================================================================== Desert exterior

        static void BuildExterior(Transform parent)
        {
            var rng = new System.Random(1881);
            float R() => (float)rng.NextDouble();

            // Ground
            WBox("DesertGround", parent, new Vector3(0f, ExteriorGroundY - 0.1f, 0f), new Vector3(900f, 0.2f, 900f), mSand);

            BuildBuildingShell(parent);

            // Hitching rail + trough on the east side, right outside the east windows.
            var hitch = Group("HitchingRail", parent, new Vector3(13.2f, ExteriorGroundY, 0f)).transform;
            foreach (float z in new[] { -5f, -1f, 3f })
                WBox("Post", hitch, new Vector3(0f, 0.55f, z), new Vector3(0.14f, 1.1f, 0.14f), mWoodDark);
            Cyl("Rail", hitch, new Vector3(0f, 1.0f, -1f), 0.09f, 8.2f, mWoodMed, new Vector3(90f, 0f, 0f));
            WBox("Trough", hitch, new Vector3(0.6f, 0.3f, -1f), new Vector3(0.6f, 0.45f, 1.8f), mWoodDark);
            WBox("Water", hitch, new Vector3(0.6f, 0.49f, -1f), new Vector3(0.5f, 0.02f, 1.7f), mMirror, collider: false);

            // Horses: two tethered at the rail, two wandering further out.
            BuildHorse(parent, "Horse_Tethered_Bay", new Vector3(14.6f, ExteriorGroundY, -3.3f), -95f, mHorseBrown, HorseAnimator.Mode.Tethered, true);
            BuildHorse(parent, "Horse_Tethered_Grey", new Vector3(14.8f, ExteriorGroundY, 1.6f), -82f, mHorseGrey, HorseAnimator.Mode.Tethered, true);
            BuildHorse(parent, "Horse_Wander_Chestnut", new Vector3(34f, ExteriorGroundY, 14f), 200f, mHorseChestnut, HorseAnimator.Mode.Wander, false, 14f);
            BuildHorse(parent, "Horse_Wander_Black", new Vector3(-36f, ExteriorGroundY, -8f), 30f, mHorseBlack, HorseAnimator.Mode.Wander, false, 16f);

            // Tumbleweeds blowing past the side windows.
            var weeds = Group("Tumbleweeds", parent).transform;
            var ring = SaloonAssets.Torus("TumbleweedRing", 0.4f, 0.016f, 20, 4);
            var ringSmall = SaloonAssets.Torus("TumbleweedRingSmall", 0.26f, 0.014f, 16, 4);
            for (int i = 0; i < 8; i++)
            {
                bool east = i % 2 == 0;
                var tw = Group("Tumbleweed", weeds, new Vector3(east ? 25f : -25f, ExteriorGroundY + 0.45f, -60f + i * 15f));
                for (int k = 0; k < 7; k++)
                    MeshObj("Twig", tw.transform, k < 4 ? ring : ringSmall, mTumbleweed, Vector3.zero, new Vector3(R() * 360f, R() * 360f, R() * 360f));
                float s = 0.7f + R() * 0.6f;
                tw.transform.localScale = Vector3.one * s;
                var comp = tw.AddComponent<Tumbleweed>();
                comp.radius = 0.42f * s;
                comp.groundY = ExteriorGroundY;
                comp.laneX = east ? new Vector2(14.5f, 42f) : new Vector2(-42f, -14.5f);
                comp.laneZ = new Vector2(-80f, 80f);
                NoShadows(tw);
                foreach (var r in tw.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }

            // Mesas on the horizon
            var mesaMesh = SaloonAssets.Lathe("Mesa", new[]
            {
                new Vector2(1f, 0f), new Vector2(0.92f, 0.1f), new Vector2(0.74f, 0.3f), new Vector2(0.66f, 0.62f),
                new Vector2(0.63f, 0.9f), new Vector2(0.6f, 1f), new Vector2(0.6f, 1f), new Vector2(0f, 1f)
            }, 9);
            var mesas = Group("Mesas", parent).transform;
            for (int i = 0; i < 14; i++)
            {
                float ang = i / 14f * Mathf.PI * 2f + R() * 0.3f;
                float dist = 170f + R() * 170f;
                var pos = new Vector3(Mathf.Cos(ang) * dist, ExteriorGroundY - 1f, Mathf.Sin(ang) * dist);
                var scale = new Vector3(25f + R() * 45f, 18f + R() * 38f, 20f + R() * 40f);
                NoShadows(MeshObj("Mesa", mesas, mesaMesh, mRock, pos, new Vector3(0f, R() * 360f, 0f), scale));
                if (R() < 0.5f)
                    NoShadows(MeshObj("Butte", mesas, mesaMesh, mRock, pos + new Vector3(scale.x * 0.9f, 0f, scale.z * 0.3f),
                        new Vector3(0f, R() * 360f, 0f), new Vector3(scale.x * 0.25f, scale.y * 1.2f, scale.z * 0.25f)));
            }

            // Cacti, rocks and scrub
            var flora = Group("Flora", parent).transform;
            int placed = 0;
            while (placed < 55)
            {
                var p = new Vector3((R() - 0.5f) * 280f, ExteriorGroundY, (R() - 0.5f) * 280f);
                if (Mathf.Abs(p.x) < 18f && Mathf.Abs(p.z) < 16f) continue;
                placed++;
                float kind = R();
                if (kind < 0.45f) BuildSaguaro(flora, p, 0.7f + R() * 0.8f, R() * 360f, R());
                else if (kind < 0.75f)
                    Sphere("Rock", flora, p + Vector3.up * 0.1f, new Vector3(0.6f + R() * 1.6f, 0.3f + R() * 0.7f, 0.6f + R() * 1.4f), mRock, new Vector3(0f, R() * 360f, 0f));
                else
                    Sphere("Scrub", flora, p + Vector3.up * 0.15f, new Vector3(0.6f + R(), 0.35f + R() * 0.3f, 0.6f + R()), mTumbleweed, new Vector3(0f, R() * 360f, 0f));
            }
        }

        static void BuildBuildingShell(Transform parent)
        {
            var shell = Group("BuildingShell", parent).transform;
            // Roof slab + parapet
            WBox("Roof", shell, new Vector3(0f, H + 0.25f, 0f), new Vector3(W + 0.8f, 0.3f, D + 0.8f), mWoodDark, collider: false);

            // False front facade above the entrance - the classic western silhouette.
            const float fz = -D * 0.5f - WallT - 0.05f;
            WBox("FalseFront", shell, new Vector3(0f, H + 1.4f, fz), new Vector3(W + 0.8f, 2.8f, 0.12f), mSiding, collider: false);
            WBox("FalseFrontCap", shell, new Vector3(0f, H + 2.85f, fz), new Vector3(W + 1.0f, 0.14f, 0.3f), mWoodDark, collider: false);
            var sign = Group("FacadeSign", shell, new Vector3(0f, H + 1.3f, fz - 0.1f)).transform;
            WBox("Board", sign, Vector3.zero, new Vector3(9f, 1.4f, 0.08f), mWoodDark, collider: false);
            var textGo = Group("Text", sign, new Vector3(0f, 0.02f, -0.06f));
            var tm = textGo.AddComponent<TextMesh>();
            tm.text = "SLAB'S SALOON";
            tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.fontSize = 120;
            tm.fontStyle = FontStyle.Bold;
            tm.characterSize = 0.075f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(0.95f, 0.85f, 0.6f);
            textGo.GetComponent<MeshRenderer>().sharedMaterial = TextMaterial(tm.font);

            // Porch boardwalk and awning along the front
            WBox("Boardwalk", shell, new Vector3(0f, -0.08f, -D * 0.5f - 1.75f), new Vector3(W + 4f, 0.16f, 3.2f), mFloor);
            WBox("Step", shell, new Vector3(0f, -0.24f, -D * 0.5f - 3.55f), new Vector3(4f, 0.16f, 0.5f), mFloor);
            for (float x = -11f; x <= 11.01f; x += 5.5f)
                WBox("PorchPost", shell, new Vector3(x, 1.6f, -D * 0.5f - 3.15f), new Vector3(0.16f, 3.3f, 0.16f), mWoodDark);
            WBox("Awning", shell, new Vector3(0f, 3.35f, -D * 0.5f - 1.75f), new Vector3(W + 4.2f, 0.1f, 3.5f), mWoodDark, new Vector3(-8f, 0f, 0f), collider: false);
            WBox("Boardwalk_East", shell, new Vector3(W * 0.5f + 1.2f, -0.08f, -1f), new Vector3(2.4f, 0.16f, D - 2f), mFloor);
        }

        static void BuildSaguaro(Transform parent, Vector3 pos, float scale, float yaw, float variant)
        {
            var c = Group("Saguaro", parent, pos, new Vector3(0f, yaw, 0f)).transform;
            c.localScale = Vector3.one * scale;
            Capsule("Trunk", c, new Vector3(0f, 1.6f, 0f), new Vector3(0.45f, 1.6f, 0.45f), mCactus);
            if (variant > 0.25f)
            {
                Capsule("ArmL_Out", c, new Vector3(-0.42f, 1.3f, 0f), new Vector3(0.3f, 0.3f, 0.3f), mCactus, new Vector3(0f, 0f, 90f));
                Capsule("ArmL_Up", c, new Vector3(-0.62f, 1.85f, 0f), new Vector3(0.3f, 0.55f, 0.3f), mCactus);
            }
            if (variant > 0.55f)
            {
                Capsule("ArmR_Out", c, new Vector3(0.4f, 1.8f, 0f), new Vector3(0.28f, 0.28f, 0.28f), mCactus, new Vector3(0f, 0f, 90f));
                Capsule("ArmR_Up", c, new Vector3(0.58f, 2.25f, 0f), new Vector3(0.28f, 0.45f, 0.28f), mCactus);
            }
        }

        /// <summary>Simple primitive horse with a pivot rig driven by <see cref="HorseAnimator"/>. Local +Z is forward.</summary>
        static void BuildHorse(Transform parent, string name, Vector3 pos, float yaw, Material coat, HorseAnimator.Mode mode,
            bool saddled, float wanderRadius = 12f)
        {
            var root = Group(name, parent, pos, new Vector3(0f, yaw, 0f));
            var t = root.transform;

            Capsule("Body", t, new Vector3(0f, 1.28f, 0f), new Vector3(0.72f, 0.95f, 0.82f), coat, new Vector3(90f, 0f, 0f));
            Sphere("Chest", t, new Vector3(0f, 1.3f, 0.7f), new Vector3(0.66f, 0.72f, 0.6f), coat);
            Sphere("Rump", t, new Vector3(0f, 1.36f, -0.72f), new Vector3(0.7f, 0.72f, 0.66f), coat);

            var legs = new Transform[4];
            var legPos = new[] { new Vector3(-0.2f, 1.05f, 0.66f), new Vector3(0.2f, 1.05f, 0.66f), new Vector3(-0.2f, 1.05f, -0.68f), new Vector3(0.2f, 1.05f, -0.68f) };
            for (int i = 0; i < 4; i++)
            {
                var pivot = Group(i < 2 ? "LegFront" : "LegBack", t, legPos[i]).transform;
                Capsule("Upper", pivot, new Vector3(0f, -0.25f, 0f), new Vector3(0.2f, 0.3f, 0.22f), coat);
                Cyl("Lower", pivot, new Vector3(0f, -0.7f, 0f), 0.1f, 0.55f, coat);
                Cyl("Hoof", pivot, new Vector3(0f, -1.0f, 0.01f), 0.13f, 0.1f, mMane);
                legs[i] = pivot;
            }

            var neck = Group("NeckPivot", t, new Vector3(0f, 1.5f, 0.82f), new Vector3(35f, 0f, 0f)).transform;
            Capsule("Neck", neck, new Vector3(0f, 0.4f, 0f), new Vector3(0.34f, 0.48f, 0.42f), coat);
            WBox("Mane", neck, new Vector3(0f, 0.42f, -0.18f), new Vector3(0.06f, 0.8f, 0.1f), mMane, collider: false);
            var head = Group("HeadPivot", neck, new Vector3(0f, 0.82f, 0.02f), new Vector3(80f, 0f, 0f)).transform;
            Capsule("Head", head, new Vector3(0f, 0.3f, 0f), new Vector3(0.24f, 0.34f, 0.28f), coat);
            Capsule("Muzzle", head, new Vector3(0f, 0.56f, 0.02f), new Vector3(0.2f, 0.14f, 0.22f), coat);
            for (int side = -1; side <= 1; side += 2)
            {
                Capsule("Ear", head, new Vector3(side * 0.07f, 0.02f, -0.12f), new Vector3(0.05f, 0.08f, 0.04f), coat, new Vector3(-60f, 0f, side * 15f));
                Sphere("Eye", head, new Vector3(side * 0.11f, 0.2f, -0.06f), Vector3.one * 0.04f, mEbony);
            }

            var tail = Group("TailPivot", t, new Vector3(0f, 1.55f, -1.02f), new Vector3(-155f, 0f, 0f)).transform;
            Capsule("Tail", tail, new Vector3(0f, 0.38f, 0f), new Vector3(0.12f, 0.42f, 0.1f), mMane);

            if (saddled)
            {
                WBox("Blanket", t, new Vector3(0f, 1.66f, 0.05f), new Vector3(0.78f, 0.04f, 0.7f), mCloth, collider: false);
                WBox("Saddle", t, new Vector3(0f, 1.72f, 0.05f), new Vector3(0.42f, 0.1f, 0.55f), mSaddle, collider: false);
                Cyl("Horn", t, new Vector3(0f, 1.82f, 0.28f), 0.06f, 0.12f, mSaddle);
                WBox("Stirrup", t, new Vector3(0.4f, 1.2f, 0.05f), new Vector3(0.03f, 0.5f, 0.06f), mSaddle, collider: false);
                WBox("Stirrup", t, new Vector3(-0.4f, 1.2f, 0.05f), new Vector3(0.03f, 0.5f, 0.06f), mSaddle, collider: false);
            }

            var anim = root.AddComponent<HorseAnimator>();
            anim.mode = mode;
            anim.neck = neck;
            anim.tail = tail;
            anim.legs = legs;
            anim.home = pos;
            anim.wanderRadius = wanderRadius;
        }
    }
}
