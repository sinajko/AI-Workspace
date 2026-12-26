using UnityEngine;

// DungeonExternalHero: Held als Mann mit Ruestung statt Cyborg
// (Janis, 26.12. 22:50: Charakter-Pack suchen; 22:51: Sachen
// selber besorgen, nicht jedes Mal fragen).
//
// Modell: Quaternius "RPG Characters - Nov 2020", Warrior
// (Mann, Ruestung, Schulterplatten, Waffenrock wie Mantel),
// CC0 1.0, frei auch kommerziell. Quelle/Lizenz in
// QUELLEN-EXTERNER-HELD.txt (Repo + PC). FBX + Textur liegen
// auf Janis' PC unter Assets/Resources/ExternalHero/, damit
// Play UND Player-Build laden. Fehlt das Modell, false ->
// Cyborg-Pawn (Editor) bzw. Code-Held als Fallback.
//
// Animationen sind die eigenen Clips des Modells (Idle/Walk/
// Run/Sword_AttackFast) ueber HeroAnimDriver im Native-Modus
// (Generic-Rig, kein Humanoid-Avatar noetig).
public static class DungeonExternalHero
{
    // isPlayer=false: NPC (Questgeber/Vendor) - nur Idle,
    // keine Axt, kein Glow-Ring, kein Angriff (Janis 27.12.).
    public static bool TryBuild(Transform parent, float height,
                                Color accent, Color visor,
                                bool isPlayer = false)
    {
        try
        {
            var prefab = Resources.Load<GameObject>("ExternalHero/Warrior");
            if (prefab == null) return false;
            var hero = Object.Instantiate(prefab, parent);
            hero.name = "ExternalHeroModel";
            hero.transform.localPosition = Vector3.zero;
            hero.transform.localRotation = Quaternion.identity;
            hero.transform.localScale = Vector3.one;

            // Gemessen auf Zielhoehe skalieren, Fuesse auf
            // Parent-Hoehe, Mitte auf Parent-Mitte.
            Bounds b = RendererBounds(hero);
            if (b.size.y < 0.1f) { Object.Destroy(hero); return false; }
            float u = height / b.size.y;
            hero.transform.localScale = Vector3.one * u;
            Bounds b2 = RendererBounds(hero);
            Vector3 lp = hero.transform.localPosition;
            lp.x += parent.position.x - b2.center.x;
            lp.z += parent.position.z - b2.center.z;
            lp.y += parent.position.y - b2.min.y;
            hero.transform.localPosition = lp;

            foreach (var col in hero.GetComponentsInChildren<Collider>(true))
                Object.Destroy(col);
            DungeonMaterialFix.FixUnder(hero);

            // Textur zuweisen + dunkler Trailer-Tint (Nachtstadt,
            // kein helles Fantasy-Blau/Weiss). Schwert ausblenden,
            // dafuer kommt die Neon-Axt in die Hand.
            var tex = Resources.Load<Texture2D>("ExternalHero/Warrior_Texture");
            foreach (var r in hero.GetComponentsInChildren<Renderer>(true))
            {
                string rn = r.gameObject.name.ToLowerInvariant();
                if (rn.Contains("sword")) { r.enabled = false; continue; }
                var mats = r.materials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    if (tex != null)
                    {
                        if (mats[i].HasProperty("_BaseMap"))
                            mats[i].SetTexture("_BaseMap", tex);
                        if (mats[i].HasProperty("_MainTex"))
                            mats[i].SetTexture("_MainTex", tex);
                    }
                    Color tint = new Color(0.55f, 0.60f, 0.74f);
                    if (mats[i].HasProperty("_BaseColor"))
                        mats[i].SetColor("_BaseColor", tint);
                    if (mats[i].HasProperty("_Color"))
                        mats[i].SetColor("_Color", tint);
                    if (mats[i].HasProperty("_Smoothness"))
                        mats[i].SetFloat("_Smoothness", 0.38f);
                }
                r.materials = mats;
            }

            float s = height / 1.8f;
            Material visorGlow = DungeonCityVisuals.CreateMaterial(visor, true);

            // Cyan-Visier-Band vor dem Gesicht (Trailer-Look).
            // Am Hero-Root statt Kopf-Bone: vorhersehbare Lage,
            // Kopf bewegt sich in den Clips nur wenig.
            var band = GameObject.CreatePrimitive(PrimitiveType.Cube);
            band.name = "HeroVisor";
            band.transform.SetParent(parent, false);
            band.transform.localPosition = new Vector3(0f, height * 0.845f, 0.20f * s);
            band.transform.localScale = new Vector3(0.30f * s, 0.055f * s, 0.10f * s);
            DungeonCityVisuals.DestroyObject(band.GetComponent<Collider>());
            if (visorGlow != null)
                band.GetComponent<Renderer>().material = visorGlow;

            // Dunkle Mantel-Schuerze hinten (wie hero.jpg).
            var coat = GameObject.CreatePrimitive(PrimitiveType.Cube);
            coat.name = "HeroCoatBack";
            coat.transform.SetParent(parent, false);
            coat.transform.localPosition = new Vector3(0f, height * 0.42f, -0.24f * s);
            coat.transform.localScale = new Vector3(0.54f * s, height * 0.52f, 0.06f * s);
            coat.transform.localRotation = Quaternion.Euler(7f, 0f, 0f);
            DungeonCityVisuals.DestroyObject(coat.GetComponent<Collider>());
            coat.GetComponent<Renderer>().material =
                DungeonCityVisuals.CreateMaterial(
                    new Color(0.07f, 0.06f, 0.07f), false);

            // Neon-Axt an den rechten Unterarm (Hand-Ende).
            // Skalen-Kompensation, damit die Axt Weltgroesse hat,
            // egal in welchen Einheiten das FBX importiert wurde.
            Transform armR = FindBone(hero.transform, "LowerArm.R");
            if (isPlayer && armR != null)
            {
                var axePivot = new GameObject("HeroAxe");
                axePivot.transform.SetParent(armR, false);
                float inv = 1f / Mathf.Max(armR.lossyScale.x, 0.0001f);
                axePivot.transform.localPosition = new Vector3(0f, 0.30f * s * inv, 0f);
                axePivot.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                axePivot.transform.localScale = Vector3.one * inv;
                DungeonAxe.Build(axePivot.transform, s, accent);
            }

            // Boden-Glow-Ring wie bisher (Zielmarkierung, nur Spieler).
            for (int i = 0; isPlayer && i < 24; i++)
            {
                float a = i * Mathf.PI * 2f / 24f;
                var seg = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                seg.name = "HeroGlowRing";
                seg.transform.SetParent(parent, false);
                seg.transform.localPosition = new Vector3(
                    Mathf.Cos(a) * 0.62f * s, 0.035f,
                    Mathf.Sin(a) * 0.62f * s);
                seg.transform.localScale =
                    new Vector3(0.09f * s, 0.035f, 0.09f * s);
                DungeonCityVisuals.DestroyObject(seg.GetComponent<Collider>());
                if (visorGlow != null)
                    seg.GetComponent<Renderer>().material = visorGlow;
            }

            // Eigene Animationen des Modells.
            var animator = hero.GetComponentInChildren<Animator>();
            if (animator == null) animator = hero.AddComponent<Animator>();
            AnimationClip idle = null, walk = null, run = null, attack = null;
            foreach (var clip in Resources.LoadAll<AnimationClip>("ExternalHero/Warrior"))
            {
                if (clip == null || clip.name.StartsWith("__preview__")) continue;
                string n = clip.name.ToLowerInvariant();
                if (n.EndsWith("idle") && idle == null) idle = clip;
                else if (n.EndsWith("walk") && walk == null) walk = clip;
                else if (n.EndsWith("run") && run == null) run = clip;
                else if (n.Contains("sword_attackfast")) attack = clip;
                else if (n.Contains("sword_attack") && attack == null) attack = clip;
            }
            if (idle != null)
            {
                var driver = hero.AddComponent<HeroAnimDriver>();
                driver.Init(animator, idle,
                            isPlayer ? walk : null,
                            isPlayer ? run : null,
                            isPlayer ? attack : null,
                            true, isPlayer);
            }
            Debug.Log(isPlayer
                ? "Dungeon City: Held als Mann mit Ruestung " +
                  "(Quaternius Warrior, CC0, eigene Animationen)."
                : "Dungeon City: NPC als Mann mit Ruestung " +
                  "(nur Idle, schlaegt nicht mit).");
            return true;
        }
        catch { return false; }
    }

    static Transform FindBone(Transform root, string name)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }

    static Bounds RendererBounds(GameObject obj)
    {
        Bounds b = new Bounds(obj.transform.position, Vector3.zero);
        bool first = true;
        foreach (var r in obj.GetComponentsInChildren<Renderer>(true))
        {
            if (first) { b = r.bounds; first = false; }
            else b.Encapsulate(r.bounds);
        }
        return b;
    }
}
