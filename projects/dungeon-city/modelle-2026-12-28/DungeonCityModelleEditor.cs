using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Dungeon City Modelle (28.12.2026): 14 Kreaturen + Held + KrakenBoss +
// Umgebungsteile, texturiert aus den Vorlagenbildern, animiert
// (Idle/Laufen/Schlagen/Springen/Ducken).
// - Stellt beim ersten Oeffnen alle Modelle als echte, bearbeitbare Objekte
//   in die Szene: Janis_Level/DungeonCity_Modelle (wird nie geloescht).
// - Menue "Dungeon City/Modelle in Szene stellen" baut die Aufstellung neu.
// - Materialien aus Assets/DungeonCityModelle/Texturen (URP Lit,
//   Augen/Neon/Portal/Feuer leuchten), Animator mit Idle-Clip.
[InitializeOnLoad]
public static class DungeonCityModelleEditor
{
    const string Root = "Assets/DungeonCityModelle";
    const string ShowcaseName = "DungeonCity_Modelle";
    static bool refreshed;

    static DungeonCityModelleEditor()
    {
        EditorSceneManager.sceneOpened += (s, m) => EditorApplication.delayCall += AutoPlace;
        EditorApplication.delayCall += AutoPlace;
    }

    static string PrefKey { get { return "DungeonCityModellePlaced_" + Application.dataPath; } }

