#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// One-click level builder for Marginalia.
/// Menu: Marginalia > Build Everything
///   - makes the item assets, the recipe book, the MainMenu scene and the Archive scene (the whole level),
///   - fills in every reference for you, and sets Build Settings.
/// Put this file in Assets/Editor (make the folder if it does not exist).
/// The scripts must be in Assets/Scripts, sounds in Assets/Audio, icons in Assets/Icons.
/// Run it again any time: it rebuilds the scenes from scratch. Do not hand-edit Archive.unity if you
/// want to keep re-running it; make a copy (Archive_Mine.unity) once the team starts decorating.
/// </summary>
public static class MarginaliaBuilder
{
    const string ScenesDir = "Assets/Scenes";
    const string ItemsDir = "Assets/Items";
    const string MatsDir = "Assets/Materials";
    const float WallH = 3.5f;
    const float WallT = 0.3f;
    const float DoorW = 2.2f;
    const float DoorH = 2.4f;

    // Prefabs from the "Full Medieval Room" pack, found by GUID (null if the pack is not imported).
    static GameObject bookcasePrefab, tablePrefab, bookPrefab, chandelierPrefab, candlePrefab;
    // If the bookcases face away from the aisle, change this to 180 and rebuild.
    const float BookcaseYawOffset = 0f;

    static readonly List<string> missing = new List<string>();
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

    // ---------- Menu ----------

    [MenuItem("Marginalia/Build Everything")]
    public static void BuildEverything()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        missing.Clear();
        mats.Clear();
        EnsureFolder(ScenesDir);
        EnsureFolder(ItemsDir);
        EnsureFolder(MatsDir);

        PlayerSettings.productName = "Marginalia";

        Dictionary<string, ItemData> items = BuildItems();
        RecipeBook book = BuildRecipeBook(items);

