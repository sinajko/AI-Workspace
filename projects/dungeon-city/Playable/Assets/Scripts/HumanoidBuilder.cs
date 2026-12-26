using UnityEngine;

// Builds real humanoid figures from primitives: head, torso, two arms
// with hands, two legs with feet, and a weapon in the right hand.
// Feet are at local y = 0, total height is `height`. Used for the player,
// melee enemies and the boss (4 arms, bigger).
public static class HumanoidBuilder
{
    // bodyMaterial: prozedurale Gegner-Haut (EnemySkinTextures) – wenn
    // gesetzt, tragen Torso, Kopf, Schultern, Arme und Beine diese
    // Textur statt der flachen Body-Farbe. Akzente (Brustplatte,
    // Hände, Füsse, Waffe, Visor) bleiben flach in Accent-Farbe.
    // Null = alles wie bisher (Spieler, Fallback bei fehlender Haut).
    public static GameObject Build(string name, float height, Color body, Color accent, int arms = 2, bool isPlayer = false, bool weapon = true, bool axe = false, Color visorColor = default(Color), Material bodyMaterial = null)
    {
        float s = height / 1.8f; // scale everything from the 1.8 m reference figure
        GameObject root = new GameObject(name);
        Color visorCol = visorColor == Color.clear ? accent : visorColor;

        // Torso (round capsule, not a box)
        GameObject torso = Part(root, PrimitiveType.Capsule, "Torso", new Vector3(0, 1.05f * s, 0), new Vector3(0.55f * s, 0.42f * s, 0.42f * s), body, bodyMaterial);
        // Chest plate accent (rounded)
        Part(root, PrimitiveType.Sphere, "ChestPlate", new Vector3(0, 1.15f * s, 0.18f * s), new Vector3(0.44f * s, 0.32f * s, 0.2f * s), accent);

        // Long coat for the hero (dark, hangs over the hips)
        if (isPlayer)
            Part(root, PrimitiveType.Capsule, "Coat", new Vector3(0, 0.72f * s, 0), new Vector3(0.62f * s, 0.55f * s, 0.5f * s), body);

        // Head + visor eyes (round)
        Part(root, PrimitiveType.Sphere, "Head", new Vector3(0, 1.62f * s, 0), new Vector3(0.36f * s, 0.36f * s, 0.36f * s), body, bodyMaterial);
        Material glow = DungeonCityVisuals.CreateMaterial(accent, true);
        Material visorGlow = DungeonCityVisuals.CreateMaterial(visorCol, true);
        GameObject visor = Part(root, PrimitiveType.Sphere, "Visor", new Vector3(0, 1.64f * s, 0.15f * s), new Vector3(0.28f * s, 0.09f * s, 0.12f * s), visorCol);
        if (visorGlow != null) visor.GetComponent<Renderer>().material = visorGlow;

        // Round shoulder pads (Diablo/Returnal look)
        Part(root, PrimitiveType.Sphere, "ShoulderL", new Vector3(-0.36f * s, 1.42f * s, 0), new Vector3(0.26f * s, 0.26f * s, 0.26f * s), body, bodyMaterial);
        Part(root, PrimitiveType.Sphere, "ShoulderR", new Vector3(0.36f * s, 1.42f * s, 0), new Vector3(0.26f * s, 0.26f * s, 0.26f * s), body, bodyMaterial);

        // Arms (pivot at shoulder so they can swing)
        Transform armL = LimbPivot(root, "ArmL", new Vector3(-0.34f * s, 1.38f * s, 0));
        LimbSegment(armL, new Vector3(0, -0.28f * s, 0), new Vector3(0.2f * s, 0.34f * s, 0.2f * s), body, bodyMaterial);
        Part(armL.gameObject, PrimitiveType.Sphere, "HandL", new Vector3(0, -0.58f * s, 0), new Vector3(0.16f * s, 0.16f * s, 0.16f * s), accent);
        Transform armR = LimbPivot(root, "ArmR", new Vector3(0.34f * s, 1.38f * s, 0));
        LimbSegment(armR, new Vector3(0, -0.28f * s, 0), new Vector3(0.2f * s, 0.34f * s, 0.2f * s), body, bodyMaterial);
        Part(armR.gameObject, PrimitiveType.Sphere, "HandR", new Vector3(0, -0.58f * s, 0), new Vector3(0.16f * s, 0.16f * s, 0.16f * s), accent);

        // Extra arms for the boss (octopus brute)
        Transform armL2 = null, armR2 = null;
        if (arms >= 4)
        {
            armL2 = LimbPivot(root, "ArmL2", new Vector3(-0.34f * s, 1.05f * s, 0));
            LimbSegment(armL2, new Vector3(0, -0.28f * s, 0), new Vector3(0.2f * s, 0.34f * s, 0.2f * s), accent);
            Part(armL2.gameObject, PrimitiveType.Sphere, "HandL2", new Vector3(0, -0.58f * s, 0), new Vector3(0.16f * s, 0.16f * s, 0.16f * s), body);
            armR2 = LimbPivot(root, "ArmR2", new Vector3(0.34f * s, 1.05f * s, 0));
            LimbSegment(armR2, new Vector3(0, -0.28f * s, 0), new Vector3(0.2f * s, 0.34f * s, 0.2f * s), accent);
            Part(armR2.gameObject, PrimitiveType.Sphere, "HandR2", new Vector3(0, -0.58f * s, 0), new Vector3(0.16f * s, 0.16f * s, 0.16f * s), body);
        }

        // Legs (pivot at hip) + round feet
        Transform legL = LimbPivot(root, "LegL", new Vector3(-0.15f * s, 0.82f * s, 0));
        LimbSegment(legL, new Vector3(0, -0.36f * s, 0), new Vector3(0.22f * s, 0.42f * s, 0.22f * s), body, bodyMaterial);
        Part(legL.gameObject, PrimitiveType.Sphere, "FootL", new Vector3(0, -0.76f * s, 0.06f * s), new Vector3(0.2f * s, 0.12f * s, 0.36f * s), accent);
        Transform legR = LimbPivot(root, "LegR", new Vector3(0.15f * s, 0.82f * s, 0));
        LimbSegment(legR, new Vector3(0, -0.36f * s, 0), new Vector3(0.22f * s, 0.42f * s, 0.22f * s), body, bodyMaterial);
        Part(legR.gameObject, PrimitiveType.Sphere, "FootR", new Vector3(0, -0.76f * s, 0.06f * s), new Vector3(0.2f * s, 0.12f * s, 0.36f * s), accent);

        // Weapon in the right hand: neon sword with a round guard, or the
        // hero's neon axe (twin glowing blades, like the key art).
        // Pack-Waffe zuerst: echte Schwerter aus PurePoly/Armory statt
        // des Code-Schwert-Würfels (nur Gegner – der Held behält seine
        // Neon-Axt). Fehlt das Pack, bleibt das Code-Schwert.
        bool useCodeSword = true;
        if (weapon && !axe)
        {
#if UNITY_EDITOR
            useCodeSword = !DungeonAssetProps.TryAttachPackWeapon(armR.gameObject, s);
#endif
        }
        if (weapon)
        {
            if (axe)
            {
                Part(armR.gameObject, PrimitiveType.Cylinder, "AxeHandle", new Vector3(0, -0.62f * s, 0.1f * s), new Vector3(0.09f * s, 0.9f * s, 0.09f * s), body);
                GameObject bladeL = Part(armR.gameObject, PrimitiveType.Sphere, "AxeBladeL", new Vector3(-0.15f * s, -0.32f * s, 0.1f * s), new Vector3(0.3f * s, 0.36f * s, 0.06f * s), accent);
                GameObject bladeR = Part(armR.gameObject, PrimitiveType.Sphere, "AxeBladeR", new Vector3(0.15f * s, -0.32f * s, 0.1f * s), new Vector3(0.3f * s, 0.36f * s, 0.06f * s), accent);
                if (glow != null)
                {
                    bladeL.GetComponent<Renderer>().material = glow;
                    bladeR.GetComponent<Renderer>().material = glow;
                }
            }
            else if (useCodeSword)
            {
                GameObject sword = Part(armR.gameObject, PrimitiveType.Cube, "Sword", new Vector3(0, -0.62f * s, 0.25f * s), new Vector3(0.07f * s, 0.07f * s, 0.85f * s), accent);
                if (glow != null) sword.GetComponent<Renderer>().material = glow;
                Part(armR.gameObject, PrimitiveType.Sphere, "SwordGuard", new Vector3(0, -0.6f * s, -0.12f * s), new Vector3(0.18f * s, 0.18f * s, 0.1f * s), accent);
            }
        }

        // Walk + attack animation
        var walk = root.AddComponent<HumanoidWalk>();
        walk.armL = armL; walk.armR = armR; walk.legL = legL; walk.legR = legR;
        walk.armL2 = armL2; walk.armR2 = armR2;
        walk.isPlayer = isPlayer;
        return root;
    }

