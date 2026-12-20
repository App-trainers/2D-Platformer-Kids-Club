using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using Unity.Cinemachine;

// Fixes the tile size (256px art -> 1x1 world unit per cell) and builds the level
// inside the scene's Tilemap. Run it from: Tools > Kids Club > Build Level.
// It can be run again at any time: it clears the old tiles and decorations first.
[InitializeOnLoad]
public static class KidsLevelBuilder
{
    const string ScenePath = "Assets/Scenes/SampleScene.unity";
    const string MapFolder = "Assets/Sprits/Map";
    const string Medium = MapFolder + "/Medium/";
    const string Small = MapFolder + "/Small/";
    const int TilePPU = 256;          // 256px tile -> 1 unit
    const float CellSize = 1f;        // must match TilePPU (256 / 256)
    const int GroundLayer = 6;        // "Ground" layer (PlayerController.groundLayer)
    const string PendingFlag = "BuildLevel.pending"; // project root, outside Assets

    // Ground height in cells: top row of the ground is y = GroundTop, bottom row is GroundTop - 1.
    const int GroundTop = -4;

    static TileBase topLeft, topRight, bottomLeft, bottomMid, bottomRight, midCenter, topSingle, bottomSingle;
    static TileBase[] topMids;

    static KidsLevelBuilder()
    {
        // One-shot auto run, used when the builder is first added to the project.
        if (!File.Exists(PendingFlag)) return;
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists(PendingFlag)) return;
            File.Delete(PendingFlag);
            Build();
        };
    }

    [MenuItem("Tools/Kids Club/Build Level")]
    public static void Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            scene = EditorSceneManager.OpenScene(ScenePath);
        }

        FixTileImportSettings();
        LoadTiles();

        var grid = GameObject.Find("Grid").GetComponent<Grid>();
        Undo.RecordObject(grid, "Build Level");
        grid.cellSize = new Vector3(CellSize, CellSize, 0);

        var tilemap = grid.GetComponentInChildren<Tilemap>();
        tilemap.gameObject.layer = GroundLayer;
        Undo.RegisterCompleteObjectUndo(tilemap, "Build Level");
        tilemap.ClearAllTiles();
        tilemap.tileAnchor = new Vector3(0.5f, 0.5f, 0);
        SetupColliders(tilemap.gameObject);
        tilemap.GetComponent<TilemapRenderer>().sortingOrder = 0;

        PaintLevel(tilemap);
        tilemap.CompressBounds();

        BuildEnvironment(tilemap);
        FixBackgroundAndPlayer();
        SetupCamera();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[KidsLevelBuilder] Level built: cell size 1x1, tiles at 256 PPU.");
    }

    // ---------------------------------------------------------------- tiles

    static void FixTileImportSettings()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { MapFolder }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            var settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);

            bool changed = imp.spritePixelsPerUnit != TilePPU
                || imp.wrapMode != TextureWrapMode.Clamp
                || imp.textureCompression != TextureImporterCompression.Uncompressed
                || settings.spriteMeshType != SpriteMeshType.FullRect;
            if (!changed) continue;

            // Everything goes through `settings`: SetTextureSettings overwrites PPU/wrap set directly on the importer.
            settings.spritePixelsPerUnit = TilePPU;
            settings.wrapMode = TextureWrapMode.Clamp;     // no bleeding between tiles
            settings.spriteMeshType = SpriteMeshType.FullRect;
            imp.SetTextureSettings(settings);
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }
    }

    static void LoadTiles()
    {
        topLeft = Load(Medium + "Top_Left 1.asset");
        topRight = Load(Medium + "Top_Right 1.asset");
        topMids = new[] { Load(Medium + "Top_Mid.asset"), Load(Medium + "Top_Mid_1.asset"), Load(Medium + "Top_Mid_2.asset") };
        bottomLeft = Load(Medium + "Bottom_Left 1.asset");
        bottomMid = Load(Medium + "Bottom_Mid 2.asset");
        bottomRight = Load(Medium + "Bottom_Right 1.asset");
        midCenter = Load(Medium + "Mid_Center 8.asset");
        topSingle = GetOrCreateTile(Small + "Top_Single .png", Small + "Top_Single.asset");
        bottomSingle = GetOrCreateTile(Small + "Bottom_Single.png", Small + "Bottom_Single.asset");
    }

    static TileBase Load(string path)
    {
        var t = AssetDatabase.LoadAssetAtPath<TileBase>(path);
        if (t == null) Debug.LogError("[KidsLevelBuilder] Missing tile: " + path);
        return t;
    }

    static TileBase GetOrCreateTile(string spritePath, string tilePath)
    {
        var tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
        if (tile != null) return tile;
        tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
        tile.colliderType = Tile.ColliderType.Sprite;
        AssetDatabase.CreateAsset(tile, tilePath);
        return tile;
    }

    static void SetupColliders(GameObject go)
    {
        var tc = GetOrAdd<TilemapCollider2D>(go);
        var rb = GetOrAdd<Rigidbody2D>(go);
        rb.bodyType = RigidbodyType2D.Static;
        var cc = GetOrAdd<CompositeCollider2D>(go);
        cc.geometryType = CompositeCollider2D.GeometryType.Polygons;
        tc.compositeOperation = Collider2D.CompositeOperation.Merge; // one smooth collider, no snagging on seams
    }

    static T GetOrAdd<T>(GameObject go) where T : Component
    {
        var c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    // ---------------------------------------------------------------- level layout (cells)

    // Level extent in cells / world units (1 cell = 1 unit).
    const int LeftCell = -15, RightCell = 130;
    const float LevelLeft = LeftCell * CellSize, LevelRight = (RightCell + 1) * CellSize;
    const float LevelWidth = LevelRight - LevelLeft, LevelCenterX = (LevelLeft + LevelRight) / 2f;

    static void PaintLevel(Tilemap tm)
    {
        // The player is ~2.5 cells tall and jumps ~5 cells high / ~10 cells far.

        // Section 1 - start meadow, then a three-step stair
        Ground(tm, LeftCell, 22);
        Hill(tm, 6, 10, 1);
        Hill(tm, 13, 19, 2);
        Hill(tm, 15, 17, 3);

        // pit (cells 23-26)

        // Section 2 - the "temple": a four-tier pyramid
        Ground(tm, 27, 48);
        Hill(tm, 31, 46, 1);
        Hill(tm, 33, 44, 2);
        Hill(tm, 35, 42, 3);
        Hill(tm, 37, 40, 4);

        // sky bridge: stepping platforms in an arc over a wide pit (cells 49-60)
        Floating(tm, 51, 52, GroundTop + 1);
        Floating(tm, 54, 54, GroundTop + 2);
        Floating(tm, 57, 58, GroundTop + 1);

        // Section 3 - hill, then a high platform to jump up to
        Ground(tm, 61, 90);
        Hill(tm, 66, 73, 2);
        Floating(tm, 76, 81, GroundTop + 5);

        // pit with one stepping stone (cells 91-94)
        Floating(tm, 92, 93, GroundTop + 1);

        // Section 4 - floating island bonus and the finish podium
        Ground(tm, 95, RightCell);
        Hill(tm, 100, 102, 1);
        Hill(tm, 110, 120, 1);
        Hill(tm, 112, 118, 2);
        Hill(tm, 114, 116, 3);
    }

    // Rolling hills behind the play area (no collision, tinted for depth).
    static void PaintBackHills(Tilemap tm)
    {
        (int x0, int x1, int h)[] hills =
        {
            (-24, -8, 3), (-12, 2, 4), (0, 14, 2), (9, 26, 5), (22, 34, 3), (30, 46, 4), (42, 56, 2),
            (52, 66, 5), (62, 76, 3), (72, 86, 4), (82, 94, 2), (90, 104, 3), (100, 112, 5), (108, 124, 3),
        };
        // Merge the overlapping hills into one height per column, then paint them as one floating
        // range with the same rounded 2-row bottom as the front ground (nothing hangs below the level).
        var top = new System.Collections.Generic.Dictionary<int, int>();
        foreach (var h in hills)
            for (int x = h.x0; x <= h.x1; x++)
                top[x] = top.TryGetValue(x, out var t) ? Mathf.Max(t, GroundTop + h.h) : GroundTop + h.h;

        int bottom = GroundTop - 1;
        foreach (var kv in top)
        {
            int x = kv.Key, yTop = kv.Value;
            int lt = top.TryGetValue(x - 1, out var l) ? l : NoTile;
            int rt = top.TryGetValue(x + 1, out var r) ? r : NoTile;
            for (int y = bottom; y <= yTop; y++)
            {
                TileBase tile;
                if (y == yTop) tile = lt < yTop ? topLeft : rt < yTop ? topRight : TopMid(x, y);
                else if (y == bottom) tile = lt == NoTile ? bottomLeft : rt == NoTile ? bottomRight : bottomMid;
                else tile = midCenter;
                tm.SetTile(new Vector3Int(x, y, 0), tile);
            }
        }
    }

    // Two-row ground strip with rounded ends.
    static void Ground(Tilemap tm, int x0, int x1) => Block(tm, x0, x1, GroundTop, 2);

    // Floating platform: 2 rows tall, top row at yTop.
    static void Floating(Tilemap tm, int x0, int x1, int yTop) => Block(tm, x0, x1, yTop, 2);

    static void Block(Tilemap tm, int x0, int x1, int yTop, int rows)
    {
        int yBottom = yTop - rows + 1;
        for (int x = x0; x <= x1; x++)
        {
            for (int y = yBottom; y <= yTop; y++)
            {
                TileBase t;
                if (x0 == x1)
                    t = y == yTop ? topSingle : y == yBottom ? bottomSingle : midCenter;
                else if (y == yTop)
                    t = x == x0 ? topLeft : x == x1 ? topRight : TopMid(x, y);
                else if (y == yBottom)
                    t = x == x0 ? bottomLeft : x == x1 ? bottomRight : bottomMid;
                else
                    t = midCenter;
                tm.SetTile(new Vector3Int(x, y, 0), t);
            }
        }
    }

    // Raises the ground by `height` cells between x0..x1 (fills the inside with dirt).
    static void Hill(Tilemap tm, int x0, int x1, int height)
    {
        int yTop = GroundTop + height;
        for (int x = x0; x <= x1; x++)
        {
            for (int y = GroundTop; y < yTop; y++)
                tm.SetTile(new Vector3Int(x, y, 0), midCenter);
            tm.SetTile(new Vector3Int(x, yTop, 0), x == x0 ? topLeft : x == x1 ? topRight : TopMid(x, yTop));
        }
    }

    static TileBase TopMid(int x, int y) => topMids[Mathf.Abs(x * 7 + y * 3) % topMids.Length];

    // World Y of the grass surface of a column whose top row is `cellY`.
    static float Surface(int cellY) => (cellY + 1) * CellSize;

    const int NoTile = int.MinValue;

    // Highest painted row in column x, or NoTile.
    static int TopRow(Tilemap tm, int x)
    {
        for (int y = 20; y >= GroundTop - 12; y--)
            if (tm.HasTile(new Vector3Int(x, y, 0))) return y;
        return NoTile;
    }

    // Grass surface under a sprite centred at worldX with the given half width, if the
    // ground there is flat (same height, no rounded corner tiles); otherwise null.
    static float? FlatSurface(Tilemap tm, float worldX, float halfWidth)
    {
        int a = Mathf.FloorToInt((worldX - halfWidth) / CellSize);
        int b = Mathf.FloorToInt((worldX + halfWidth) / CellSize);
        int top = TopRow(tm, a);
        if (top == NoTile) return null;
        for (int x = a; x <= b; x++)
        {
            if (TopRow(tm, x) != top) return null;
            var t = tm.GetTile(new Vector3Int(x, top, 0));
            if (t == topLeft || t == topRight || t == topSingle) return null;
        }
        return Surface(top);
    }

    // ---------------------------------------------------------------- environment

    static readonly Color Haze = new Color(0.80f, 0.90f, 1.00f, 0.60f);  // back layer: misty, sky shows through
    static readonly Color TreeHaze = new Color(0.80f, 0.90f, 1.00f, 0.75f);
    static readonly Color FarHaze = new Color(0.82f, 0.88f, 0.98f, 0.85f);

    static void BuildEnvironment(Tilemap front)
    {
        foreach (var name in new[] { "Environment", "Back Layer", "Far Islands" })
        {
            var old = GameObject.Find(name);
            if (old != null) Undo.DestroyObjectImmediate(old);
        }
        var env = new GameObject("Environment");
        Undo.RegisterCreatedObjectUndo(env, "Build Level");

        var tree1 = LoadSprite("Assets/Sprits/Trees/Tree 1.png");
        var tree2 = LoadSprite("Assets/Sprits/Trees/Tree 2.png");
        var bushB = LoadSprite(Medium + "Decor_Bush_B 1.png");
        var bushC = LoadSprite(Medium + "Decor_Bush_C 1.png");
        var flower = LoadSprite(Medium + "Decor_Flower 1.png");
        var bushS = LoadSprite(Small + "Decor_Bush.png");
        var island = LoadSprite(Medium + "Frame 84.png");
        var rng = new System.Random(2026); // fixed seed: same level every time

        // ---- back layer: tinted rolling hills + small trees, scrolling slower than the ground
        var back = new GameObject("Back Layer");
        Undo.RegisterCreatedObjectUndo(back, "Build Level");
        back.AddComponent<Grid>().cellSize = new Vector3(CellSize, CellSize, 0);
        back.AddComponent<Parallax>().follow = 0.2f;
        var backTmGo = new GameObject("Back Hills");
        backTmGo.transform.SetParent(back.transform, false);
        var backTm = backTmGo.AddComponent<Tilemap>();
        backTm.color = Haze;
        backTmGo.AddComponent<TilemapRenderer>().sortingOrder = -8;
        PaintBackHills(backTm);
        backTm.CompressBounds();

        var backTrees = new GameObject("Back Trees").transform;
        backTrees.SetParent(back.transform, false);
        for (float x = -20f; x < 122f; x += 5f + (float)rng.NextDouble() * 6f)
        {
            float scale = 0.35f + (float)rng.NextDouble() * 0.12f;
            var s = rng.Next(2) == 0 ? tree1 : tree2;
            float? y = FlatSurface(backTm, x, s.bounds.extents.x * scale * 0.3f);
            if (y == null) continue;
            Decor(backTrees, s, x, y.Value, -7, 0.2f, scale, rng.Next(2) == 0, TreeHaze);
        }

        // ---- far floating islands drifting in the sky
        var far = new GameObject("Far Islands");
        Undo.RegisterCreatedObjectUndo(far, "Build Level");
        far.AddComponent<Parallax>().follow = 0.5f;
        (float x, float y, float s)[] farIslands = { (6f, 3.8f, 1.6f), (19f, 2.8f, 1.1f), (31f, 4.4f, 1.9f), (44f, 3.2f, 1.3f), (57f, 4.6f, 1.7f), (68f, 3.0f, 1.2f) };
        for (int i = 0; i < farIslands.Length; i++)
        {
            var f = farIslands[i];
            var go = Decor(far.transform, island, f.x, f.y, -9, 0f, f.s, i % 2 == 1, FarHaze);
            var bob = go.AddComponent<FloatBob>();
            bob.amplitude = 0.15f + 0.05f * (i % 3);
            bob.speed = 0.6f + 0.1f * i;
            bob.phase = i * 1.7f;
        }

        // ---- front trees (trunks tucked behind the grass)
        var trees = new GameObject("Trees").transform; trees.SetParent(env.transform);
        float[] treeX = { -11f, -2.5f, 4f, 21f, 29.5f, 63.5f, 87f, 97.5f, 124f, 128.5f };
        foreach (var x in treeX)
        {
            float scale = 0.6f + (float)rng.NextDouble() * 0.15f;
            var s = rng.Next(2) == 0 ? tree1 : tree2;
            float? y = FlatSurface(front, x, 0.5f);
            if (y == null) continue;
            Decor(trees, s, x, y.Value, -5, 0.25f, scale, rng.Next(2) == 0, Color.white);
        }

        // ---- plants: sprinkled on every flat bit of grass, with little flower clusters
        var plants = new GameObject("Plants").transform; plants.SetParent(env.transform);
        for (float x = LevelLeft + 1f; x < LevelRight - 1f; x += 1.2f + (float)rng.NextDouble() * 2.3f)
        {
            double r = rng.NextDouble();
            var s = r < 0.40 ? flower : r < 0.62 ? bushS : r < 0.84 ? bushB : bushC;
            float scale = 2.2f + (float)rng.NextDouble() * 0.8f;
            float? y = FlatSurface(front, x, s.bounds.extents.x * scale);
            if (y == null) continue;
            Decor(plants, s, x, y.Value, -1, 0.04f, scale, rng.Next(2) == 0, Color.white);

            if (s == flower && rng.NextDouble() < 0.5) // cluster: a second, smaller flower next to it
            {
                float x2 = x + 0.35f;
                float? y2 = FlatSurface(front, x2, 0.1f);
                if (y2 != null) Decor(plants, flower, x2, y2.Value, -1, 0.04f, scale * 0.75f, true, Color.white);
            }
        }

        // ---- bonus floating island you can stand on (section 4)
        float g = Surface(GroundTop);
        var isl = Decor(env.transform, island, 106f, g + 3.2f, 0, 0f, 1f, false, Color.white);
        isl.name = "Floating Island";
        isl.layer = GroundLayer;
        isl.AddComponent<PolygonCollider2D>();

        // ---- spawn point, fall respawn and invisible level edges
        var spawn = new GameObject("Spawn Point").transform;
        spawn.SetParent(env.transform);
        spawn.position = new Vector3(0f, g + 1.5f, 0);

        var kill = new GameObject("Fall Zone");
        kill.transform.SetParent(env.transform);
        kill.transform.position = new Vector3(LevelCenterX, g - 11f, 0);
        var kb = kill.AddComponent<BoxCollider2D>();
        kb.isTrigger = true;
        kb.size = new Vector2(LevelWidth + 40f, 4f);
        kill.AddComponent<FallRespawn>().spawnPoint = spawn;

        Wall(env.transform, "Left Edge", LevelLeft - 0.5f);
        Wall(env.transform, "Right Edge", LevelRight + 0.5f);
    }

    static Sprite LoadSprite(string path)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s == null) Debug.LogError("[KidsLevelBuilder] Missing sprite: " + path);
        return s;
    }

    // Places a sprite so that its bottom sits on `surfaceY` (sunk a little so it looks planted).
    static GameObject Decor(Transform parent, Sprite sprite, float x, float surfaceY, int order, float sink,
                            float scale, bool flip, Color tint)
    {
        var go = new GameObject(sprite.name);
        go.transform.SetParent(parent, false);
        go.transform.localScale = Vector3.one * scale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        sr.flipX = flip;
        sr.color = tint;
        float bottomOffset = sprite.bounds.min.y * scale; // distance from pivot to bottom edge
        go.transform.localPosition = new Vector3(x, surfaceY - bottomOffset - sink, 0);
        return go;
    }

    static void Wall(Transform parent, string name, float x)
    {
        var w = new GameObject(name);
        w.transform.SetParent(parent);
        w.transform.position = new Vector3(x, 5f, 0);
        w.AddComponent<BoxCollider2D>().size = new Vector2(1f, 40f);
    }

    // ---------------------------------------------------------------- camera

    // Camera tuned for a kids platformer: calm, sees ahead, never shows outside the level.
    [MenuItem("Tools/Kids Club/Setup Camera")]
    public static void SetupCameraMenu()
    {
        SetupCamera();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
    }

    static void SetupCamera()
    {
        var vcam = Object.FindFirstObjectByType<CinemachineCamera>();
        if (vcam == null) { Debug.LogError("[KidsLevelBuilder] No CinemachineCamera in the scene."); return; }
        var player = GameObject.FindWithTag("Player");

        // Lens: a bit wider than before so kids see the next jump coming.
        Undo.RecordObject(vcam, "Setup Camera");
        var lens = vcam.Lens;
        lens.OrthographicSize = 6.5f;
        vcam.Lens = lens;
        if (player != null) vcam.Target.TrackingTarget = player.transform;

        // Follow: dead zone so small moves/jumps don't shake the view, look-ahead in the run direction.
        var composer = GetOrAdd<CinemachinePositionComposer>(vcam.gameObject);
        Undo.RecordObject(composer, "Setup Camera");
        composer.CameraDistance = 10f;
        composer.TargetOffset = new Vector3(0f, 1f, 0f);        // frame the player a little low: more sky/platforms visible
        composer.Damping = new Vector3(0.5f, 1.2f, 0f);         // calmer vertically: jumps move the view gently, landing brings it back
        var comp = composer.Composition;
        comp.ScreenPosition = Vector2.zero;
        comp.DeadZone.Enabled = true;
        comp.DeadZone.Size = new Vector2(0.08f, 0.05f);        // small: the camera always settles back on the player
        comp.HardLimits.Enabled = true;
        comp.HardLimits.Size = new Vector2(0.6f, 0.75f);       // the player can never get near the screen edge
        comp.HardLimits.Offset = Vector2.zero;
        composer.Composition = comp;
        composer.Lookahead = new LookaheadSettings { Enabled = true, Time = 0.35f, Smoothing = 8f, IgnoreY = true };
        composer.CenterOnActivate = true;

        // Bounds: the camera stops at the level edges and at the top/bottom of the background.
        var old = GameObject.Find("Camera Bounds");
        if (old != null) Undo.DestroyObjectImmediate(old);
        var bounds = new GameObject("Camera Bounds");
        Undo.RegisterCreatedObjectUndo(bounds, "Setup Camera");
        bounds.layer = 2; // Ignore Raycast: not ground, no gameplay checks hit it
        var poly = bounds.AddComponent<PolygonCollider2D>();
        poly.isTrigger = true;
        float bottom = -8.9f, top = 9f; // the background sprite covers about y -8.95 .. 9.05
        poly.points = new[]
        {
            new Vector2(LevelLeft - 0.5f, bottom), new Vector2(LevelRight + 0.5f, bottom),
            new Vector2(LevelRight + 0.5f, top), new Vector2(LevelLeft - 0.5f, top),
        };

        var confiner = GetOrAdd<CinemachineConfiner2D>(vcam.gameObject);
        Undo.RecordObject(confiner, "Setup Camera");
        confiner.BoundingShape2D = poly;
        confiner.Damping = 0.3f;
        confiner.SlowingDistance = 1.5f; // ease into the edges instead of hitting a wall
        confiner.InvalidateBoundingShapeCache();

        // Start the camera on the player.
        if (player != null)
        {
            Undo.RecordObject(vcam.transform, "Setup Camera");
            var p = player.transform.position;
            vcam.transform.position = new Vector3(p.x, p.y + 1f, -10f);

            // Smooth physics movement = no camera jitter.
            var rb = player.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                Undo.RecordObject(rb, "Setup Camera");
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            }
        }
    }

    static void FixBackgroundAndPlayer()
    {
        var bg = GameObject.Find("Background");
        if (bg != null)
        {
            var sr = bg.GetComponent<SpriteRenderer>();
            Undo.RecordObject(sr, "Build Level");
            Undo.RecordObject(bg.transform, "Build Level");
            sr.sortingOrder = -10;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(LevelWidth + 60f, sr.size.y);
            // The sky scrolls slowly (parallax); this start position keeps it covering the whole level.
            bg.transform.position = new Vector3(20f, bg.transform.position.y, 0);
            GetOrAdd<Parallax>(bg).follow = 0.7f;
        }

        var player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            Undo.RecordObject(player.transform, "Build Level");
            player.transform.position = new Vector3(0f, Surface(GroundTop) + 1.5f, 0);
            var psr = player.GetComponent<SpriteRenderer>();
            Undo.RecordObject(psr, "Build Level");
            psr.sortingOrder = 5;
        }
    }
}