        BuildMainMenuScene();
        BuildArchiveScene(items, book);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(ScenesDir + "/MainMenu.unity", true),
            new EditorBuildSettingsScene(ScenesDir + "/Archive.unity", true)
        };

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        if (missing.Count > 0)
            Debug.LogWarning("Marginalia builder: these files were not found (the game still works, those sounds or icons are just empty):\n" + string.Join("\n", missing));

        EditorSceneManager.OpenScene(ScenesDir + "/Archive.unity");
        Debug.Log("Marginalia: everything is built. Press Play in the Archive scene, or open MainMenu to start from the menu.");
    }

    [MenuItem("Marginalia/Open Archive Scene")]
    static void OpenArchive()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(ScenesDir + "/Archive.unity");
    }

    [MenuItem("Marginalia/Open Main Menu Scene")]
    static void OpenMainMenu()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(ScenesDir + "/MainMenu.unity");
    }

    [MenuItem("Marginalia/Build Windows Player")]
    static void BuildWindows()
    {
        string path = "Builds/Marginalia/Marginalia.exe";
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenesDir + "/MainMenu.unity", ScenesDir + "/Archive.unity" },
            locationPathName = path,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(options);
        Debug.Log("Marginalia build finished: " + report.summary.result + "  ->  " + path);
        if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorUtility.RevealInFinder(path);
    }

    // ---------- Small helpers ----------

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        string name = Path.GetFileName(path);
        AssetDatabase.CreateFolder(parent, name);
    }

    static AudioClip Clip(string relativePath)
    {
        string path = "Assets/" + relativePath;
        AudioClip c = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if (c == null && !missing.Contains(path)) missing.Add(path);
        return c;
    }

    static Sprite Icon(string file)
    {
        string path = "Assets/Icons/" + file;
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null)
        {
            if (!missing.Contains(path)) missing.Add(path);
            return null;
        }
        if (ti.textureType != TextureImporterType.Sprite)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Material Mat(string name, Color color, float smoothness = 0.15f)
    {
        if (mats.TryGetValue(name, out Material cached)) return cached;

        string path = MatsDir + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(m);
        mats[name] = m;
        return m;
    }

    // Material from the "Full Medieval Room" pack (or any material found by name).
    // Built-in shader materials are copied into URP Lit ones so they do not render pink.
    // Falls back to the plain colour if the pack is not imported.
    static Material PackMat(string packMaterialName, Color tint, string outName, Material fallback)
    {
        string key = "P_" + outName;
        if (mats.TryGetValue(key, out Material cached)) return cached;

        Material src = null;
        foreach (string guid in AssetDatabase.FindAssets(packMaterialName + " t:Material"))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(p) == packMaterialName && !p.StartsWith(MatsDir))
            {
                src = AssetDatabase.LoadAssetAtPath<Material>(p);
                break;
            }
        }
        if (src == null)
        {
            if (!missing.Contains("material: " + packMaterialName)) missing.Add("material: " + packMaterialName);
            return fallback;
        }

        Shader urp = Shader.Find("Universal Render Pipeline/Lit");
        if (urp == null) return src;

        string path = MatsDir + "/" + key + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(urp);
            AssetDatabase.CreateAsset(m, path);
        }
        Texture tex = src.mainTexture;
        if (tex != null) m.SetTexture("_BaseMap", tex);
        m.SetTextureScale("_BaseMap", Vector2.one);   // tiling is done in the mesh UVs (see TileUV)
        m.SetColor("_BaseColor", tint);
        m.SetFloat("_Smoothness", 0.1f);
        EditorUtility.SetDirty(m);
        mats[key] = m;
        return m;
    }

    // Repeats a texture once per 'meters' on a cube, so a 40 m wall is not one stretched picture.
    static void TileUV(GameObject go, float meters)
    {
        MeshFilter mf = go.GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null) return;

        Mesh mesh = Object.Instantiate(mf.sharedMesh);
        mesh.name = "TiledCube";
        Vector3[] v = mesh.vertices;
        Vector3[] n = mesh.normals;
        var uv = new Vector2[v.Length];
        Vector3 s = go.transform.localScale;
        for (int i = 0; i < v.Length; i++)
        {
            float ax = Mathf.Abs(n[i].x), ay = Mathf.Abs(n[i].y), az = Mathf.Abs(n[i].z);
            Vector3 p = v[i];
            if (ax > ay && ax > az) uv[i] = new Vector2(p.z * s.z, p.y * s.y) / meters;
            else if (ay > az) uv[i] = new Vector2(p.x * s.x, p.z * s.z) / meters;
            else uv[i] = new Vector2(p.x * s.x, p.y * s.y) / meters;
        }
        mesh.uv = uv;
        mf.sharedMesh = mesh;
    }

    static GameObject LoadPrefab(string guid, string label)
    {
        string path = AssetDatabase.GUIDToAssetPath(guid);
        GameObject prefab = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) missing.Add("prefab: " + label + " (grey-box stays)");
        return prefab;
    }

    static Bounds BoundsOf(GameObject go)
    {
        Renderer[] rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        Bounds b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b;
    }

    // Puts a pack prefab in the scene, scaled evenly to a height (or longest side), standing on (or hanging from) a point.
    // Its colliders are removed; the grey-box objects keep doing the collision work.
    // Pack materials use the old Built-in shader and would render pink in URP.
    // This makes a URP Lit copy (same texture, colour and glow) and caches it.
    static Material ToUrp(Material src)
    {
        if (src == null || src.shader == null) return src;
        string shaderName = src.shader.name;
        if (shaderName.Contains("Universal Render Pipeline") || shaderName.Contains("Shader Graphs")) return src;
        Shader urp = Shader.Find("Universal Render Pipeline/Lit");
        if (urp == null) return src;

        string key = "PX_" + src.name.Replace(" ", "_").Replace("/", "_");
        if (mats.TryGetValue(key, out Material cached)) return cached;

        string path = MatsDir + "/" + key + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(urp);
            AssetDatabase.CreateAsset(m, path);
        }
        if (src.mainTexture != null)
        {
            m.SetTexture("_BaseMap", src.mainTexture);
            m.SetTextureScale("_BaseMap", src.mainTextureScale);
            m.SetTextureOffset("_BaseMap", src.mainTextureOffset);
        }
        m.SetColor("_BaseColor", src.HasProperty("_Color") ? src.GetColor("_Color") : Color.white);
        m.SetFloat("_Smoothness", 0.2f);
        if (src.HasProperty("_EmissionColor") && src.IsKeywordEnabled("_EMISSION"))
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", src.GetColor("_EmissionColor"));
        }
        EditorUtility.SetDirty(m);
        mats[key] = m;
        return m;
    }

    static GameObject PlacePack(GameObject prefab, Transform parent, Vector3 pos, float yaw, float targetHeight, float maxSide, bool hang, out Bounds bounds)
    {
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        foreach (Collider c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer) continue;
            Material[] ms = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < ms.Length; i++)
            {
                Material conv = ToUrp(ms[i]);
                if (conv != ms[i]) { ms[i] = conv; changed = true; }
            }
            if (changed) r.sharedMaterials = ms;
        }

        Bounds b = BoundsOf(go);
        float scale = 1f;
        if (targetHeight > 0f && b.size.y > 0.001f) scale = targetHeight / b.size.y;
        else if (maxSide > 0f)
        {
            float longest = Mathf.Max(b.size.x, b.size.y, b.size.z);
            if (longest > 0.001f) scale = maxSide / longest;
        }
        go.transform.localScale = go.transform.localScale * scale;

        b = BoundsOf(go);
        float dy = hang ? pos.y - b.max.y : pos.y - b.min.y;
        go.transform.position += new Vector3(pos.x - b.center.x, dy, pos.z - b.center.z);
        bounds = BoundsOf(go);
        return go;
    }

    // Bookcases along a shelf block (the grey-box collider stays, its picture is hidden).
    static void DecorateShelf(Transform props, GameObject box, float x, float zCenter, float length, int index)
    {
        if (bookcasePrefab == null) return;
        float yaw = (index % 2 == 0 ? 90f : -90f) + BookcaseYawOffset;
        float height = 2.4f;

        GameObject probe = PlacePack(bookcasePrefab, props, new Vector3(x, 0f, zCenter), yaw, height, 0f, false, out Bounds b);
        float depth = b.size.x, width = b.size.z;
        Object.DestroyImmediate(probe);
        if (depth > 0.9f)
        {
            float k = 0.9f / depth;
            height *= k;
            width *= k;
        }

        int count = Mathf.Max(1, Mathf.RoundToInt(length / Mathf.Max(0.2f, width)));
        float step = length / count;
        for (int i = 0; i < count; i++)
        {
            float z = zCenter - length / 2f + (i + 0.5f) * step;
            GameObject bc = PlacePack(bookcasePrefab, props, new Vector3(x, 0f, z), yaw, height, 0f, false, out Bounds ignored);
            bc.name = "Bookcase";
        }
        box.GetComponent<Renderer>().enabled = false;
    }

    // Serialized-field setters (most script fields are private [SerializeField]).
    static SerializedProperty Prop(Object target, string field, out SerializedObject so)
    {
        so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        if (p == null) Debug.LogWarning("Marginalia builder: field '" + field + "' not found on " + target.GetType().Name);
        return p;
    }

    static void SetObj(Object target, string field, Object value)
    {
        SerializedProperty p = Prop(target, field, out SerializedObject so);
        if (p == null) return;
        p.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetStr(Object target, string field, string value)
    {
        SerializedProperty p = Prop(target, field, out SerializedObject so);
        if (p == null) return;
        p.stringValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetBool(Object target, string field, bool value)
    {
        SerializedProperty p = Prop(target, field, out SerializedObject so);
        if (p == null) return;
        p.boolValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetFloat(Object target, string field, float value)
    {
        SerializedProperty p = Prop(target, field, out SerializedObject so);
        if (p == null) return;
        p.floatValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetObjs(Object target, string field, Object[] values)
    {
        SerializedProperty p = Prop(target, field, out SerializedObject so);
        if (p == null) return;
        p.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetInts(Object target, string field, int[] values)
    {
        SerializedProperty p = Prop(target, field, out SerializedObject so);
        if (p == null) return;
        p.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).intValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------- Items and recipes ----------

    static ItemData MakeItem(string file, string id, string displayName, Sprite icon, WeaponType type,
        int charges, float seconds, float range, float cone, string raw, string clue, string armed)
    {
        string path = ItemsDir + "/" + file + ".asset";
        ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemData>();
            AssetDatabase.CreateAsset(item, path);
        }
        item.itemId = id;
        item.displayName = displayName;
        item.icon = icon;
        item.weaponType = type;
        item.armedCharges = charges;
        item.effectSeconds = seconds;
        item.effectRange = range;
        item.coneAngle = cone;
        item.rawDescription = raw;
        item.clueText = clue;
        item.armedDescription = armed;
        item.revealsInk = false;
        item.banishes = false;
        EditorUtility.SetDirty(item);
        return item;
    }

    static Dictionary<string, ItemData> BuildItems()
    {
        var d = new Dictionary<string, ItemData>();

        ItemData camera = MakeItem("Item_EvidenceCamera", "camera", "Evidence Camera", Icon("icon_camera.png"),
            WeaponType.Flash, 3, 4f, 12f, 60f,
            "A heavy old camera. The flash bulb is empty and the shutter sticks.",
            "Three frames of film are scattered through the Archive. A darkroom would show what the Curator hides.",
            "Loaded and working. Left-click flashes bright light; the Curator is stunned for a few seconds.");
        camera.useSound = Clip("Audio/Weapons/camera_flash.wav");
        d["camera"] = camera;

        ItemData box = MakeItem("Item_MusicBox", "musicbox", "Music Box", Icon("icon_musicbox.png"),
            WeaponType.Sleep, 2, 10f, 8f, 360f,
            "A small wooden music box. It plays three wrong notes and stops.",
            "The tune is written on sheet music. Someone left a piano in the Reading Room.",
            "It plays the right lullaby now. Left-click: the Curator nearby falls asleep for a long while.");
        box.useSound = Clip("Audio/Weapons/music_box.wav");
        d["musicbox"] = box;

        ItemData mirror = MakeItem("Item_MirrorShard", "mirror", "Mirror Shard", Icon("icon_mirror.png"),
            WeaponType.Mirror, 3, 2.5f, 3f, 100f,
            "A cold shard of mirror. It shows you a face that is not quite yours.",
            "Something is written backwards in the Stacks. The mirror there will turn it round.",
            "Hold it up: his own gaze bounces back and drives him away. It cracks after three blocks.");
        mirror.useSound = Clip("Audio/Weapons/mirror_raise.wav");
        mirror.blockSound = Clip("Audio/Weapons/mirror_block.wav");
        mirror.crackSound = Clip("Audio/Weapons/mirror_crack.wav");
        d["mirror"] = mirror;

        ItemData fork = MakeItem("Item_TuningFork", "tuningfork", "Tuning Fork", Icon("icon_tuningfork.png"),
            WeaponType.Decoy, 3, 4f, 25f, 60f,
            "A dull steel fork. It does not ring when you strike it.",
            "In the Flooded Basement the pitches belong to three coloured doors. Match them in order.",
            "Tuned. Left-click strikes it where you aim: a loud noise there pulls the Curator away from you.");
        fork.useSound = Clip("Audio/Weapons/tuning_fork.wav");
        d["tuningfork"] = fork;

        ItemData uv = MakeItem("Item_UVLantern", "uvlantern", "UV Lantern", Icon("icon_uvlantern.png"),
            WeaponType.Beam, 12, 0f, 10f, 40f,
            "A lantern with no power. The glass is violet.",
            "It needs two batteries. One is in the Stacks, one in the Basement.",
            "Powered. Hold it to read invisible ink in your notes. Hold left-click to burn a beam; the Curator hates it.");
        uv.revealsInk = true;
        d["uvlantern"] = uv;

        ItemData beam = MakeItem("Item_FocusedBeam", "focusedbeam", "Focused Beam", Icon("icon_focusedbeam.png"),
            WeaponType.Beam, 10, 0f, 12f, 30f,
            "Mirror and lantern, bound together.",
            "The mirror focuses the lantern into a thin white spear of light.",
            "Hold left-click on the Curator long enough and he is driven out of the Archive for good.");
        beam.banishes = true;
        beam.revealsInk = true;
        d["focusedbeam"] = beam;

        return d;
    }

    static RecipeBook BuildRecipeBook(Dictionary<string, ItemData> items)
    {
        string path = ItemsDir + "/RecipeBook.asset";
        RecipeBook book = AssetDatabase.LoadAssetAtPath<RecipeBook>(path);
        if (book == null)
        {
            book = ScriptableObject.CreateInstance<RecipeBook>();
            AssetDatabase.CreateAsset(book, path);
        }
        book.recipes = new[]
        {
            new RecipeBook.Recipe { itemA = "mirror", itemB = "uvlantern", result = items["focusedbeam"] }
        };
        EditorUtility.SetDirty(book);
        return book;
    }

    // ---------- Main menu scene ----------

    static void BuildMainMenuScene()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.03f, 0.02f, 0.025f);
        camGo.AddComponent<AudioListener>();

        var menu = new GameObject("MainMenu");
        MainMenu mm = menu.AddComponent<MainMenu>();
        SetStr(mm, "gameScene", "Archive");

        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenesDir + "/MainMenu.unity");
    }

    // ---------- Geometry helpers ----------

    static GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, Material mat, bool collider = true, PrimitiveType shape = PrimitiveType.Cube)
    {
        GameObject go = GameObject.CreatePrimitive(shape);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = center;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (shape == PrimitiveType.Cube && mat != null && mat.name.StartsWith("P_")) TileUV(go, 2f);
        if (!collider)
        {
            Collider c = go.GetComponent<Collider>();
            if (c != null) Object.DestroyImmediate(c);
        }
        return go;
    }

    // A wall along X (fixed z) with door gaps at the given centers.
    static void WallAlongX(Transform parent, Material mat, float z, float x0, float x1, params float[] gaps)
    {
        float cursor = x0;
        var sorted = new List<float>(gaps);
        sorted.Sort();
        foreach (float g in sorted)
        {
            float a = g - DoorW / 2f;
            if (a > cursor) WallPiece(parent, mat, new Vector3((cursor + a) / 2f, WallH / 2f, z), new Vector3(a - cursor, WallH, WallT));
            LintelPiece(parent, mat, new Vector3(g, (DoorH + WallH) / 2f, z), new Vector3(DoorW, WallH - DoorH, WallT));
            cursor = g + DoorW / 2f;
        }
        if (x1 > cursor) WallPiece(parent, mat, new Vector3((cursor + x1) / 2f, WallH / 2f, z), new Vector3(x1 - cursor, WallH, WallT));
    }

    // A wall along Z (fixed x) with door gaps at the given centers.
    static void WallAlongZ(Transform parent, Material mat, float x, float z0, float z1, params float[] gaps)
    {
        float cursor = z0;
        var sorted = new List<float>(gaps);
        sorted.Sort();
        foreach (float g in sorted)
        {
            float a = g - DoorW / 2f;
            if (a > cursor) WallPiece(parent, mat, new Vector3(x, WallH / 2f, (cursor + a) / 2f), new Vector3(WallT, WallH, a - cursor));
            LintelPiece(parent, mat, new Vector3(x, (DoorH + WallH) / 2f, g), new Vector3(WallT, WallH - DoorH, DoorW));
            cursor = g + DoorW / 2f;
        }
        if (z1 > cursor) WallPiece(parent, mat, new Vector3(x, WallH / 2f, (cursor + z1) / 2f), new Vector3(WallT, WallH, z1 - cursor));
    }

    static void WallPiece(Transform parent, Material mat, Vector3 center, Vector3 size)
    {
        Box("Wall", parent, center, size, mat);
    }

    static void LintelPiece(Transform parent, Material mat, Vector3 center, Vector3 size)
    {
        Box("Lintel", parent, center, size, mat);
    }

    static Door MakeDoor(Transform parent, Material mat, string name, bool alongX, float fixedCoord, float center,
        RoomNode a, RoomNode b, bool locked, string unlockFlag, bool isExit, float openAngle, string lockedMessage,
        AudioClip open, AudioClip close, AudioClip lockedClip, AudioClip unlock)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        if (alongX)
        {
            go.transform.position = new Vector3(center - DoorW / 2f, 0f, fixedCoord);
            go.transform.rotation = Quaternion.identity;
        }
        else
        {
            go.transform.position = new Vector3(fixedCoord, 0f, center - DoorW / 2f);
            go.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
        }

        // The mesh is a child that extends from the hinge along local +X.
        GameObject mesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
        mesh.name = "Door Mesh";
        mesh.transform.SetParent(go.transform, false);
        mesh.transform.localPosition = new Vector3((DoorW - 0.05f) / 2f, DoorH / 2f, 0f);
        mesh.transform.localScale = new Vector3(DoorW - 0.05f, DoorH, 0.12f);
        mesh.GetComponent<Renderer>().sharedMaterial = mat;

        Door door = go.AddComponent<Door>();
        door.roomA = a;
        door.roomB = b;
        SetBool(door, "locked", locked);
        SetStr(door, "unlockFlag", unlockFlag);
        SetBool(door, "isExit", isExit);
        SetFloat(door, "openAngle", openAngle);
        SetStr(door, "lockedMessage", lockedMessage);
        SetObj(door, "openSound", open);
        SetObj(door, "closeSound", close);
        SetObj(door, "lockedSound", lockedClip);
        SetObj(door, "unlockSound", unlock);
        return door;
    }

    static RoomNode MakeRoom(Transform parent, string name, float x0, float x1, float z0, float z1, bool safe,
        Vector3 respawnLocal, float respawnYaw, params Vector3[] patrol)
    {
        var go = new GameObject("Room_" + name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3((x0 + x1) / 2f, 0f, (z0 + z1) / 2f);

        RoomNode room = go.AddComponent<RoomNode>();
        room.roomName = name;
        room.isSafe = safe;
        room.size = new Vector3(x1 - x0, 4f, z1 - z0);

        var respawn = new GameObject("Respawn");
        respawn.transform.SetParent(go.transform, false);
        respawn.transform.position = respawnLocal;
        respawn.transform.rotation = Quaternion.Euler(0f, respawnYaw, 0f);
        room.respawnPoint = respawn.transform;

        var points = new List<Transform>();
        for (int i = 0; i < patrol.Length; i++)
        {
            var p = new GameObject("Patrol " + (i + 1));
            p.transform.SetParent(go.transform, false);
            p.transform.position = patrol[i];
            points.Add(p.transform);
        }
        room.patrolPoints = points.ToArray();
        return room;
    }

    static void RoomShell(Transform floors, Transform ceilings, Material floorMat, Material ceilMat, string name, float x0, float x1, float z0, float z1)
    {
        Vector3 center = new Vector3((x0 + x1) / 2f, 0f, (z0 + z1) / 2f);
        Box("Floor_" + name, floors, new Vector3(center.x, -0.1f, center.z), new Vector3(x1 - x0, 0.2f, z1 - z0), floorMat);
        Box("Ceiling_" + name, ceilings, new Vector3(center.x, WallH + 0.05f, center.z), new Vector3(x1 - x0, 0.1f, z1 - z0), ceilMat);
    }

    static Light MakeLight(string name, Transform parent, Vector3 pos, Color color, float intensity, float range)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        Light l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
        return l;
    }

    // A small object you can look at and press E on. The collider is at least 0.4 m so it is easy to aim at.
    static GameObject MakeProp(string name, Transform parent, Vector3 pos, Vector3 visualSize, Material mat, PrimitiveType shape = PrimitiveType.Cube)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.position = pos;

        GameObject vis = GameObject.CreatePrimitive(shape);
        vis.name = "Visual";
        vis.transform.SetParent(root.transform, false);
        vis.transform.localScale = visualSize;
        Object.DestroyImmediate(vis.GetComponent<Collider>());
        vis.GetComponent<Renderer>().sharedMaterial = mat;

        BoxCollider bc = root.AddComponent<BoxCollider>();
        bc.size = new Vector3(Mathf.Max(0.4f, visualSize.x), Mathf.Max(0.4f, visualSize.y), Mathf.Max(0.4f, visualSize.z));
        return root;
    }

    static GameObject Table(Transform props, Material mat, Vector3 floorPos)
    {
        GameObject box = Box("Table", props, floorPos + new Vector3(0f, 0.4f, 0f), new Vector3(1.0f, 0.8f, 0.7f), mat);
        if (tablePrefab != null)
        {
            GameObject visual = PlacePack(tablePrefab, props, floorPos, 0f, 0.8f, 0f, false, out Bounds b);
            visual.name = "Table Visual";
            // Only use the pack table if it is small enough not to block the room.
            if (b.size.x <= 1.8f && b.size.z <= 1.8f) box.GetComponent<Renderer>().enabled = false;
            else Object.DestroyImmediate(visual);
        }
        return box;
    }

    static GameObject ItemOnTable(Transform props, Material tableMat, Material itemMat, ItemData item, Vector3 floorPos, Vector3 visual, PrimitiveType shape = PrimitiveType.Cube)
    {
        Table(props, tableMat, floorPos);
        GameObject go = MakeProp("Pickup_" + item.itemId, props, floorPos + new Vector3(0f, 0.95f, 0f), visual, itemMat, shape);
        PickupItem pi = go.AddComponent<PickupItem>();
        SetObj(pi, "item", item);
        return go;
    }

    static GameObject CountableOnTable(Transform props, Material tableMat, Material itemMat, string name, string counter, string display, int total, Vector3 floorPos, Vector3 visual, AudioClip sound, string armItem = "", int armAt = 0, PrimitiveType shape = PrimitiveType.Cube)
    {
        Table(props, tableMat, floorPos);
        GameObject go = MakeProp(name, props, floorPos + new Vector3(0f, 0.85f, 0f), visual, itemMat, shape);
        CollectiblePickup cp = go.AddComponent<CollectiblePickup>();
        SetStr(cp, "displayName", display);
        SetStr(cp, "counterName", counter);
        SetInt(cp, "totalInLevel", total);
        SetStr(cp, "armItemId", armItem);
        SetInt(cp, "armAtCount", armAt);
        SetObj(cp, "pickupSound", sound);
        return go;
    }

    static void SetInt(Object target, string field, int value)
    {
        SerializedProperty p = Prop(target, field, out SerializedObject so);
        if (p == null) return;
        p.intValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static GameObject NoteOnTable(Transform props, Material tableMat, Material paperMat, Vector3 floorPos, string id, string title, string body, string ink, bool backwards, AudioClip sound, bool withTable = true)
    {
        if (withTable) Table(props, tableMat, floorPos);
        GameObject go = MakeProp("Note_" + id, props, floorPos + new Vector3(0f, withTable ? 0.83f : 0.9f, 0f), new Vector3(0.3f, 0.02f, 0.4f), paperMat);
        if (bookPrefab != null)
        {
            Transform vis = go.transform.Find("Visual");
            if (vis != null) Object.DestroyImmediate(vis.gameObject);
            Vector3 p = go.transform.position;
            PlacePack(bookPrefab, go.transform, new Vector3(p.x, p.y - 0.01f, p.z), 0f, 0f, 0.32f, false, out Bounds ignored);
        }
        NotePickup np = go.AddComponent<NotePickup>();
        SetStr(np, "noteId", id);
        SetStr(np, "title", title);
        SetStr(np, "body", body);
        SetStr(np, "hiddenInk", ink);
        SetBool(np, "backwards", backwards);
        SetObj(np, "pickupSound", sound);
        return go;
    }

    static ReadingLamp MakeLamp(Transform props, Material mat, Vector3 floorPos, Transform respawn)
    {
        GameObject go = Box("Reading Lamp", props, floorPos + new Vector3(0f, 0.6f, 0f), new Vector3(0.35f, 1.2f, 0.35f), mat);
        Light light = MakeLight("Lamp Light", go.transform, floorPos + new Vector3(0f, 1.5f, 0f), new Color(1f, 0.82f, 0.5f), 2.2f, 9f);
        if (candlePrefab != null)
        {
            GameObject candle = PlacePack(candlePrefab, props, new Vector3(floorPos.x, 1.2f, floorPos.z), 0f, 0.3f, 0f, false, out Bounds candleBounds);
            candle.name = "Candle";
        }
        ReadingLamp lamp = go.AddComponent<ReadingLamp>();
        SetObj(lamp, "lampLight", light);
        SetObj(lamp, "respawnPoint", respawn);
        return lamp;
    }

    // ---------- Book Head Monster (Asset Store pack) as the Curator ----------
    // Prefab found by its GUID from the pack's demo scene (URP version). If the pack is not imported,
    // the capsule stays. The invisible capsule is kept as the hit box.
    static void UseMonsterModel(GameObject curator, GameObject body, GameObject head)
    {
        string path = AssetDatabase.GUIDToAssetPath("13c307c1fbd2039448b5404174b0d8b5");
        GameObject prefab = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            missing.Add("prefab: BookHeadMonster_URP (Curator stays a capsule)");
            return;
        }

        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        model.transform.SetParent(curator.transform, false);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;

        foreach (Collider c in model.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);

        Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
        if (renderers.Length > 0)
        {
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            if (b.size.y > 0.01f) model.transform.localScale *= 2.1f / b.size.y;

            b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            model.transform.position += Vector3.up * (curator.transform.position.y - b.min.y);
        }

        // The pack has no animations, so give it a simple procedural walk (bob, sway, lean).
        model.AddComponent<CuratorModelMotion>();

        body.GetComponent<Renderer>().enabled = false;
        Object.DestroyImmediate(head);
    }

    // ---------- The Archive scene ----------

    static void BuildArchiveScene(Dictionary<string, ItemData> items, RecipeBook book)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Look: dark, foggy.
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.07f, 0.08f, 0.11f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.07f;
        RenderSettings.fogColor = new Color(0.03f, 0.035f, 0.045f);

        // Materials
        Material floorMat = PackMat("TexturesCom_WoodFine0003_seamless_S", new Color(0.45f, 0.4f, 0.36f), "Floor", Mat("M_Floor", new Color(0.16f, 0.12f, 0.09f)));
        Material wallMat = PackMat("Concrete wall smooth pillar texture", new Color(0.6f, 0.62f, 0.6f), "Wall", Mat("M_Wall", new Color(0.22f, 0.24f, 0.22f), 0.05f));
        Material ceilMat = PackMat("Concrete wall smooth pillar texture", new Color(0.3f, 0.3f, 0.32f), "Ceiling", Mat("M_Ceiling", new Color(0.1f, 0.1f, 0.11f), 0.05f));
        Material doorMat = PackMat("door", new Color(0.7f, 0.65f, 0.6f), "Door", Mat("M_Door", new Color(0.2f, 0.12f, 0.07f)));
        Material tableMat = PackMat("TexturesCom_WoodFine0003_seamless_S", new Color(0.55f, 0.45f, 0.38f), "Wood", Mat("M_Wood", new Color(0.24f, 0.16f, 0.1f)));
        Material shelfMat = PackMat("TexturesCom_WoodFine0003_seamless_S", new Color(0.35f, 0.28f, 0.22f), "Shelf", Mat("M_Shelf", new Color(0.17f, 0.11f, 0.07f)));
        Material paperMat = Mat("M_Paper", new Color(0.8f, 0.76f, 0.62f), 0.05f);
        Material metalMat = Mat("M_Metal", new Color(0.35f, 0.36f, 0.38f), 0.5f);
        Material lampMat = Mat("M_Lamp", new Color(0.7f, 0.55f, 0.25f), 0.4f);
        Material glassMat = Mat("M_Glass", new Color(0.65f, 0.8f, 0.9f), 0.9f);
        Material purpleMat = Mat("M_Purple", new Color(0.5f, 0.3f, 0.85f), 0.4f);
        Material filmMat = Mat("M_Film", new Color(0.9f, 0.5f, 0.15f));
        Material greenMat = Mat("M_Green", new Color(0.2f, 0.7f, 0.3f));
        Material redMat = Mat("M_Red", new Color(0.8f, 0.2f, 0.2f));
        Material blueMat = Mat("M_Blue", new Color(0.25f, 0.4f, 0.9f));
        Material goldMat = Mat("M_Gold", new Color(0.95f, 0.78f, 0.25f), 0.6f);
        Material waterMat = Mat("M_Water", new Color(0.05f, 0.12f, 0.16f), 0.9f);
        Material curatorMat = Mat("M_Curator", new Color(0.05f, 0.04f, 0.05f), 0.1f);
        Material pianoMat = Mat("M_Piano", new Color(0.05f, 0.05f, 0.06f), 0.6f);
        Material lockerMat = Mat("M_Locker", new Color(0.3f, 0.35f, 0.33f), 0.4f);

        // Audio
        AudioClip doorOpen = Clip("Audio/Doors/door_open.wav");
        AudioClip doorClose = Clip("Audio/Doors/door_close.wav");
        AudioClip doorLocked = Clip("Audio/Doors/door_locked.wav");
        AudioClip doorUnlock = Clip("Audio/Doors/door_unlock.wav");
        AudioClip solved = Clip("Audio/UI/puzzle_solved.wav");
        AudioClip noteSound = Clip("Audio/UI/note_pickup.wav");
        AudioClip keySound = Clip("Audio/UI/key_jingle.wav");

        // Roots
        var levelRoot = new GameObject("Level").transform;      // floors, walls, shelves: the NavMesh is built from this
        var ceilings = new GameObject("Ceilings").transform;
        var doors = new GameObject("Doors").transform;
        var props = new GameObject("Props").transform;
        var rooms = new GameObject("Rooms").transform;
        var lights = new GameObject("Lights").transform;
        var managers = new GameObject("Managers");

        // Room shells (floor + ceiling), rooms touch at their shared walls.
        RoomShell(levelRoot, ceilings, floorMat, ceilMat, "Foyer", -12, 0, -6, 6);
        RoomShell(levelRoot, ceilings, floorMat, ceilMat, "Hall", 0, 40, -2, 2);
        RoomShell(levelRoot, ceilings, floorMat, ceilMat, "ReadingRoom", 4, 16, 2, 14);
        RoomShell(levelRoot, ceilings, floorMat, ceilMat, "Darkroom", 4, 12, -8, -2);
        RoomShell(levelRoot, ceilings, floorMat, ceilMat, "Nook", 18, 22, -6, -2);
        RoomShell(levelRoot, ceilings, floorMat, ceilMat, "Stacks", 24, 38, 2, 16);
        RoomShell(levelRoot, ceilings, floorMat, ceilMat, "Basement", 24, 36, -14, -2);
        RoomShell(levelRoot, ceilings, floorMat, ceilMat, "Vault", 40, 52, -6, 6);

        // Walls (gaps are door positions)
        WallAlongZ(levelRoot, wallMat, -12f, -6f, 6f);
        WallAlongX(levelRoot, wallMat, 6f, -12f, 0f);
        WallAlongX(levelRoot, wallMat, -6f, -12f, 0f);
        WallAlongZ(levelRoot, wallMat, 0f, -6f, 6f, 0f);                    // Foyer - Hall
        WallAlongX(levelRoot, wallMat, 2f, 0f, 40f, 10f, 31f);              // Hall north: Reading Room, Stacks
        WallAlongX(levelRoot, wallMat, -2f, 0f, 40f, 8f, 20f, 30f);         // Hall south: Darkroom, Nook, Basement
        WallAlongZ(levelRoot, wallMat, 40f, -6f, 6f, 0f);                   // Hall - Vault
        WallAlongZ(levelRoot, wallMat, 4f, 2f, 14f);                        // Reading Room
        WallAlongZ(levelRoot, wallMat, 16f, 2f, 14f);
        WallAlongX(levelRoot, wallMat, 14f, 4f, 16f);
        WallAlongZ(levelRoot, wallMat, 4f, -8f, -2f);                       // Darkroom
        WallAlongZ(levelRoot, wallMat, 12f, -8f, -2f);
        WallAlongX(levelRoot, wallMat, -8f, 4f, 12f);
        WallAlongZ(levelRoot, wallMat, 18f, -6f, -2f);                      // Nook
        WallAlongZ(levelRoot, wallMat, 22f, -6f, -2f);
        WallAlongX(levelRoot, wallMat, -6f, 18f, 22f);
        WallAlongZ(levelRoot, wallMat, 24f, 2f, 16f);                       // Stacks
        WallAlongZ(levelRoot, wallMat, 38f, 2f, 16f);
        WallAlongX(levelRoot, wallMat, 16f, 24f, 38f);
        WallAlongZ(levelRoot, wallMat, 24f, -14f, -2f);                     // Basement
        WallAlongZ(levelRoot, wallMat, 36f, -14f, -2f);
        WallAlongX(levelRoot, wallMat, -14f, 24f, 36f);
        WallAlongX(levelRoot, wallMat, 6f, 40f, 52f);                       // Vault
        WallAlongX(levelRoot, wallMat, -6f, 40f, 52f);
        WallAlongZ(levelRoot, wallMat, 52f, -6f, 6f, 0f);                   // Vault exit

        // Stacks: bookshelves (part of the level, so the NavMesh goes around them)
        bookcasePrefab = LoadPrefab("e701c442dd73c844b9f5a0c6ed6e59e1", "bookcase");
        tablePrefab = LoadPrefab("a5ab52c5408d7e0499ce5e019116f6e3", "tabel");
        bookPrefab = LoadPrefab("f5a1bb1bf8641274c88db4c73f943ae4", "book");
        chandelierPrefab = LoadPrefab("2e57ba42788234646b2d6b76f15dac76", "chandiler");
        candlePrefab = LoadPrefab("9d012b73caba62246906034d78994c42", "candle");

        float[] shelfX = { 26.2f, 28.4f, 33.6f, 35.8f };
        for (int si = 0; si < shelfX.Length; si++)
        {
            GameObject shelfBox = Box("Bookshelf", levelRoot, new Vector3(shelfX[si], 1.2f, 10f), new Vector3(0.6f, 2.4f, 10f), shelfMat);
            DecorateShelf(props, shelfBox, shelfX[si], 10f, 10f, si);
        }

        // Rooms (graph nodes). Patrol points are only in rooms where the Curator walks.
        RoomNode foyer = MakeRoom(rooms, "Foyer", -12, 0, -6, 6, true, new Vector3(-6f, 0f, 0f), 90f);
        RoomNode hall = MakeRoom(rooms, "Hall", 0, 40, -2, 2, false, new Vector3(2f, 0f, 0f), 90f,
            new Vector3(6f, 0f, 0f), new Vector3(20f, 0f, 0f), new Vector3(34f, 0f, 0f));
        RoomNode reading = MakeRoom(rooms, "Reading Room", 4, 16, 2, 14, true, new Vector3(8f, 0f, 5f), 0f);
        RoomNode dark = MakeRoom(rooms, "Darkroom", 4, 12, -8, -2, false, new Vector3(8f, 0f, -3f), 180f,
            new Vector3(8f, 0f, -5f));
        RoomNode nook = MakeRoom(rooms, "Nook", 18, 22, -6, -2, true, new Vector3(20f, 0f, -3f), 180f);
        RoomNode stacks = MakeRoom(rooms, "Stacks", 24, 38, 2, 16, false, new Vector3(31f, 0f, 4f), 0f,
            new Vector3(31f, 0f, 6f), new Vector3(31f, 0f, 12f), new Vector3(27.3f, 0f, 8f));
        RoomNode basement = MakeRoom(rooms, "Flooded Basement", 24, 36, -14, -2, false, new Vector3(30f, 0f, -4f), 180f,
            new Vector3(30f, 0f, -8f), new Vector3(28f, 0f, -12f));
        RoomNode vault = MakeRoom(rooms, "Vault", 40, 52, -6, 6, false, new Vector3(42f, 0f, 0f), 90f,
            new Vector3(46f, 0f, 3f), new Vector3(46f, 0f, -3f));

        // Doors
        Door dFoyerHall = MakeDoor(doors, doorMat, "Door Foyer-Hall", false, 0f, 0f, foyer, hall, false, "", false, 100f, "", doorOpen, doorClose, doorLocked, doorUnlock);
        Door dReading = MakeDoor(doors, doorMat, "Door Hall-Reading", true, 2f, 10f, hall, reading, false, "", false, -100f, "", doorOpen, doorClose, doorLocked, doorUnlock);
        Door dDark = MakeDoor(doors, doorMat, "Door Hall-Darkroom", true, -2f, 8f, hall, dark, false, "", false, 100f, "", doorOpen, doorClose, doorLocked, doorUnlock);
        Door dNook = MakeDoor(doors, doorMat, "Door Hall-Nook", true, -2f, 20f, hall, nook, false, "", false, 100f, "", doorOpen, doorClose, doorLocked, doorUnlock);
        Door dStacks = MakeDoor(doors, doorMat, "Door Hall-Stacks", true, 2f, 31f, hall, stacks, true, "", false, -100f, "Locked. The latch is rusted shut. Something in the Darkroom might help.", doorOpen, doorClose, doorLocked, doorUnlock);
        Door dBasement = MakeDoor(doors, doorMat, "Door Hall-Basement", true, -2f, 30f, hall, basement, true, "", false, 100f, "Locked. Cold water seeps under it. A tune hangs in the Reading Room.", doorOpen, doorClose, doorLocked, doorUnlock);
        Door dVault = MakeDoor(doors, doorMat, "Door Hall-Vault", false, 40f, 0f, hall, vault, true, "", false, 100f, "Locked. A steel door. A locker somewhere has a way in.", doorOpen, doorClose, doorLocked, doorUnlock);
        Door dExit = MakeDoor(doors, doorMat, "Door Vault-Exit", false, 52f, 0f, vault, null, true, "vault_key", true, 100f, "The exit is locked. You need the vault key.", doorOpen, doorClose, doorLocked, doorUnlock);

        // Lights: cold and dim in the dangerous rooms, warm in the safe ones.
        Color cold = new Color(0.55f, 0.65f, 0.85f);
        Color warm = new Color(1f, 0.8f, 0.5f);
        foreach (float lx in new[] { 5f, 15f, 25f, 35f })
            MakeLight("Hall Light", lights, new Vector3(lx, 3f, 0f), cold, 0.6f, 9f);
        MakeLight("Foyer Light", lights, new Vector3(-6f, 3f, 0f), warm, 1.0f, 12f);
        MakeLight("Reading Light", lights, new Vector3(10f, 3f, 8f), warm, 1.0f, 12f);
        MakeLight("Nook Light", lights, new Vector3(20f, 3f, -4f), warm, 1.0f, 7f);
        MakeLight("Darkroom Red Light", lights, new Vector3(8f, 3f, -5f), new Color(1f, 0.12f, 0.08f), 1.4f, 9f);
        MakeLight("Stacks Light A", lights, new Vector3(31f, 3f, 5f), cold, 0.5f, 8f);
        MakeLight("Stacks Light B", lights, new Vector3(31f, 3f, 13f), cold, 0.5f, 8f);
        MakeLight("Basement Light", lights, new Vector3(30f, 3f, -8f), new Color(0.3f, 0.6f, 0.7f), 0.7f, 11f);
        MakeLight("Vault Light", lights, new Vector3(46f, 3f, 0f), new Color(1f, 0.7f, 0.4f), 0.9f, 12f);

        // Chandeliers hang in the Foyer, Reading Room and Vault
        if (chandelierPrefab != null)
        {
            foreach (Vector3 cp in new[] { new Vector3(-6f, WallH, 0f), new Vector3(10f, WallH, 8f), new Vector3(46f, WallH, 0f) })
            {
                GameObject chand = PlacePack(chandelierPrefab, props, cp, 0f, 0f, 1.6f, true, out Bounds ignored);
                chand.name = "Chandelier";
            }
        }

        // Reading lamps (checkpoints) in the three safe rooms
        MakeLamp(props, lampMat, new Vector3(-10.5f, 0f, 4f), foyer.respawnPoint);
        MakeLamp(props, lampMat, new Vector3(6f, 0f, 12f), reading.respawnPoint);
        MakeLamp(props, lampMat, new Vector3(20f, 0f, -5f), nook.respawnPoint);

        // ---- Foyer ----
        ItemOnTable(props, tableMat, metalMat, items["camera"], new Vector3(-9f, 0f, -4.5f), new Vector3(0.3f, 0.2f, 0.2f));
        CountableOnTable(props, tableMat, filmMat, "Film 1", "film", "Film", 3, new Vector3(-3f, 0f, 4.5f), new Vector3(0.18f, 0.03f, 0.12f), noteSound);
        NoteOnTable(props, tableMat, paperMat, new Vector3(-9f, 0f, 1f), "welcome", "Taped to the door",
            "Do not run. He hears everything.\n\nWASD move, Shift run (loud), Ctrl crouch (quiet).\nE use, Q inspect, 1 to 5 choose an item, C combine two items, F flashlight, Tab journal.\n\nLight a reading lamp to be safe.\nThe Evidence Camera on the table is broken. Find three pieces of film and develop them in the Darkroom.",
            "", false, noteSound);

        // ---- Hall ----
        CountableOnTable(props, tableMat, filmMat, "Film 2", "film", "Film", 3, new Vector3(14f, 0f, -1.2f), new Vector3(0.18f, 0.03f, 0.12f), noteSound);
        NoteOnTable(props, tableMat, paperMat, new Vector3(26f, 0f, 1.2f), "ledger", "Ledger page",
            "The Curator keeps his keys in the Vault. He does not like them touched.",
            "Take the key and a bell will wake him. Run for the east door.", false, noteSound);

        // ---- Reading Room ----
        ItemOnTable(props, tableMat, Mat("M_MusicBox", new Color(0.4f, 0.25f, 0.12f)), items["musicbox"], new Vector3(6f, 0f, 6f), new Vector3(0.3f, 0.22f, 0.22f));
        CountableOnTable(props, tableMat, filmMat, "Film 3", "film", "Film", 3, new Vector3(14f, 0f, 5f), new Vector3(0.18f, 0.03f, 0.12f), noteSound);
        NoteOnTable(props, tableMat, paperMat, new Vector3(14f, 0f, 9f), "sheet1", "Sheet music (I)", "First bars of the lullaby:\n\nE   G", "", false, noteSound);
        NoteOnTable(props, tableMat, paperMat, new Vector3(13f, 0f, 12.5f), "sheet2", "Sheet music (II)", "Middle bar:\n\nE", "", false, noteSound);

        GameObject piano = Box("Piano", props, new Vector3(10f, 0.55f, 12.8f), new Vector3(2.2f, 1.1f, 0.8f), pianoMat);
        MelodyPuzzle melody = piano.AddComponent<MelodyPuzzle>();
        SetStr(melody, "armItemId", "musicbox");
        SetObjs(melody, "unlocks", new Object[] { dBasement });
        SetStr(melody, "setFlag", "music_solved");
        SetObj(melody, "solvedSound", solved);
        SetStr(melody, "solvedMessage", "The lullaby rings out. The Music Box hums, and somewhere a lock clicks open.");
        SetStr(melody, "panelTitle", "The Piano");

        // ---- Darkroom ----
        GameObject tray = Box("Developing Tray", props, new Vector3(8f, 0.45f, -7.2f), new Vector3(1.6f, 0.9f, 0.8f), Mat("M_Tray", new Color(0.25f, 0.05f, 0.05f), 0.5f));
        DevelopingTray dev = tray.AddComponent<DevelopingTray>();
        SetStr(dev, "armItemId", "camera");
        SetObjs(dev, "unlocks", new Object[] { dStacks });
        SetStr(dev, "setFlag", "film_developed");
        SetObj(dev, "solvedSound", solved);
        SetStr(dev, "solvedMessage", "The photographs bloom in the red light. The Camera is ready, and a latch in the Hall clicks open.");

        // ---- Stacks ----
        ItemOnTable(props, tableMat, glassMat, items["mirror"], new Vector3(31f, 0f, 8f), new Vector3(0.25f, 0.3f, 0.04f));
        ItemOnTable(props, tableMat, purpleMat, items["uvlantern"], new Vector3(27.3f, 0f, 13f), new Vector3(0.14f, 0.2f, 0.14f), PrimitiveType.Cylinder);
        CountableOnTable(props, tableMat, greenMat, "Battery 1", "battery", "Battery", 2, new Vector3(25f, 0f, 14f), new Vector3(0.07f, 0.12f, 0.07f), noteSound, "uvlantern", 2, PrimitiveType.Cylinder);
        NoteOnTable(props, tableMat, paperMat, new Vector3(31f, 0f, 14f), "sheet3", "Sheet music (III)", "Last bars of the lullaby:\n\nC   D", "", false, noteSound);
        NoteOnTable(props, tableMat, paperMat, new Vector3(36.8f, 0f, 13f), "mirror_note", "A note, written backwards",
            "Locker code: 417\nHe hides it where only mirrors look.", "", true, noteSound);

        GameObject mirrorWall = Box("Wall Mirror", props, new Vector3(37.8f, 1.4f, 9f), new Vector3(0.06f, 1.8f, 1.2f), glassMat);
        mirrorWall.AddComponent<MirrorSurface>();

        GameObject locker = Box("Locker", props, new Vector3(31f, 1.0f, 15.6f), new Vector3(1.0f, 2.0f, 0.5f), lockerMat);
        CodeLockPuzzle lockPuzzle = locker.AddComponent<CodeLockPuzzle>();
        SetStr(lockPuzzle, "armItemId", "mirror");
        SetObjs(lockPuzzle, "unlocks", new Object[] { dVault });
        SetStr(lockPuzzle, "setFlag", "locker_open");
        SetObj(lockPuzzle, "solvedSound", solved);
        SetStr(lockPuzzle, "solvedMessage", "The locker opens. The Mirror Shard is clean and bright, and a steel door groans somewhere in the Hall.");
        SetStr(lockPuzzle, "panelTitle", "The Locker");

        // ---- Flooded Basement ----
        Box("Water", props, new Vector3(30f, 0.18f, -8f), new Vector3(11.8f, 0.02f, 11.8f), waterMat, false);
        ItemOnTable(props, tableMat, metalMat, items["tuningfork"], new Vector3(30f, 0f, -12.5f), new Vector3(0.05f, 0.25f, 0.05f), PrimitiveType.Cylinder);
        CountableOnTable(props, tableMat, greenMat, "Battery 2", "battery", "Battery", 2, new Vector3(26f, 0f, -12f), new Vector3(0.07f, 0.12f, 0.07f), noteSound, "uvlantern", 2, PrimitiveType.Cylinder);
        NoteOnTable(props, tableMat, paperMat, new Vector3(26f, 0f, -4f), "tuning_chart", "Tuning chart",
            "Deep tone: the GREEN door\nMiddle tone: the RED door\nHigh tone: the BLUE door", "", false, noteSound);
        Box("Door Green", props, new Vector3(24.25f, 1.2f, -8f), new Vector3(0.1f, 2f, 1.0f), greenMat, false);
        Box("Door Red", props, new Vector3(24.25f, 1.2f, -9.4f), new Vector3(0.1f, 2f, 1.0f), redMat, false);
        Box("Door Blue", props, new Vector3(24.25f, 1.2f, -10.8f), new Vector3(0.1f, 2f, 1.0f), blueMat, false);

        GameObject tonePanel = Box("Tone Panel", props, new Vector3(35.6f, 1.2f, -8f), new Vector3(0.4f, 1.0f, 1.0f), metalMat);
        ToneMatchPuzzle tone = tonePanel.AddComponent<ToneMatchPuzzle>();
        SetStr(tone, "armItemId", "tuningfork");
        SetStr(tone, "setFlag", "tuned");
        SetObj(tone, "solvedSound", solved);
        SetStr(tone, "solvedMessage", "The water goes still. The Tuning Fork rings true.");
        SetStr(tone, "panelTitle", "The Tone Panel");

        // ---- Vault ----
        Box("Pedestal", props, new Vector3(48f, 0.5f, 0f), new Vector3(0.9f, 1.0f, 0.9f), shelfMat);
        GameObject key = MakeProp("Vault Key", props, new Vector3(48f, 1.12f, 0f), new Vector3(0.28f, 0.06f, 0.1f), goldMat);
        FlagPickup fp = key.AddComponent<FlagPickup>();
        SetStr(fp, "displayName", "Vault key");
        SetStr(fp, "flagName", "vault_key");
        SetObj(fp, "pickupSound", keySound);
        SetObj(fp, "alarmSound", Clip("Audio/UI/vault_alarm.wav"));

        // ---- Managers ----
        managers.AddComponent<RoomGraph>();
        RuntimeNavMesh nav = managers.AddComponent<RuntimeNavMesh>();
        managers.AddComponent<PauseMenu>();
        GameManager gm = managers.AddComponent<GameManager>();
        SetObj(gm, "winSound", Clip("Audio/UI/escape.wav"));
        AmbientAudio ambient = managers.AddComponent<AmbientAudio>();
        SetObj(ambient, "loop", Clip("Audio/Ambience/ambience_loop.wav"));
        SetObjs(ambient, "oneShots", new Object[]
        {
            Clip("Audio/Ambience/drip_01.wav"), Clip("Audio/Ambience/drip_02.wav"), Clip("Audio/Ambience/drip_03.wav"),
            Clip("Audio/Ambience/creak_01.wav"), Clip("Audio/Ambience/creak_02.wav"), Clip("Audio/Ambience/creak_03.wav")
        });

        // ---- Player ----
        var player = new GameObject("Player");
        player.transform.position = new Vector3(-6f, 0f, 0f);
        player.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(player.transform, false);
        camGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        Camera cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.05f;
        cam.fieldOfView = 70f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.03f, 0.035f, 0.045f);
        camGo.AddComponent<AudioListener>();

        CharacterController cc = player.AddComponent<CharacterController>();
        cc.radius = 0.35f;
        cc.stepOffset = 0.3f;

        PlayerMovement pm = player.AddComponent<PlayerMovement>();
        SetObj(pm, "cameraRoot", camGo.transform);
        player.AddComponent<PlayerHealth>();
        Inventory inventory = player.AddComponent<Inventory>();
        SetObj(inventory, "recipeBook", book);

        FootstepAudio fs = player.AddComponent<FootstepAudio>();
        SetObjs(fs, "footstepClips", new Object[]
        {
            Clip("Audio/Footsteps/footstep_wood_01.wav"), Clip("Audio/Footsteps/footstep_wood_02.wav"), Clip("Audio/Footsteps/footstep_wood_03.wav"),
            Clip("Audio/Footsteps/footstep_wet_01.wav"), Clip("Audio/Footsteps/footstep_wet_02.wav"), Clip("Audio/Footsteps/footstep_wet_03.wav")
        });
        player.AddComponent<GameHUD>();
        player.AddComponent<MinimapHUD>();
        player.AddComponent<Journal>();

        MouseLook look = camGo.AddComponent<MouseLook>();
        SetObj(look, "playerBody", player.transform);
        Interactor interactor = camGo.AddComponent<Interactor>();
        SetObj(interactor, "inventory", inventory);
        camGo.AddComponent<InteractionHUD>();
        WeaponUser weapons = camGo.AddComponent<WeaponUser>();
        SetObj(weapons, "inventory", inventory);
        SetObj(weapons, "interactor", interactor);
        camGo.AddComponent<Flashlight>();

        // ---- The Curator (starts switched off; RuntimeNavMesh switches him on after the NavMesh exists) ----
        var curator = new GameObject("Curator");
        curator.transform.position = new Vector3(34f, 0f, 0f);
        UnityEngine.AI.NavMeshAgent agent = curator.AddComponent<UnityEngine.AI.NavMeshAgent>();
        agent.radius = 0.45f;
        agent.height = 2.1f;
        agent.acceleration = 12f;
        agent.angularSpeed = 240f;
        agent.stoppingDistance = 0.3f;
        curator.AddComponent<AudioSource>();
        CuratorAI ai = curator.AddComponent<CuratorAI>();
        SetObj(ai, "alertSound", Clip("Audio/UI/curator_alert.wav"));
        CuratorFootstepAudio cfs = curator.AddComponent<CuratorFootstepAudio>();
        SetObjs(cfs, "footstepClips", new Object[]
        {
            Clip("Audio/Curator/curator_step_01.wav"), Clip("Audio/Curator/curator_step_02.wav"),
            Clip("Audio/Curator/curator_step_03.wav"), Clip("Audio/Curator/curator_step_04.wav")
        });

        GameObject body = Box("Body", curator.transform, curator.transform.position + new Vector3(0f, 1.05f, 0f), new Vector3(0.8f, 1.05f, 0.8f), curatorMat, true, PrimitiveType.Capsule);
        body.transform.SetParent(curator.transform, true);
        GameObject head = Box("Head", curator.transform, curator.transform.position + new Vector3(0f, 2.15f, 0f), new Vector3(0.35f, 0.5f, 0.35f), curatorMat, false, PrimitiveType.Sphere);
        UseMonsterModel(curator, body, head);
        MakeLight("Curator Glow", curator.transform, curator.transform.position + new Vector3(0f, 1.2f, 0f), new Color(0.8f, 0.1f, 0.1f), 0.5f, 3.5f);
        curator.SetActive(false);

        SetObj(nav, "levelRoot", levelRoot);
        SetObjs(nav, "activateAfterBake", new Object[] { curator });

        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenesDir + "/Archive.unity");
    }
}
#endif
