using System;
using System.Collections.Generic;
using System.IO;
using SlabsSaloon.Environment;
using SlabsSaloon.Player;
using SlabsSaloon.Table;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static SlabsSaloon.EditorTools.BuildKit;

namespace SlabsSaloon.EditorTools
{
    /// <summary>
    /// Generates the Saloon scene procedurally: room, centre card table with seven seats, bar, piano corner,
    /// furniture, lighting, post-processing, desert exterior with horses and tumbleweeds, and a first-person player.
    ///
    /// Menu: Slab's Saloon ▸ Build Saloon Scene.
    /// Command line: -executeMethod SlabsSaloon.EditorTools.SaloonBuilder.BuildFromCommandLine [-previewDir path]
    /// </summary>
    public static partial class SaloonBuilder
    {
        public const string ScenePath = SaloonAssets.Root + "/Scenes/Saloon.unity";
        public const string VolumeProfilePath = SaloonAssets.SettingsDir + "/SaloonVolumeProfile.asset";

        // Room dimensions (metres). Origin = floor centre = table centre.
        const float W = 20f;   // x
        const float D = 16f;   // z
        const float H = 5f;    // ceiling height
        const float WallT = 0.3f;
        const float ExteriorGroundY = -0.35f;

        static readonly Color WarmLight = new Color(1f, 0.72f, 0.42f);
        static readonly Color CandleLight = new Color(1f, 0.72f, 0.45f);

        // Materials (filled in CreateMaterials)
        static Material mFloor, mCeiling, mWallpaper, mWoodDark, mWoodMed, mWoodPolished, mWoodRed, mFelt, mFeltDark,
            mBrass, mIron, mGlass, mBottleAmber, mBottleGreen, mBottleClear, mFlame, mLampGlow, mRug, mSand, mRock,
            mCactus, mCloth, mLeather, mPaper, mPoster, mPainting, mIvory, mEbony, mMirror, mChipRed, mChipWhite,
            mChipBlue, mChipBlack, mCardBack, mTumbleweed, mHorseBrown, mHorseChestnut, mHorseBlack, mHorseGrey,
            mMane, mSaddle, mPlaster, mSignText, mDust, mSiding;