    // Red gun on the hero's back (key art: the hero carries a sword AND a
    // red gun). Built from primitives, parented to the figure root.
    public static void AddBackGun(GameObject figure, Color accent)
    {
        float s = 1f;
        var gun = new GameObject("BackGun");
        gun.transform.SetParent(figure.transform, false);
        gun.transform.localPosition = new Vector3(0, 1.25f * s, -0.3f * s);
        gun.transform.localRotation = Quaternion.Euler(25f, 0, 0);
        Color darkMetal = new Color(0.1f, 0.1f, 0.11f);
        Part(gun, PrimitiveType.Cube, "GunBody", new Vector3(0, 0, 0), new Vector3(0.14f, 0.2f, 0.7f), darkMetal);
        Part(gun, PrimitiveType.Cylinder, "GunBarrel", new Vector3(0, 0.12f, 0.42f), new Vector3(0.09f, 0.35f, 0.09f), darkMetal);
        Material glow = DungeonCityVisuals.CreateMaterial(accent, true);
        var tip = Part(gun, PrimitiveType.Sphere, "GunTip", new Vector3(0, 0.28f, 0.42f), new Vector3(0.12f, 0.12f, 0.12f), accent);
        if (glow != null) tip.GetComponent<Renderer>().material = glow;
        Part(gun, PrimitiveType.Cube, "GunGrip", new Vector3(0, -0.14f, -0.2f), new Vector3(0.1f, 0.2f, 0.12f), darkMetal);
    }

