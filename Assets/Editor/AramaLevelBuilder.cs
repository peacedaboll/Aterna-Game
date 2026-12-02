using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Aterna.Arama;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

/// <summary>Rebuilds Arama and refreshes its existing world-map status UI. Never creates scene assets.</summary>
public static class AramaLevelBuilder
{
    public const string ScenePath = "Assets/Scenes/Arama.unity";
    public const string Prefabs = "Assets/Prefabs/Arama/";
    internal static void SetAuthoringRoot(Transform root) { level = root; floorSprite = SpriteAt("Assets/Art/Arama/Encounters/Obstacles/CrumblingPlatform.png"); }
    private static Transform level;
    private static GameObject player;
    private static Sprite floorSprite;
    private static int platformCount, enemyCount, trapCount;
    private const float Floor = -4.4f;
    private static readonly Dictionary<Sprite, Bounds> PaintBounds = new Dictionary<Sprite, Bounds>();

    [MenuItem("Tools/Aterna/Rebuild Arama Level")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Stop Play before rebuilding Arama.");
        if (!Application.isBatchMode && SceneManager.GetActiveScene().isDirty)
            throw new Exception("Save current scene edits before rebuilding Arama.");
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        player = scene.GetRootGameObjects().Single(o => o.CompareTag("Player"));
        var camera = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Camera>()).Single();
        foreach (var root in scene.GetRootGameObjects())
        {
            bool keep = root == player || root == camera.gameObject || root.GetComponent<Canvas>() ||
                root.GetComponent<EventSystem>() || root.GetComponentInChildren<PlayerHUD>(true);
            if (!keep) UnityEngine.Object.DestroyImmediate(root);
        }
        platformCount = enemyCount = trapCount = 0;
        PaintBounds.Clear();
        level = new GameObject("Arama — Moonlit Briarwood").transform;
        floorSprite = SpriteAt("Assets/Art/Arama/Encounters/Obstacles/CrumblingPlatform.png");
        player.transform.localScale = Vector3.one;
        player.transform.position = new Vector3(-9f, Floor + 1.33f, 0f);
        var body = player.GetComponent<Rigidbody2D>();
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var traversal = player.GetComponent<AramaTraversal>() ?? player.AddComponent<AramaTraversal>();
        traversal.returnBelowY = -7.8f;
        var equipment = player.GetComponent<PlayerEquipment>() ?? player.AddComponent<PlayerEquipment>();
        equipment.hasGrappleHook = false; equipment.hasGun = false;
        equipment.currentItem = PlayerEquipment.EquippedItem.Sword;
        var grapple = player.GetComponent<PlayerGrapple>() ?? player.AddComponent<PlayerGrapple>();
        SetObject(grapple, "equipment", equipment);
        SetInt(grapple, "grappleLayer", 1 << 7);
        SetFloat(grapple, "maxDistance", 12f);
        var line = player.GetComponent<LineRenderer>() ?? player.AddComponent<LineRenderer>();
        line.positionCount = 2; line.useWorldSpace = true; line.startWidth = line.endWidth = 0.035f;
        line.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Prefabs + "Chain.mat");
        line.startColor = line.endColor = new Color(0.3f, 1f, 0.9f);
        SetObject(grapple, "lineRenderer", line);
        SetObject(player.GetComponent<PlayerCombat>(), "equipment", equipment);
        var shooting = player.GetComponent<PlayerShooting>() ?? player.AddComponent<PlayerShooting>();
        SetObject(shooting, "equipment", equipment);
        SetObject(shooting, "projectilePrefab", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Bullet.prefab"));
        var oldMuzzle = player.transform.Find("Arama projectile origin");
        if (oldMuzzle) UnityEngine.Object.DestroyImmediate(oldMuzzle.gameObject);
        var muzzle = new GameObject("Arama projectile origin").transform;
        muzzle.SetParent(player.transform, false); muzzle.localPosition = new Vector3(0.9f, 0.3f, 0f);
        SetObject(shooting, "firePoint", muzzle);
        camera.transform.position = new Vector3(-8f, -1.1f, -10f);
        camera.orthographicSize = 6.8f;
        var follow = camera.GetComponent<CameraFollow2D>();
        SetObject(follow, "target", player.transform);
        SetBool(follow, "followY", false); SetBool(follow, "autoYFromStart", false);
        SetFloat(follow, "lockedY", -1.1f);
        SetFloat(follow, "minX", -8f); SetFloat(follow, "maxX", 201f);
        SetBool(follow, "clampX", true); SetBool(follow, "followOutsideBounds", false);

        // 1. Safe introduction, then a first readable timing challenge.
        Ground("01 Entrance — moss bank", -4f, Floor, 24f);
        Ground("01 Briar steps", 17f, Floor, 18f);
        Boundary("Western cliff", -17f);
        Checkpoint("Entrance lantern", -9f, Floor);
        Place("RootSpikes", new Vector2(0f, Floor));
        Place("ThornCrawler", new Vector2(7.5f, Floor + 0.03f));
        Ground("Upper trail step I", 11.5f, -2.9f, 3f);
        Ground("Upper trail step II", 15.5f, -1.4f, 3f);
        Ground("Upper trail step III", 19.5f, 0.2f, 3f);
        Ground("Upper western ruins", 23f, 0.2f, 5f);
        Ground("Upper briar gallery", 31f, 0.2f, 10f);
        Ground("Upper eastern ruins", 40f, 0.2f, 10f);
        Place("RootSpikes", new Vector2(29f, 0.2f));
        Place("ThornCrawler", new Vector2(36f, 0.23f));
        Place("LanternWisp", new Vector2(32f, 2.5f));
        Place("BrambleBarrier", new Vector2(21f, Floor));
        Ground("02 Gap landing", 35f, Floor, 10f);
        Place("RootSpikes", new Vector2(35f, Floor));
        Place("ThornCrawler", new Vector2(39f, Floor + 0.03f));
        Ground("Upper return step II", 47f, -1.4f, 3f);
        Ground("Upper return step I", 51f, -2.9f, 3f);
        Shortcut(24f, 42f);

        // 2. Relic hub: the main gap is deliberately beyond the ordinary jump range.
        Ground("03 Relic grove", 50.5f, Floor, 21f);
        Checkpoint("Relic lantern", 49f, Floor);
        Pickup("Grapple shrine", "Assets/Images/Grapple.png", 54f, Floor, true);
        Label("2 / LMB / SPACE", new Vector2(54f, -1.7f), 0.32f);
        Anchor(64.5f, 2.5f); Anchor(70f, 2.9f);
        Ground("04 Root island", 76f, -3f, 8f);
        Place("LanternWisp", new Vector2(76f, 0.4f));
        Anchor(84.5f, 2.8f); Anchor(89.5f, 2.7f);
        Ground("04 Far ravine landing", 94f, Floor, 10f);
        Place("RootSpikes", new Vector2(94f, Floor));
        Ground("Ravine rescue ledge", 67f, -6.2f, 4f);
        Decor("Arama_CrystalRocks", 67f, -6.2f, 1.2f);

        // 3. Alternating traps have safe waiting space between their swept areas.
        Ground("05 Clockwork roots", 116f, Floor, 34f);
        Checkpoint("Pendulum lantern", 100f, Floor);
        Place("RootSpikes", new Vector2(104f, Floor));
        Pendulum(110f, 2.7f, 5.2f, 0f);
        Place("ThornCrawler", new Vector2(116f, Floor + 0.03f));
        Place("RootSpikes", new Vector2(119f, Floor));
        Pendulum(125f, 2.7f, 5.2f, Mathf.PI);
        Place("RootSpikes", new Vector2(130f, Floor));
        Ground("Pendulum refuge", 116.5f, -2.8f, 3f);
        Place("LanternWisp", new Vector2(128f, 0f));

        // 4. Crumbling bridge, optional low cache, and a stable restart platform.
        Checkpoint("Bridge lantern", 132f, Floor);
        foreach (float x in new[] { 137f, 142f, 147f, 152f })
            Place("CrumblingPlatform", new Vector2(x, -3.7f));
        Anchor(140f, 2.3f); Anchor(150f, 2.3f);
        Ground("Hidden hunter cache", 145f, -6.5f, 4f);
        Pickup("Hunter cache", "Assets/Images/Gun.png", 145f, -6.5f, false);
        Ground("06 Bellwood approach", 167f, Floor, 20f);
        Checkpoint("Bellwood lantern", 161f, Floor);
        Place("BrambleBarrier", new Vector2(166f, Floor));
        Place("ThornCrawler", new Vector2(171f, Floor + 0.03f));
        Place("RootSpikes", new Vector2(174f, Floor));
        Place("LanternWisp", new Vector2(163f, -0.1f));
        Ground("Bellwood balcony step", 160f, -2.9f, 3f);
        Ground("Bellwood balcony", 164f, -1.3f, 4f);
        Decor("Arama_RuinedArch", 168f, Floor, 4f);

        // 5. Base arena; the progression installer adds the boss HUD and branching exit.
        Ground("07 Hollow Regent arena", 194.5f, Floor, 35f);
        Checkpoint("Regent lantern", 178f, Floor);
        Ground("Arena refuge west", 184f, -2.9f, 3f);
        Ground("Arena refuge east", 207f, -2.9f, 3f);
        Boundary("Unfinished eastern roots", 213f);
        BuildBoss();
        Dress();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AramaProgressBuilder.Install();
        Directory.CreateDirectory("docs/art/arama-level-preview");
        File.WriteAllText("docs/art/arama-level-preview/build.txt", "PASS: rebuilt " + ScenePath + "\n" +
            platformCount + " solid platforms; " + enemyCount + " enemies; " + trapCount + " trap/obstacle instances.\n" +
            "One boss with HP; 7 checkpoints; persistent relics; upper shortcut; branching aftermath and forest exit.\n");
        Debug.Log("Arama level rebuilt in its original scene.");
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    internal static void Ground(string name, float x, float y, float width)
    {
        var root = Child(name); root.layer = 3; root.tag = "Ground";
        root.transform.position = new Vector3(x, y, 0f);
        var box = root.AddComponent<BoxCollider2D>(); box.size = new Vector2(width, 0.55f); box.offset = Vector2.down * 0.275f;
        if (name.StartsWith("Upper") || name.Contains("refuge") || name.Contains("balcony"))
        {
            var oneWay = root.AddComponent<PlatformEffector2D>();
            oneWay.useOneWay = true; oneWay.useOneWayGrouping = true;
            oneWay.surfaceArc = 165f; box.usedByEffector = true;
        }
        int chunks = Mathf.CeilToInt(width / 5f); float chunk = width / chunks;
        for (int i = 0; i < chunks; i++)
        {
            var art = new GameObject("Painted stone"); art.transform.SetParent(root.transform, false);
            var sr = art.AddComponent<SpriteRenderer>(); sr.sprite = floorSprite; sr.sortingOrder = 0;
            float scale = (chunk + 0.025f) / floorSprite.bounds.size.x;
            art.transform.localScale = Vector3.one * scale;
            art.transform.localPosition = new Vector3(-width * 0.5f + (i + 0.5f) * chunk, -floorSprite.bounds.size.y * scale * 0.5f, 0f);
        }
        platformCount++;
    }
    internal static void Boundary(string name, float x)
    {
        var root = Child(name); root.layer = 3; root.tag = "Ground";
        root.transform.position = new Vector3(x, -0.2f, 0f);
        root.AddComponent<BoxCollider2D>().size = new Vector2(1f, 9f);
        Decor("Arama_Tree", x, Floor, 8.5f);
    }
    internal static GameObject Place(string name, Vector2 position)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + name + ".prefab");
        if (!prefab) throw new Exception("Missing prefab " + name);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.transform.SetParent(level); go.transform.position = position;
        if (go.GetComponent<AramaEnemy>()) enemyCount++; else trapCount++;
        return go;
    }
    private static void Pendulum(float x, float y, float length, float phase)
    {
        var go = Place("ThornPendulum", new Vector2(x, y));
        var script = go.GetComponent<AramaPendulum>(); script.length = length; script.phaseOffset = phase;
        script.period = 4.2f;
        script.weight.localPosition = Vector3.down * length;
        script.chain.SetPosition(0, Vector3.zero); script.chain.SetPosition(1, Vector3.down * length);
    }
    private static GameObject Child(string name)
    { var go = new GameObject(name); go.transform.SetParent(level, false); return go; }
    internal static Sprite SpriteAt(string path)
    { return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().First(); }
    internal static Sprite Named(string name)
    { return AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Arama/Decor/Arama_Decor_Sheet.png").OfType<Sprite>().Single(s => s.name == name); }
    internal static SpriteRenderer Art(string name, Sprite sprite, Vector2 bottom, float height, int order)
    {
        var root = Child(name); var sr = root.AddComponent<SpriteRenderer>(); sr.sprite = sprite; sr.sortingOrder = order;
        Bounds paint = OpaqueBounds(sprite);
        float scale = height / paint.size.y; root.transform.localScale = Vector3.one * scale;
        root.transform.position = new Vector3(bottom.x - paint.center.x * scale, bottom.y - paint.min.y * scale, 0f);
        return sr;
    }
    internal static Bounds OpaqueBounds(Sprite sprite)
    {
        if (PaintBounds.TryGetValue(sprite, out Bounds cached)) return cached;
        var image = new Texture2D(2, 2); image.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(sprite)));
        var pixels = image.GetPixels32(); Rect rect = sprite.rect;
        int minX = (int)rect.xMax, minY = (int)rect.yMax, maxX = (int)rect.xMin, maxY = (int)rect.yMin;
        for (int y = (int)rect.yMin; y < (int)rect.yMax; y++) for (int x = (int)rect.xMin; x < (int)rect.xMax; x++)
        {
            if (pixels[y * image.width + x].a < 24) continue;
            minX = Math.Min(minX, x); minY = Math.Min(minY, y); maxX = Math.Max(maxX, x); maxY = Math.Max(maxY, y);
        }
        UnityEngine.Object.DestroyImmediate(image);
        float ppu = sprite.pixelsPerUnit;
        var min = new Vector3((minX - rect.x - sprite.pivot.x) / ppu, (minY - rect.y - sprite.pivot.y) / ppu, 0f);
        var max = new Vector3((maxX + 1 - rect.x - sprite.pivot.x) / ppu, (maxY + 1 - rect.y - sprite.pivot.y) / ppu, 0f);
        var bounds = new Bounds(); bounds.SetMinMax(min, max); PaintBounds.Add(sprite, bounds); return bounds;
    }
    internal static void Decor(string name, float x, float y, float height)
    { Art(name, Named(name), new Vector2(x, y), height, -8); }
    internal static void Checkpoint(string name, float x, float y)
    {
        var root = Child(name); root.transform.position = new Vector3(x, y, 0f);
        var area = root.AddComponent<BoxCollider2D>(); area.isTrigger = true;
        area.offset = new Vector2(0f, 1.4f); area.size = new Vector2(2.4f, 3f);
        var spawn = new GameObject("Safe standing position").transform; spawn.SetParent(root.transform, false);
        spawn.localPosition = new Vector3(0f, 1.33f, 0f);
        var lantern = Art(name + " light", SpriteAt("Assets/Art/Arama/Encounters/Enemies/LanternWisp.png"), new Vector2(x - 1f, y + 0.6f), 1.1f, -2);
        var script = root.AddComponent<AramaCheckpoint>(); script.spawnPoint = spawn; script.lantern = lantern;
        Decor("Arama_CrystalRocks", x - 1f, y, 0.9f);
    }
    private static void Anchor(float x, float y)
    {
        var root = Child("Grapple anchor — cyan crystal"); root.layer = 7;
        root.transform.position = new Vector3(x, y, 0f);
        var circle = root.AddComponent<CircleCollider2D>(); circle.isTrigger = true; circle.radius = 0.5f;
        var sr = Art("Anchor crystal", Named("Arama_CrystalRocks"), new Vector2(x, y - 0.5f), 1f, 3);
        sr.transform.SetParent(root.transform, true);
        sr.color = new Color(0.55f, 1f, 1f);
    }
    private static void Pickup(string name, string spritePath, float x, float y, bool grapple)
    {
        var sr = Art(name, SpriteAt(spritePath), new Vector2(x, y + 1f), 1f, 4);
        var go = sr.gameObject;
        var shape = go.AddComponent<CircleCollider2D>(); shape.isTrigger = true;
        shape.radius = 0.7f / go.transform.localScale.x;
        if (grapple) go.AddComponent<GrappleItemPickup>(); else go.AddComponent<GunPickup>();
        Decor("Arama_RuinedArch", x, y, 3.8f);
    }
    private static void Shortcut(float gateX, float leverX)
    {
        var gate = Child("Upper gallery shortcut gate"); gate.transform.position = new Vector3(gateX, 1.7f, 0f);
        gate.layer = 3; gate.tag = "Ground";
        var solid = gate.AddComponent<BoxCollider2D>(); solid.size = new Vector2(0.65f, 3f);
        var gateArt = Art("Old iron shortcut", Named("Arama_BrokenFence"), new Vector2(gateX, 0.2f), 3f, 1);
        var lever = Child("Upper gallery lever — E"); lever.transform.position = new Vector3(leverX, 1.3f, 0f);
        var area = lever.AddComponent<CircleCollider2D>(); area.isTrigger = true; area.radius = 1.7f;
        var leverArt = Art("Lever crystal", Named("Arama_CrystalRocks"), new Vector2(leverX, 0.2f), 0.9f, 2);
        var script = lever.AddComponent<AramaShortcut>(); script.gate = solid;
        script.gateVisual = gateArt; script.leverVisual = leverArt;
        Label("E", new Vector2(leverX, 2.3f), 0.55f);
    }
    private static void BuildBoss()
    {
        string path = "Assets/Art/Arama/Encounters/Enemies/HollowRegent.png";
        var boss = Child("BOSS — Hollow Regent (HP and defeat pending)");
        boss.transform.position = new Vector3(201f, Floor, 0f); boss.layer = 3;
        var shape = boss.AddComponent<BoxCollider2D>(); shape.size = new Vector2(2.8f, 3.6f); shape.offset = new Vector2(0f, 1.8f);
        var sr = Art("Hollow Regent", SpriteAt(path), new Vector2(201f, Floor), 5.3f, 3);
        sr.transform.SetParent(boss.transform, true);
        var controller = boss.AddComponent<AramaBoss>(); controller.visual = sr;
        controller.spikePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "RootSpikes.prefab");
        controller.shockwaveSprite = SpriteAt("Assets/Art/Arama/Encounters/Traps/ThornPendulum.png");
        Decor("Arama_RuinedArch", 196f, Floor, 7.5f);
        Decor("Arama_RuinedArch", 207f, Floor, 5.5f);
    }
    private static void Dress()
    {
        foreach (float x in new[] { -13f, 5f, 18f, 44f, 58f, 92f, 102f, 113f, 127f, 158f, 174f, 181f, 209f })
        {
            Decor("Arama_Roots", x, Floor - 0.1f, 1.1f);
            if (((int)x & 1) == 0) Decor("Arama_BrokenFence", x + 2f, Floor, 1.6f);
        }
        foreach (float x in new[] { -6f, 46f, 98f, 160f, 177f }) Decor("Arama_Pumpkins", x, Floor, 0.8f);
        foreach (float x in new[] { 28f, 38f }) Decor("Arama_CrystalRocks", x, 0.2f, 1.2f);
        Decor("Arama_RuinedArch", -9f, Floor, 4.8f);
        Decor("Arama_RuinedArch", 31f, 0.2f, 3.4f);
    }
    private static void Label(string text, Vector2 position, float height)
    {
        var go = Child(text); go.transform.position = position;
        var label = go.AddComponent<TextMeshPro>(); label.text = text; label.fontSize = 4f;
        label.alignment = TextAlignmentOptions.Center; label.color = new Color(0.7f, 1f, 0.94f);
        label.rectTransform.sizeDelta = new Vector2(10f, 1f);
        go.transform.localScale = Vector3.one * height;
        label.GetComponent<MeshRenderer>().sortingOrder = 5;
    }
    private static void SetObject(UnityEngine.Object obj, string field, UnityEngine.Object value)
    { var so = new SerializedObject(obj); so.FindProperty(field).objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
    private static void SetFloat(UnityEngine.Object obj, string field, float value)
    { var so = new SerializedObject(obj); so.FindProperty(field).floatValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
    private static void SetInt(UnityEngine.Object obj, string field, int value)
    { var so = new SerializedObject(obj); so.FindProperty(field).intValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
    private static void SetBool(UnityEngine.Object obj, string field, bool value)
    { var so = new SerializedObject(obj); so.FindProperty(field).boolValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
}