        [MenuItem("Slab's Saloon/Build Saloon Scene", priority = 0)]
        public static void BuildMenu()
        {
            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("Rebuild Saloon scene?",
                    "This regenerates " + ScenePath + " from code. Manual edits made inside that scene will be lost.\n\n" +
                    "Materials and textures you've tweaked are kept.", "Rebuild", "Cancel"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        [MenuItem("Slab's Saloon/Rebuild Scene + Reset Materials", priority = 1)]
        public static void BuildForceMenu()
        {
            if (!EditorUtility.DisplayDialog("Reset materials and rebuild?",
                    "Regenerates the Saloon scene AND overwrites all generated textures and materials.", "Reset & Rebuild", "Cancel"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SaloonAssets.ForceRegenerate = true;
            try { Build(); }
            finally { SaloonAssets.ForceRegenerate = false; }
        }

        [MenuItem("Slab's Saloon/Open Saloon Scene", priority = 20)]
        public static void OpenScene()
        {
            if (!File.Exists(ScenePath)) { BuildMenu(); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }

        /// <summary>Batch-mode entry point. Builds the scene and optionally renders preview images.</summary>
        public static void BuildFromCommandLine()
        {
            string previewDir = null;
            bool force = false;
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-previewDir" && i + 1 < args.Length) previewDir = args[i + 1];
                if (args[i] == "-resetMaterials") force = true;
            }
            SaloonAssets.ForceRegenerate = force;
            try
            {
                Build();
                if (!string.IsNullOrEmpty(previewDir)) CapturePreviews(previewDir);
                Debug.Log("[SaloonBuilder] Batch build finished OK.");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
            finally { SaloonAssets.ForceRegenerate = false; }
        }

        public static void Build()
        {
            SaloonAssets.Reset();
            _textMaterial = null;
            SaloonAssets.EnsureFolders();
            CreateMaterials();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var env = new GameObject("Environment").transform;
            var interior = Group("Interior", env).transform;
            var exterior = Group("Exterior", env).transform;
            var lighting = new GameObject("Lighting").transform;

            BuildRoom(interior);
            var table = BuildCardTable(interior);
            BuildChandelier(interior);
            BuildBar(interior);
            BuildPianoCorner(interior);
            BuildSideTables(interior);
            BuildDecorations(interior);
            BuildExterior(exterior);
            BuildLighting(lighting, interior);
            BuildAtmosphere(lighting);
            BuildPlayer(table);

            MarkStatic(interior.gameObject);
            MarkStatic(exterior.gameObject);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            RegisterInBuildSettings();
            Debug.Log($"[SaloonBuilder] Built {ScenePath}");
        }

        static void RegisterInBuildSettings()
        {
            var list = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
            foreach (var s in EditorBuildSettings.scenes)
            {
                if (s.path == ScenePath) continue;
                list.Add(new EditorBuildSettingsScene(s.path, false));
            }
            EditorBuildSettings.scenes = list.ToArray();
        }

        // ================================================================== Materials

        static void CreateMaterials()
        {
            var grain = SaloonAssets.WoodGrain();
            var planks = SaloonAssets.FloorPlanks();
            var felt = SaloonAssets.Felt();
            var sand = SaloonAssets.Sand();
            var plaster = SaloonAssets.Plaster();

            mFloor = SaloonAssets.Lit("M_FloorPlanks", new Color(0.66f, 0.46f, 0.3f), 0.32f, 0f, planks, new Vector2(0.5f, 0.5f));
            mCeiling = SaloonAssets.Lit("M_CeilingPlanks", new Color(0.3f, 0.2f, 0.13f), 0.2f, 0f, planks, new Vector2(0.5f, 0.5f));
            mWallpaper = SaloonAssets.Lit("M_Wallpaper", new Color(0.92f, 0.9f, 0.88f), 0.18f, 0f, SaloonAssets.Wallpaper(), new Vector2(0.6f, 0.6f));
            mWoodDark = SaloonAssets.Lit("M_WoodDark", new Color(0.32f, 0.2f, 0.12f), 0.4f, 0f, grain, new Vector2(1f, 0.5f));
            mWoodMed = SaloonAssets.Lit("M_WoodMedium", new Color(0.5f, 0.32f, 0.18f), 0.38f, 0f, grain, new Vector2(1f, 0.5f));
            mWoodPolished = SaloonAssets.Lit("M_WoodPolished", new Color(0.42f, 0.2f, 0.1f), 0.78f, 0f, grain, new Vector2(1f, 0.5f));
            mWoodRed = SaloonAssets.Lit("M_WoodMahogany", new Color(0.36f, 0.13f, 0.08f), 0.68f, 0f, grain, new Vector2(1f, 0.5f));
            mFelt = SaloonAssets.Lit("M_Felt", new Color(0.08f, 0.34f, 0.17f), 0.08f, 0f, felt, new Vector2(2f, 2f));
            mFeltDark = SaloonAssets.Lit("M_FeltDark", new Color(0.06f, 0.27f, 0.14f), 0.06f, 0f, felt, new Vector2(2f, 2f));
            mBrass = SaloonAssets.Lit("M_Brass", new Color(0.85f, 0.62f, 0.3f), 0.72f, 1f);
            mIron = SaloonAssets.Lit("M_Iron", new Color(0.12f, 0.11f, 0.1f), 0.45f, 0.85f);
            mGlass = SaloonAssets.Transparent("M_WindowGlass", new Color(0.8f, 0.85f, 0.8f, 0.08f), 0.96f);
            mBottleAmber = SaloonAssets.Transparent("M_BottleAmber", new Color(0.65f, 0.3f, 0.05f, 0.72f), 0.92f);
            mBottleGreen = SaloonAssets.Transparent("M_BottleGreen", new Color(0.12f, 0.38f, 0.12f, 0.72f), 0.92f);
            mBottleClear = SaloonAssets.Transparent("M_BottleClear", new Color(0.85f, 0.85f, 0.8f, 0.35f), 0.95f);
            mFlame = SaloonAssets.Lit("M_Flame", Color.black, 0f, 0f, null, null, new Color(4f, 2.2f, 0.7f));
            mLampGlow = SaloonAssets.Lit("M_LampGlow", new Color(1f, 0.85f, 0.6f), 0.5f, 0f, null, null, new Color(2.6f, 1.6f, 0.7f));
            mRug = SaloonAssets.Lit("M_Rug", new Color(0.82f, 0.78f, 0.75f), 0.05f, 0f, SaloonAssets.Rug());
            mSand = SaloonAssets.Lit("M_Sand", new Color(0.85f, 0.66f, 0.45f), 0.08f, 0f, sand, new Vector2(0.2f, 0.2f));
            mRock = SaloonAssets.Lit("M_MesaRock", new Color(0.62f, 0.3f, 0.18f), 0.1f, 0f, sand, new Vector2(6f, 3f));
            mCactus = SaloonAssets.Lit("M_Cactus", new Color(0.24f, 0.38f, 0.2f), 0.2f);
            mCloth = SaloonAssets.Lit("M_VelvetRed", new Color(0.42f, 0.05f, 0.05f), 0.25f, 0f, felt, new Vector2(1f, 1f));
            mLeather = SaloonAssets.Lit("M_Leather", new Color(0.24f, 0.11f, 0.06f), 0.45f, 0f, felt, new Vector2(1f, 1f));
            mPaper = SaloonAssets.Lit("M_Paper", new Color(0.9f, 0.86f, 0.75f), 0.15f);
            mPoster = SaloonAssets.Lit("M_WantedPoster", Color.white, 0.1f, 0f, SaloonAssets.Poster());
            mPainting = SaloonAssets.Lit("M_DesertPainting", Color.white, 0.25f, 0f, SaloonAssets.Painting());
            mIvory = SaloonAssets.Lit("M_Ivory", new Color(0.92f, 0.88f, 0.78f), 0.6f);
            mEbony = SaloonAssets.Lit("M_Ebony", new Color(0.04f, 0.03f, 0.03f), 0.75f);
            mMirror = SaloonAssets.Lit("M_Mirror", new Color(0.55f, 0.5f, 0.42f), 0.96f, 1f);
            mChipRed = SaloonAssets.Lit("M_ChipRed", new Color(0.62f, 0.07f, 0.06f), 0.55f);
            mChipWhite = SaloonAssets.Lit("M_ChipWhite", new Color(0.88f, 0.85f, 0.78f), 0.55f);
            mChipBlue = SaloonAssets.Lit("M_ChipBlue", new Color(0.08f, 0.15f, 0.42f), 0.55f);
            mChipBlack = SaloonAssets.Lit("M_ChipBlack", new Color(0.05f, 0.05f, 0.05f), 0.55f);
            mCardBack = SaloonAssets.Lit("M_CardBack", new Color(0.55f, 0.1f, 0.08f), 0.35f);
            mTumbleweed = SaloonAssets.Lit("M_Tumbleweed", new Color(0.52f, 0.4f, 0.24f), 0.05f);
            mHorseBrown = SaloonAssets.Lit("M_HorseBay", new Color(0.32f, 0.17f, 0.08f), 0.35f);
            mHorseChestnut = SaloonAssets.Lit("M_HorseChestnut", new Color(0.55f, 0.26f, 0.1f), 0.35f);
            mHorseBlack = SaloonAssets.Lit("M_HorseBlack", new Color(0.07f, 0.06f, 0.06f), 0.4f);
            mHorseGrey = SaloonAssets.Lit("M_HorseGrey", new Color(0.62f, 0.6f, 0.56f), 0.3f);
            mMane = SaloonAssets.Lit("M_Mane", new Color(0.06f, 0.04f, 0.03f), 0.2f);
            mSaddle = SaloonAssets.Lit("M_Saddle", new Color(0.35f, 0.17f, 0.07f), 0.5f);
            mSiding = SaloonAssets.Lit("M_SidingWeathered", new Color(0.52f, 0.42f, 0.33f), 0.12f, 0f, planks, new Vector2(0.45f, 0.3f));
            mPlaster = SaloonAssets.Lit("M_Plaster", new Color(0.72f, 0.6f, 0.45f), 0.1f, 0f, plaster, new Vector2(0.5f, 0.5f));
            mSignText = SaloonAssets.Lit("M_SignGold", new Color(0.95f, 0.72f, 0.3f), 0.8f, 1f, null, null, new Color(0.35f, 0.22f, 0.06f));
            mDust = SaloonAssets.Particle("M_DustMote", SaloonAssets.SoftDot(), new Color(1f, 0.85f, 0.6f, 0.35f));
        }

        // ================================================================== Room shell

        struct Opening
        {
            public float x, width, bottom, top;
            public Opening(float x, float width, float bottom, float top) { this.x = x; this.width = width; this.bottom = bottom; this.top = top; }
        }

        static void BuildRoom(Transform parent)
        {
            var room = Group("Room", parent).transform;

            WBox("Floor", room, new Vector3(0f, -0.05f, 0f), new Vector3(W, 0.1f, D), mFloor);
            WBox("Ceiling", room, new Vector3(0f, H + 0.05f, 0f), new Vector3(W, 0.1f, D), mCeiling);

            var beams = Group("CeilingBeams", room).transform;
            for (float x = -7.5f; x <= 7.51f; x += 2.5f)
                WBox("Beam", beams, new Vector3(x, H - 0.16f, 0f), new Vector3(0.26f, 0.32f, D), mWoodDark, collider: false);
            WBox("RidgeBeam", beams, new Vector3(0f, H - 0.38f, 0f), new Vector3(W, 0.22f, 0.3f), mWoodDark, collider: false);

            // Support posts framing the centre table
            var posts = Group("Posts", room).transform;
            foreach (var p in new[] { new Vector2(-5f, -4.2f), new Vector2(5f, -4.2f), new Vector2(-5f, 3.6f), new Vector2(5f, 3.6f) })
            {
                var post = Group("Post", posts, new Vector3(p.x, 0f, p.y)).transform;
                WBox("Shaft", post, new Vector3(0f, H * 0.5f, 0f), new Vector3(0.24f, H, 0.24f), mWoodDark);
                WBox("Base", post, new Vector3(0f, 0.15f, 0f), new Vector3(0.34f, 0.3f, 0.34f), mWoodMed, collider: false);
                WBox("Capital", post, new Vector3(0f, H - 0.42f, 0f), new Vector3(0.34f, 0.12f, 0.34f), mWoodMed, collider: false);
                var brace = SaloonAssets.Lathe("Brace", new[] { new Vector2(0f, 0f), new Vector2(0.05f, 0f), new Vector2(0.05f, 0.9f), new Vector2(0f, 0.9f) }, 6);
                MeshObj("BraceL", post, brace, mWoodDark, new Vector3(0f, H - 0.9f, 0f), new Vector3(0f, 0f, 45f));
                MeshObj("BraceR", post, brace, mWoodDark, new Vector3(0f, H - 0.9f, 0f), new Vector3(0f, 0f, -45f));
            }

            float door = 2.0f;
            var winH = new Vector2(1.0f, 2.85f);

            // South wall: entrance + two windows
            BuildWall(room, "Wall_South", new Vector3(0f, 0f, -D * 0.5f), 0f, W,
                new[] { new Opening(-5.5f, 1.8f, winH.x, winH.y), new Opening(0f, door, 0f, 2.9f), new Opening(5.5f, 1.8f, winH.x, winH.y) },
                doorIndex: 1);
            // North wall: behind the bar, solid
            BuildWall(room, "Wall_North", new Vector3(0f, 0f, D * 0.5f), 180f, W, new Opening[0]);
            // West wall (x = -10). Local x maps to world -z.
            BuildWall(room, "Wall_West", new Vector3(-W * 0.5f, 0f, 0f), 90f, D,
                new[] { new Opening(-1.5f, 1.8f, winH.x, winH.y), new Opening(3.2f, 1.8f, winH.x, winH.y) });
            // East wall (x = +10). Local x maps to world +z.
            BuildWall(room, "Wall_East", new Vector3(W * 0.5f, 0f, 0f), -90f, D,
                new[] { new Opening(-3.2f, 1.8f, winH.x, winH.y), new Opening(1.5f, 1.8f, winH.x, winH.y) });
        }

        static void BuildWall(Transform parent, string name, Vector3 pos, float yaw, float length, Opening[] openings, int doorIndex = -1)
        {
            var wall = Group(name, parent, pos, new Vector3(0f, yaw, 0f)).transform;
            Array.Sort(openings, (a, b) => a.x.CompareTo(b.x));

            float half = length * 0.5f;
            float cursor = -half;
            const float z = -WallT * 0.5f; // wall sits just outside the room boundary

            var shell = Group("Shell", wall).transform;
            var trim = Group("Trim", wall).transform;

            void Solid(string n, float x0, float x1, float y0, float y1)
            {
                if (x1 - x0 < 0.001f || y1 - y0 < 0.001f) return;
                var c = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, z);
                WBox(n, shell, c, new Vector3(x1 - x0, y1 - y0, WallT), mWallpaper);
                // Weathered board-and-batten siding on the outside face.
                WBox(n + "_Siding", shell, new Vector3(c.x, c.y, -WallT - 0.02f), new Vector3(x1 - x0, y1 - y0, 0.04f), mSiding, collider: false);
            }

            foreach (var o in openings)
            {
                float x0 = o.x - o.width * 0.5f, x1 = o.x + o.width * 0.5f;
                Solid("Panel", cursor, x0, 0f, H);
                Solid("Below", x0, x1, 0f, o.bottom);
                Solid("Above", x0, x1, o.top, H);
                cursor = x1;
            }
            Solid("Panel", cursor, half, 0f, H);

            // Wainscoting, chair rail, baseboard and crown moulding, split around the door.
            var spans = new List<Vector2>();
            float s = -half;
            for (int i = 0; i < openings.Length; i++)
            {
                if (openings[i].bottom > 0.01f) continue;
                spans.Add(new Vector2(s, openings[i].x - openings[i].width * 0.5f - 0.12f));
                s = openings[i].x + openings[i].width * 0.5f + 0.12f;
            }
            spans.Add(new Vector2(s, half));
            foreach (var span in spans)
            {
                float len = span.y - span.x;
                if (len <= 0.01f) continue;
                float cx = (span.x + span.y) * 0.5f;
                WBox("Wainscot", trim, new Vector3(cx, 0.5f, 0.03f), new Vector3(len, 1.0f, 0.06f), mWoodMed, collider: false);
                WBox("ChairRail", trim, new Vector3(cx, 1.02f, 0.06f), new Vector3(len, 0.07f, 0.08f), mWoodDark, collider: false);
                WBox("Baseboard", trim, new Vector3(cx, 0.09f, 0.075f), new Vector3(len, 0.18f, 0.03f), mWoodDark, collider: false);
                // Raised panels on the wainscot
                int count = Mathf.Max(1, Mathf.RoundToInt(len / 1.1f));
                float pw = len / count;
                for (int i = 0; i < count; i++)
                {
                    float px = span.x + pw * (i + 0.5f);
                    WBox("Panel", trim, new Vector3(px, 0.55f, 0.07f), new Vector3(pw - 0.22f, 0.55f, 0.025f), mWoodDark, collider: false);
                }
            }
            WBox("Crown", trim, new Vector3(0f, H - 0.08f, 0.06f), new Vector3(length, 0.16f, 0.12f), mWoodDark, collider: false);

            // Openings: windows and door frames
            for (int i = 0; i < openings.Length; i++)
            {
                var o = openings[i];
                if (o.bottom < 0.01f) BuildDoorway(wall, o);
                else BuildWindow(wall, o);
            }
        }

        static void BuildWindow(Transform wall, Opening o)
        {
            var win = Group("Window", wall, new Vector3(o.x, 0f, 0f)).transform;
            float w = o.width, h = o.top - o.bottom, cy = (o.top + o.bottom) * 0.5f;
            const float fz = -WallT * 0.5f;
            const float ft = 0.09f;

            // Frame
            WBox("FrameTop", win, new Vector3(0f, o.top - ft * 0.5f, fz), new Vector3(w, ft, WallT + 0.04f), mWoodDark, collider: false);
            WBox("FrameBottom", win, new Vector3(0f, o.bottom + ft * 0.5f, fz), new Vector3(w, ft, WallT + 0.04f), mWoodDark, collider: false);
            WBox("FrameL", win, new Vector3(-w * 0.5f + ft * 0.5f, cy, fz), new Vector3(ft, h, WallT + 0.04f), mWoodDark, collider: false);
            WBox("FrameR", win, new Vector3(w * 0.5f - ft * 0.5f, cy, fz), new Vector3(ft, h, WallT + 0.04f), mWoodDark, collider: false);
            // Mullions
            WBox("MullionV", win, new Vector3(0f, cy, fz), new Vector3(0.05f, h, 0.06f), mWoodDark, collider: false);
            WBox("MullionH1", win, new Vector3(0f, o.bottom + h * 0.36f, fz), new Vector3(w, 0.05f, 0.06f), mWoodDark, collider: false);
            WBox("MullionH2", win, new Vector3(0f, o.bottom + h * 0.68f, fz), new Vector3(w, 0.05f, 0.06f), mWoodDark, collider: false);
            // Glass (blocks the player, doesn't block the sun)
            var glass = WBox("Glass", win, new Vector3(0f, cy, fz), new Vector3(w - 0.1f, h - 0.1f, 0.015f), mGlass);
            NoShadows(glass);
            // Sill and apron
            WBox("Sill", win, new Vector3(0f, o.bottom - 0.03f, 0.08f), new Vector3(w + 0.3f, 0.06f, 0.24f), mWoodMed, collider: false);
            // Curtains + valance
            WBox("CurtainL", win, new Vector3(-w * 0.5f - 0.12f, cy + 0.05f, 0.14f), new Vector3(0.38f, h + 0.5f, 0.06f), mCloth, collider: false);
            WBox("CurtainR", win, new Vector3(w * 0.5f + 0.12f, cy + 0.05f, 0.14f), new Vector3(0.38f, h + 0.5f, 0.06f), mCloth, collider: false);
            WBox("Valance", win, new Vector3(0f, o.top + 0.22f, 0.16f), new Vector3(w + 0.8f, 0.36f, 0.08f), mCloth, collider: false);
            Cyl("CurtainRod", win, new Vector3(0f, o.top + 0.42f, 0.16f), 0.035f, w + 1.0f, mBrass, new Vector3(0f, 0f, 90f));
        }

        static void BuildDoorway(Transform wall, Opening o)
        {
            var dw = Group("Entrance", wall, new Vector3(o.x, 0f, 0f)).transform;
            float w = o.width;
            const float fz = -WallT * 0.5f;
            WBox("FrameTop", dw, new Vector3(0f, o.top + 0.06f, fz), new Vector3(w + 0.3f, 0.12f, WallT + 0.08f), mWoodDark, collider: false);
            WBox("FrameL", dw, new Vector3(-w * 0.5f - 0.07f, o.top * 0.5f, fz), new Vector3(0.14f, o.top, WallT + 0.08f), mWoodDark, collider: false);
            WBox("FrameR", dw, new Vector3(w * 0.5f + 0.07f, o.top * 0.5f, fz), new Vector3(0.14f, o.top, WallT + 0.08f), mWoodDark, collider: false);
            WBox("Threshold", dw, new Vector3(0f, 0.005f, fz), new Vector3(w, 0.02f, WallT), mWoodMed, collider: false);

            // Batwing doors: two leaves hinged at the frame, gently swaying.
            for (int side = -1; side <= 1; side += 2)
            {
                var hinge = Group(side < 0 ? "DoorLeafL" : "DoorLeafR", dw, new Vector3(side * w * 0.5f, 0f, 0.02f), new Vector3(0f, side * 8f, 0f));
                var sway = hinge.AddComponent<GentleSway>();
                sway.amplitude = 3.5f; sway.period = 3.4f + side * 0.4f; sway.phase = side * 0.3f;
                float lw = w * 0.5f - 0.04f;
                var leaf = Group("Leaf", hinge.transform, new Vector3(-side * lw * 0.5f, 0f, 0f)).transform;
                WBox("Stile_Outer", leaf, new Vector3(side * (lw * 0.5f - 0.04f), 1.35f, 0f), new Vector3(0.08f, 1.3f, 0.05f), mWoodMed, collider: false);
                WBox("Stile_Inner", leaf, new Vector3(-side * (lw * 0.5f - 0.04f), 1.35f, 0f), new Vector3(0.08f, 1.3f, 0.05f), mWoodMed, collider: false);
                WBox("RailBottom", leaf, new Vector3(0f, 0.74f, 0f), new Vector3(lw, 0.1f, 0.05f), mWoodMed, collider: false);
                WBox("RailMid", leaf, new Vector3(0f, 1.3f, 0f), new Vector3(lw, 0.08f, 0.05f), mWoodMed, collider: false);
                WBox("RailTop", leaf, new Vector3(0f, 1.97f, 0f), new Vector3(lw, 0.1f, 0.05f), mWoodMed, collider: false);
                WBox("PanelLow", leaf, new Vector3(0f, 1.02f, 0f), new Vector3(lw - 0.1f, 0.48f, 0.025f), mWoodDark, collider: false);
                for (int i = 0; i < 5; i++)
                {
                    float sx = -lw * 0.5f + 0.1f + i * (lw - 0.2f) / 4f;
                    WBox("Louvre", leaf, new Vector3(sx, 1.63f, 0f), new Vector3(0.035f, 0.6f, 0.03f), mWoodDark, collider: false);
                }
            }
        }

        // ================================================================== Lighting + atmosphere

        static void BuildLighting(Transform parent, Transform interior)
        {
            // Late-afternoon sun from the south-west, raking through the west windows.
            var sunGo = Group("Sun", parent, new Vector3(0f, 30f, 0f), new Vector3(33f, 62f, 0f));
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.78f, 0.52f);
            sun.intensity = 3.2f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.95f;
            RenderSettings.sun = sun;

            // Wall lanterns
            var lanterns = Group("WallLanterns", interior).transform;
            var lanternSpots = new (Vector3 pos, float yaw)[]
            {
                (new Vector3(-W * 0.5f + 0.02f, 2.45f, -5.6f), 90f),
                (new Vector3(-W * 0.5f + 0.02f, 2.45f, -0.85f), 90f),
                (new Vector3(W * 0.5f - 0.02f, 2.45f, -5.6f), -90f),
                (new Vector3(W * 0.5f - 0.02f, 2.45f, -0.85f), -90f),
                (new Vector3(-2.6f, 2.45f, -D * 0.5f + 0.02f), 0f),
                (new Vector3(2.6f, 2.45f, -D * 0.5f + 0.02f), 0f),
            };
            foreach (var (pos, yaw) in lanternSpots) BuildWallLantern(lanterns, pos, yaw);

            // Fill: a very soft warm bounce from the floor area, no shadows.
            var fill = PointLight("WarmBounceFill", parent, new Vector3(0f, 2.6f, -1f), new Color(1f, 0.78f, 0.55f), 1.6f, 18f);
            fill.renderMode = LightRenderMode.Auto;

            // Reflection probe for the polished wood, brass and the bar mirror.
            var probeGo = Group("ReflectionProbe", parent, new Vector3(0f, 2.2f, 0f));
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.size = new Vector3(W, H, D);
            probe.boxProjection = true;
            probe.intensity = 0.8f;
            probe.resolution = 256;

            // Ambient: warm, low, interior-friendly.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.56f, 0.48f, 0.4f);
            RenderSettings.ambientEquatorColor = new Color(0.42f, 0.32f, 0.24f);
            RenderSettings.ambientGroundColor = new Color(0.17f, 0.13f, 0.1f);
            var ambient = Group("AmbientLight", parent).AddComponent<AmbientLightRig>();
            ambient.sky = RenderSettings.ambientSkyColor;
            ambient.equator = RenderSettings.ambientEquatorColor;
            ambient.ground = RenderSettings.ambientGroundColor;
            ambient.Apply();
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 0.6f;

            // Sky
            var sky = new Material(Shader.Find("Skybox/Procedural")) { name = "M_DesertSky" };
            sky.SetFloat("_SunSize", 0.045f);
            sky.SetFloat("_SunSizeConvergence", 6f);
            sky.SetFloat("_AtmosphereThickness", 1.25f);
            sky.SetColor("_SkyTint", new Color(0.55f, 0.6f, 0.7f));
            sky.SetColor("_GroundColor", new Color(0.55f, 0.42f, 0.3f));
            sky.SetFloat("_Exposure", 1.15f);
            string skyPath = $"{SaloonAssets.MatDir}/M_DesertSky.mat";
            var existingSky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (existingSky == null || SaloonAssets.ForceRegenerate)
            {
                if (existingSky != null) { EditorUtility.CopySerialized(sky, existingSky); sky = existingSky; }
                else AssetDatabase.CreateAsset(sky, skyPath);
            }
            else sky = existingSky;
            RenderSettings.skybox = sky;

            // Distance haze for the desert.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.86f, 0.66f, 0.5f);
            RenderSettings.fogDensity = 0.0042f;
        }

        static void BuildWallLantern(Transform parent, Vector3 pos, float yaw)
        {
            var root = Group("Lantern", parent, pos, new Vector3(0f, yaw, 0f)).transform;
            WBox("Backplate", root, new Vector3(0f, 0.05f, 0.02f), new Vector3(0.14f, 0.3f, 0.03f), mIron, collider: false);
            WBox("Arm", root, new Vector3(0f, 0.12f, 0.15f), new Vector3(0.03f, 0.03f, 0.26f), mIron, collider: false);
            var body = Group("Body", root.transform, new Vector3(0f, 0f, 0.28f)).transform;
            MeshObj("Chimney", body, SaloonAssets.Lathe("LanternGlass", new[]
            {
                new Vector2(0f, -0.14f), new Vector2(0.06f, -0.14f), new Vector2(0.075f, -0.06f), new Vector2(0.07f, 0.04f),
                new Vector2(0.04f, 0.1f), new Vector2(0f, 0.1f)
            }, 16), mLampGlow, Vector3.zero);
            MeshObj("Cap", body, SaloonAssets.Lathe("LanternCap", new[]
            {
                new Vector2(0f, 0.09f), new Vector2(0.06f, 0.09f), new Vector2(0.03f, 0.16f), new Vector2(0f, 0.17f)
            }, 12), mIron, Vector3.zero);
            Cyl("Base", body, new Vector3(0f, -0.16f, 0f), 0.13f, 0.04f, mBrass);
            var l = PointLight("Light", body, new Vector3(0f, -0.02f, 0.05f), CandleLight, 4.5f, 7.5f);
            var f = l.gameObject.AddComponent<LightFlicker>();
            f.amount = 0.1f;
            NoShadows(root.gameObject);
        }

        static void BuildAtmosphere(Transform parent)
        {
            // Global post-processing volume
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null || SaloonAssets.ForceRegenerate)
            {
                if (profile != null) AssetDatabase.DeleteAsset(VolumeProfilePath);
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);

                var tone = profile.Add<Tonemapping>(true);
                tone.mode.Override(TonemappingMode.ACES);

                var bloom = profile.Add<Bloom>(true);
                bloom.threshold.Override(1.0f);
                bloom.intensity.Override(0.65f);
                bloom.scatter.Override(0.68f);
                bloom.tint.Override(new Color(1f, 0.82f, 0.62f));

                var color = profile.Add<ColorAdjustments>(true);
                color.postExposure.Override(0.6f);
                color.contrast.Override(14f);
                color.saturation.Override(-4f);
                color.colorFilter.Override(new Color(1f, 0.97f, 0.93f));

                var wb = profile.Add<WhiteBalance>(true);
                wb.temperature.Override(3f);

                var lgg = profile.Add<LiftGammaGain>(true);
                lgg.lift.Override(new Vector4(1f, 0.96f, 0.9f, -0.02f));
                lgg.gain.Override(new Vector4(1f, 0.97f, 0.92f, 0.02f));

                var vig = profile.Add<Vignette>(true);
                vig.intensity.Override(0.28f);
                vig.smoothness.Override(0.42f);
                vig.color.Override(new Color(0.08f, 0.03f, 0.01f));

                var grain = profile.Add<FilmGrain>(true);
                grain.type.Override(FilmGrainLookup.Thin1);
                grain.intensity.Override(0.18f);

                foreach (var c in profile.components)
                {
                    c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                    AssetDatabase.AddObjectToAsset(c, profile);
                }
                EditorUtility.SetDirty(profile);
                AssetDatabase.SaveAssets();
            }

            var volGo = Group("PostProcessVolume", parent);
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;
            vol.sharedProfile = profile;

            // Dust motes drifting in the warm air.
            var dustGo = Group("DustMotes", parent, new Vector3(0f, 2.2f, 0f));
            var ps = dustGo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 10f;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(8f, 14f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.01f, 0.04f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.03f);
            main.startColor = new Color(1f, 0.85f, 0.6f, 0.5f);
            main.maxParticles = 600;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 45f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(W - 2f, 3.6f, D - 2f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.05f;
            noise.frequency = 0.2f;
            noise.scrollSpeed = 0.05f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            var psr = dustGo.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = mDust;
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;
        }

        // ================================================================== Player

        static void BuildPlayer(CardTable table)
        {
            var player = new GameObject("Player");
            player.transform.position = new Vector3(0f, 0.02f, -6.1f);
            player.transform.rotation = Quaternion.identity;
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.3f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.3f;

            var pivot = Group("CameraPivot", player.transform, new Vector3(0f, 1.65f, 0f), new Vector3(7f, 0f, 0f));
            var cam = pivot.AddComponent<Camera>();
            cam.tag = "MainCamera";
            pivot.tag = "MainCamera";
            cam.fieldOfView = 58f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 900f;
            cam.clearFlags = CameraClearFlags.Skybox;
            pivot.AddComponent<AudioListener>();
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;

            var fpc = player.AddComponent<FirstPersonController>();
            fpc.cameraPivot = pivot.transform;
            fpc.table = table;
        }

        // ================================================================== Preview capture (batch mode)

        public static void CapturePreviews(string dir)
        {
            Directory.CreateDirectory(dir);
            var table = UnityEngine.Object.FindAnyObjectByType<CardTable>();
            var shots = new List<(string name, Vector3 pos, Vector3 lookAt, float fov)>
            {
                ("01_entrance", new Vector3(0f, 1.67f, -6.1f), new Vector3(0f, 1.0f, 1.5f), 58f),
                ("02_overview", new Vector3(8.6f, 4.3f, -7.3f), new Vector3(0f, 0.6f, 0.5f), 62f),
                ("03_table_closeup", new Vector3(2.6f, 2.1f, -2.6f), new Vector3(0f, 0.8f, 0f), 50f),
                ("05_bar", new Vector3(-1.5f, 1.65f, 1.8f), new Vector3(2.5f, 1.5f, 7.5f), 60f),
                ("06_piano_corner", new Vector3(-4.2f, 1.7f, 0.5f), new Vector3(-9f, 1.0f, 5.2f), 60f),
                ("07_east_window", new Vector3(7.8f, 1.7f, -2.6f), new Vector3(16f, 1.0f, -1.2f), 60f),
                ("08_exterior", new Vector3(24f, 3.0f, -26f), new Vector3(6f, 1.5f, -2f), 55f),
            };
            if (table != null && table.GetSeat(0) != null)
            {
                var sv = table.GetSeat(0).seatView;
                shots.Add(("04_seat1_view", sv.position, sv.position + sv.forward * 5f, 62f));
            }

            var templateCam = Camera.main;
            foreach (var (name, pos, lookAt, fov) in shots)
            {
                var go = new GameObject("PreviewCam");
                var cam = go.AddComponent<Camera>();
                if (templateCam != null) cam.CopyFrom(templateCam);
                cam.fieldOfView = fov;
                go.transform.position = pos;
                go.transform.LookAt(lookAt);
                var data = cam.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = true;
                data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

                var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
                cam.targetTexture = rt;
                cam.Render();
                cam.Render(); // second pass lets temporal effects/probes settle
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
                RenderTexture.active = null;
                cam.targetTexture = null;
                UnityEngine.Object.DestroyImmediate(tex);
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(go);
            }
            Debug.Log($"[SaloonBuilder] Wrote {shots.Count} previews to {dir}");
        }
    }
}