    private static GameObject Part(GameObject parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Color color, Material matOverride = null)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent.transform, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        Object.Destroy(go.GetComponent<Collider>());
        // Geteilte Haut (ein Material für alle Körperteile) statt einer
        // neuen flachen Farbe pro Teil – null = bisheriges Verhalten.
        Material m = matOverride != null ? matOverride : DungeonCityVisuals.CreateMaterial(color);
        if (m != null) go.GetComponent<Renderer>().material = m;
        return go;
    }

    private static Transform LimbPivot(GameObject parent, string name, Vector3 pos)
    {
        GameObject pivot = new GameObject(name);
        pivot.transform.SetParent(parent.transform, false);
        pivot.transform.localPosition = pos;
        return pivot.transform;
    }

    private static void LimbSegment(Transform pivot, Vector3 pos, Vector3 scale, Color color, Material matOverride = null)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = "Segment";
        go.transform.SetParent(pivot, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        Object.Destroy(go.GetComponent<Collider>());
        Material m = matOverride != null ? matOverride : DungeonCityVisuals.CreateMaterial(color);
        if (m != null) go.GetComponent<Renderer>().material = m;
    }
}

// Swings arms and legs while the figure moves; the player's right arm
// swings forward on left mouse click (attack).
public class HumanoidWalk : MonoBehaviour
{
    public Transform armL, armR, legL, legR, armL2, armR2;
    public bool isPlayer;

    private Vector3 lastPos;
    private float phase;

    void Start() { lastPos = transform.position; }

    void Update()
    {
        float speed = (transform.position - lastPos).magnitude / Mathf.Max(Time.deltaTime, 0.001f);
        lastPos = transform.position;
        float move = Mathf.Clamp01(speed / 6f);
        phase += Time.deltaTime * (2f + speed * 2.2f);
        // Bigger, livelier swing + a little idle breathing so the figure
        // never looks frozen stiff.
        float swing = Mathf.Sin(phase) * (0.85f * move + 0.06f);
        float swayZ = Mathf.Cos(phase) * 0.18f * move;

        if (legL) legL.localRotation = Quaternion.Euler(swing * 57f, 0, swayZ * 20f);
        if (legR) legR.localRotation = Quaternion.Euler(-swing * 57f, 0, -swayZ * 20f);
        if (armL) armL.localRotation = Quaternion.Euler(-swing * 57f, 0, swayZ * 30f);
        if (armL2) armL2.localRotation = Quaternion.Euler(-swing * 57f, 0, 0.12f);
        if (armR2) armR2.localRotation = Quaternion.Euler(swing * 57f, 0, -0.12f);
        if (armR)
        {
            float attack = (isPlayer && Input.GetMouseButton(0)) ? -1.1f : 0f;
            armR.localRotation = Quaternion.Euler(swing * 57f + attack * 57f, 0, -swayZ * 30f);
        }
    }
}