    static void AutoPlace()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += AutoPlace;
            return;
        }
        var scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded) return;
        if (FindShowcase() != null) return;
        if (EditorPrefs.GetBool(PrefKey, false)) return; // Janis hat sie entfernt
        if (AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Kreaturen/Held.fbx") == null)
        {
            if (!refreshed) { refreshed = true; AssetDatabase.Refresh(); }
            EditorApplication.delayCall += AutoPlace;
            return;
        }
        Place();
        EditorPrefs.SetBool(PrefKey, true);
        if (!string.IsNullOrEmpty(scene.path))
            EditorSceneManager.SaveScene(scene);
    }

    [MenuItem("Dungeon City/Modelle in Szene stellen")]
    public static void PlaceMenu()
    {
        Place();
        EditorPrefs.SetBool(PrefKey, true);
        var scene = SceneManager.GetActiveScene();
        if (!string.IsNullOrEmpty(scene.path))
            EditorSceneManager.SaveScene(scene);
    }

    static GameObject FindShowcase()
    {
        var scene = SceneManager.GetActiveScene();
        if (!scene.IsValid()) return null;
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name != "Janis_Level") continue;
            var t = root.transform.Find(ShowcaseName);
            if (t != null) return t.gameObject;
        }
        return null;
    }

    static GameObject EnsureJanisLevel()
    {
        var scene = SceneManager.GetActiveScene();
        foreach (var root in scene.GetRootGameObjects())
            if (root.name == "Janis_Level") { root.SetActive(true); return root; }
        return new GameObject("Janis_Level");
    }

    // Plan B: Spawn (0,0), Tor im Norden. Hauptspiel: Spawn (4,4).
    static Vector3 Origin()
    {
        return File.Exists("Assets/Scripts/PlanBBootstrap.cs")
            ? Vector3.zero
            : new Vector3(14f, 0f, 12f);
    }

    static float GroundY(Vector3 pos)
    {
        RaycastHit hit;
        if (Physics.Raycast(pos + Vector3.up * 60f, Vector3.down, out hit, 120f))
            return hit.point.y;
        return 0f;
    }

    static void Place()
    {
        var old = FindShowcase();
        if (old != null) Object.DestroyImmediate(old);
        var janis = EnsureJanisLevel();
        var showcase = new GameObject(ShowcaseName);
        showcase.transform.SetParent(janis.transform, false);
        var o = Origin();
        int placed = 0, missing = 0;

        // Kreaturen: zwei Reihen noerdlich vom Spawn, Blick zum Spieler.
        string[] row1 = { "Crawler", "ShooterDrone", "Spitter", "Jumper",
                          "KrakenAuge", "Schlange", "GepanzerterMann" };
        string[] row2 = { "KrakenGhul", "FledermausKatze", "Wurm", "Spinne",
                          "KleineFledermaus", "KleineSpinne", "Ratte" };
        for (int i = 0; i < row1.Length; i++)
            placed += Put(showcase.transform, "Kreaturen/" + row1[i] + "_Animiert.fbx",
                          row1[i], o + new Vector3(-18f + i * 6f, 0f, 18f), 0.6f, 180f, ref missing);
        for (int i = 0; i < row2.Length; i++)
            placed += Put(showcase.transform, "Kreaturen/" + row2[i] + "_Animiert.fbx",
                          row2[i], o + new Vector3(-18f + i * 6f, 0f, 26f), 0.6f, 180f, ref missing);
        // Held links, KrakenBoss rechts als Blickfang.
        placed += Put(showcase.transform, "Kreaturen/Held.fbx", "Held",
                      o + new Vector3(-24f, 0f, 14f), 0.5f, 180f, ref missing);
        placed += Put(showcase.transform, "Kreaturen/KrakenBoss.fbx", "KrakenBoss",
                      o + new Vector3(24f, 0f, 22f), 0.9f, 180f, ref missing);

        // Umgebung dahinter: Bodenplatten, Runenweg/-kreis, Portal, Saeulen,
        // Monolith, Mauer, Treppe, Feuer, roter Kreis, Farne.
        for (int i = 0; i < 6; i++)
            placed += Put(showcase.transform, "Umgebung/bodenplatte_4x4.fbx", "Bodenplatte" + i,
                          o + new Vector3(-20f + i * 8f, 0f, 34f), 1f, 0f, ref missing);
        placed += Put(showcase.transform, "Umgebung/runenweg_segment.fbx", "Runenweg",
                      o + new Vector3(0f, 0f, 34f), 1.5f, 90f, ref missing);
        placed += Put(showcase.transform, "Umgebung/runenkreis_teal.fbx", "Runenkreis",
                      o + new Vector3(0f, 0f, 40f), 1.5f, 0f, ref missing);
        placed += Put(showcase.transform, "Umgebung/portal_teal.fbx", "Portal",
                      o + new Vector3(0f, 0f, 46f), 1.2f, 0f, ref missing);
        placed += Put(showcase.transform, "Umgebung/saeule_rune.fbx", "SaeuleL",
                      o + new Vector3(-6f, 0f, 44f), 1f, 0f, ref missing);
        placed += Put(showcase.transform, "Umgebung/saeule_rune.fbx", "SaeuleR",
                      o + new Vector3(6f, 0f, 44f), 1f, 0f, ref missing);
        placed += Put(showcase.transform, "Umgebung/saeule_teal.fbx", "SaeuleTeal",
                      o + new Vector3(-12f, 0f, 42f), 1f, 0f, ref missing);
        placed += Put(showcase.transform, "Umgebung/monolith_runendreieck.fbx", "Monolith",
                      o + new Vector3(12f, 0f, 42f), 1f, 180f, ref missing);
        placed += Put(showcase.transform, "Umgebung/mauer_ruine_4m.fbx", "MauerL",
                      o + new Vector3(-16f, 0f, 46f), 1f, 0f, ref missing);
        placed += Put(showcase.transform, "Umgebung/mauer_ruine_4m.fbx", "MauerR",
                      o + new Vector3(16f, 0f, 46f), 1f, 0f, ref missing);
        placed += Put(showcase.transform, "Umgebung/treppe_stein.fbx", "Treppe",
                      o + new Vector3(-10f, 0f, 38f), 1f, 0f, ref missing);
        placed += Put(showcase.transform, "Umgebung/feuer_orange.fbx", "Feuer",
                      o + new Vector3(-14f, 0f, 36f), 1f, 0f, ref missing);
        placed += Put(showcase.transform, "Umgebung/kreis_rot.fbx", "KreisRot",
                      o + new Vector3(14f, 0f, 36f), 1.5f, 0f, ref missing);
        placed += Put(showcase.transform, "Umgebung/boden_4x4.fbx", "BodenEinzelteil",
                      o + new Vector3(20f, 0f, 38f), 1f, 0f, ref missing);
        for (int i = 0; i < 3; i++)
            placed += Put(showcase.transform, "Umgebung/farn_gruen.fbx", "Farn" + i,
                          o + new Vector3(-8f + i * 8f, 0f, 43f), 1f, 0f, ref missing);

        foreach (var t in showcase.GetComponentsInChildren<Transform>(true))
        {
            t.gameObject.SetActive(true);
            t.gameObject.hideFlags = HideFlags.None;
        }
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log("Dungeon City Modelle in Szene gestellt: " + placed +
                  " Objekte unter Janis_Level/" + ShowcaseName +
                  (missing > 0 ? ", FEHLEN: " + missing : "") +
                  ". Alles bearbeitbar, Ctrl+S speichert.");
    }

    static int Put(Transform parent, string rel, string name, Vector3 pos,
                   float scale, float rotY, ref int missing)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/" + rel);
        if (prefab == null)
        {
            missing++;
            Debug.LogWarning("Dungeon City Modelle: fehlt " + Root + "/" + rel);
            return 0;
        }
        var go = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
        if (go == null) go = Object.Instantiate(prefab);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localScale = Vector3.one * scale;
        go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        go.transform.position = pos;

        ApplyMaterials(go);
        SetupAnimator(go, rel);

        // Auf den Boden setzen (Renderer-Bounds), dann Collider dazu.
        var bounds = GetBounds(go);
        if (bounds.size != Vector3.zero)
        {
            float gy = GroundY(pos);
            go.transform.position += Vector3.up * (gy - bounds.min.y);
            bounds = GetBounds(go);
            var col = go.AddComponent<BoxCollider>();
            col.center = go.transform.InverseTransformPoint(bounds.center);
            col.size = new Vector3(bounds.size.x / scale,
                                   bounds.size.y / scale,
                                   bounds.size.z / scale);
        }
        return 1;
    }

    static Bounds GetBounds(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return new Bounds();
        var b = renderers[0].bounds;
        foreach (var r in renderers) b.Encapsulate(r.bounds);
        return b;
    }

    static readonly Dictionary<string, Material> MatCache = new Dictionary<string, Material>();

    static void ApplyMaterials(GameObject go)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
                if (mats[i] != null) mats[i] = MaterialFor(mats[i].name);
            r.sharedMaterials = mats;
        }
    }

    static Material MaterialFor(string matName)
    {
        Material cached;
        if (MatCache.TryGetValue(matName, out cached) && cached != null) return cached;

        string texName;
        Color tint = Color.white;
        bool glow = false;
        if (matName.StartsWith("TX_"))
        {
            texName = matName.Substring(3);
            glow = texName.Contains("auge") || texName.Contains("neon") ||
                   texName.Contains("portal") || texName.Contains("feuer");
        }
        else if (matName.StartsWith("Stein")) texName = "stein_wand";
        else if (matName == "Moos" || matName == "Farn") texName = "haut_teal";
        else if (matName == "Feuer") { texName = "feuer_amber"; glow = true; }
        else if (matName == "RotGlow") { texName = "feuer_amber"; glow = true; tint = new Color(1f, 0.25f, 0.1f); }
        else if (matName == "TealGlow") { texName = "neon_teal"; glow = true; }
        else if (matName == "Dunkel") texName = "mantel_dunkel";
        else texName = "haut_teal";

        if (!AssetDatabase.IsValidFolder(Root + "/Materialien"))
            AssetDatabase.CreateFolder(Root, "Materialien");
        string path = Root + "/Materialien/" + matName + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Texturen/" + texName + ".png");
        if (tex != null)
        {
            mat.mainTexture = tex;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (glow && mat.HasProperty("_EmissionMap")) mat.SetTexture("_EmissionMap", tex);
        }
        mat.color = tint;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
        if (glow)
        {
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor"))
                mat.SetColor("_EmissionColor", tint * 1.4f);
        }
        else
        {
            mat.DisableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor"))
                mat.SetColor("_EmissionColor", Color.black);
        }
        EditorUtility.SetDirty(mat);
        MatCache[matName] = mat;
        return mat;
    }

    static void SetupAnimator(GameObject go, string rel)
    {
        AnimationClip idle = null;
        foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(Root + "/" + rel))
        {
            var clip = sub as AnimationClip;
            if (clip == null || clip.name.StartsWith("__preview")) continue;
            if (idle == null || clip.name.ToLower().Contains("idle")) idle = clip;
            if (clip.name.ToLower().Contains("idle")) break;
        }
        if (idle == null) return;

        if (!AssetDatabase.IsValidFolder(Root + "/Animatoren"))
            AssetDatabase.CreateFolder(Root, "Animatoren");
        string path = Root + "/Animatoren/" + go.name + ".controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            var state = controller.layers[0].stateMachine.AddState("Idle");
            state.motion = idle;
            controller.layers[0].stateMachine.defaultState = state;
        }
        var animator = go.GetComponent<Animator>();
        if (animator == null) animator = go.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
    }
}
