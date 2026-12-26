using UnityEngine;

// Builds real humanoid figures from primitives: head, torso, two arms
// with hands, two legs with feet, and a weapon in the right hand.
// Feet are at local y = 0, total height is `height`. Used for the
// player, melee enemies and the boss (4 arms, bigger).
//
// Janis, 26.12.: Der Spieler wird jetzt als Konzeptfigur gebaut
// (hero.jpg): Mann mit dunklem Haar, leuchtendem Cyan-Visor, langem
// dunklem Mantel mit hohem Kragen, segmentierter Gunmetal-
// Brustrüstung mit Pink-Neonpunkten, großen geschichteten
// Schulterpanzern, Panzer-Handschuhen, Gürtel mit Taschen,
// Knieschützern/Schienbeinpanzern, schweren Stiefeln, großer
// Doppelklingen-Neon-Axt (pink, Cyan-Kante) und leuchtendem
// Cyan-Energie-Ring in der linken Hand. Kein 2D-Bild am Körper.
// Gegner behalten den bisherigen Bau mit ihren prozeduralen Häuten.
public static class HumanoidBuilder
{
    // bodyMaterial: prozedurale Gegner-Haut (EnemySkinTextures) – wenn
    // gesetzt, tragen Torso, Kopf, Schultern, Arme und Beine diese
    // Textur statt der flachen Body-Farbe. Akzente (Brustplatte,
    // Hände, Füsse, Waffe, Visor) bleiben flach in Accent-Farbe.
    // Null = alles wie bisher (Spieler, Fallback bei fehlender Haut).
    public static GameObject Build(string name, float height, Color body, Color accent, int arms = 2, bool isPlayer = false, bool weapon = true, bool axe = false, Color visorColor = default(Color), Material bodyMaterial = null)
    {
        if (isPlayer) return BuildHero(name, height, body, accent, visorColor);

        float s = height / 1.8f; // scale everything from the 1.8 m reference figure
        GameObject root = new GameObject(name);
        Color visorCol = visorColor == Color.clear ? accent : visorColor;

        // Torso (round capsule, not a box)
        GameObject torso = Part(root, PrimitiveType.Capsule, "Torso", new Vector3(0, 1.05f * s, 0), new Vector3(0.55f * s, 0.42f * s, 0.42f * s), body, bodyMaterial);
        // Chest plate accent (rounded)
        Part(root, PrimitiveType.Sphere, "ChestPlate", new Vector3(0, 1.15f * s, 0.18f * s), new Vector3(0.44f * s, 0.32f * s, 0.2f * s), accent);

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

        // Weapon in the right hand: neon sword with a round guard.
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
        if (weapon && useCodeSword)
        {
            GameObject sword = Part(armR.gameObject, PrimitiveType.Cube, "Sword", new Vector3(0, -0.62f * s, 0.25f * s), new Vector3(0.07f * s, 0.07f * s, 0.85f * s), accent);
            if (glow != null) sword.GetComponent<Renderer>().material = glow;
            Part(armR.gameObject, PrimitiveType.Sphere, "SwordGuard", new Vector3(0, -0.6f * s, -0.12f * s), new Vector3(0.18f * s, 0.18f * s, 0.1f * s), accent);
        }

        // Walk + attack animation
        var walk = root.AddComponent<HumanoidWalk>();
        walk.armL = armL; walk.armR = armR; walk.legL = legL; walk.legR = legR;
        walk.armL2 = armL2; walk.armR2 = armR2;
        walk.isPlayer = isPlayer;
        return root;
    }

    // ---------------------------------------------------------------
    // Der Held nach Konzept (hero.jpg): Cyberpunk-Mann mit Mantel,
    // segmentierter Rüstung, Visor, Neon-Axt und Energie-Ring.
    // ---------------------------------------------------------------
    static GameObject BuildHero(string name, float height, Color body, Color accent, Color visorColor)
    {
        float s = height / 1.8f;
        GameObject root = new GameObject(name);
        Color visorCol = visorColor == Color.clear ? new Color(0.15f, 0.85f, 1f) : visorColor;

        // Farben aus dem Konzept.
        Color skin = new Color(0.78f, 0.58f, 0.44f);
        Color hair = new Color(0.05f, 0.045f, 0.05f);
        Color coat = new Color(0.10f, 0.08f, 0.07f);       // dunkles Leder
        Color coatLight = new Color(0.16f, 0.13f, 0.11f);
        Color gunmetal = new Color(0.23f, 0.24f, 0.27f);   // Rüstungsplatten
        Color gunmetalDark = new Color(0.13f, 0.13f, 0.15f);
        Color pants = new Color(0.08f, 0.08f, 0.09f);
        Color leather = new Color(0.18f, 0.12f, 0.08f);    // Gürtel/Taschen
        Material pinkGlow = DungeonCityVisuals.CreateMaterial(accent, true);
        Material cyanGlow = DungeonCityVisuals.CreateMaterial(visorCol, true);

        // Oberkörper-Gruppe (für Atem-/Twist-Animation), Pivot Hüfte.
        Transform upper = LimbPivot(root, "Upper", new Vector3(0, 0.92f * s, 0));

        // Torso: dunkle Unterrüstung, leicht tailliert.
        Part(upper.gameObject, PrimitiveType.Capsule, "Torso", new Vector3(0, 0.16f * s, 0), new Vector3(0.52f * s, 0.40f * s, 0.38f * s), gunmetalDark);
        // Segmentierte Brustplatten: 3 Reihen übereinander, vorne.
        for (int row = 0; row < 3; row++)
        {
            float y = (0.38f - row * 0.17f) * s;
            float w = (0.46f - row * 0.045f) * s;
            Part(upper.gameObject, PrimitiveType.Sphere, "ChestPlate" + row,
                new Vector3(0, y, 0.13f * s), new Vector3(w, 0.20f * s, 0.24f * s), gunmetal);
            // Pink-Neonpunkte auf den Platten (Konzept).
            for (int i = -1; i <= 1; i += 2)
            {
                var dot = Part(upper.gameObject, PrimitiveType.Sphere, "ChestDot",
                    new Vector3(i * 0.13f * s, y, 0.24f * s), new Vector3(0.035f * s, 0.035f * s, 0.035f * s), accent);
                if (pinkGlow != null) dot.GetComponent<Renderer>().material = pinkGlow;
            }
        }
        // Cyan-Kernlicht in der Brustmitte.
        var core = Part(upper.gameObject, PrimitiveType.Sphere, "ChestCore",
            new Vector3(0, 0.21f * s, 0.25f * s), new Vector3(0.07f * s, 0.10f * s, 0.05f * s), visorCol);
        if (cyanGlow != null) core.GetComponent<Renderer>().material = cyanGlow;
        // Bauchplatten kleiner weiter.
        Part(upper.gameObject, PrimitiveType.Sphere, "AbsPlate", new Vector3(0, -0.12f * s, 0.11f * s), new Vector3(0.36f * s, 0.18f * s, 0.20f * s), gunmetalDark);

        // Mantel-Schultern + hoher Kragen (Konzept: Trenchcoat).
        Part(upper.gameObject, PrimitiveType.Capsule, "CoatShoulders", new Vector3(0, 0.34f * s, -0.06f * s), new Vector3(0.60f * s, 0.30f * s, 0.44f * s), coat);
        var collar = Part(upper.gameObject, PrimitiveType.Cylinder, "Collar", new Vector3(0, 0.58f * s, -0.03f * s), new Vector3(0.34f * s, 0.16f * s, 0.34f * s), coatLight);
        collar.transform.localRotation = Quaternion.Euler(-8f, 0, 0);

        // Kopf: Haut, dunkles Haar (zurückgekämmt), Bart-Ansatz, Visor.
        Transform headPivot = LimbPivot(upper.gameObject, "HeadPivot", new Vector3(0, 0.62f * s, 0));
        Part(headPivot.gameObject, PrimitiveType.Sphere, "Head", new Vector3(0, 0.10f * s, 0), new Vector3(0.30f * s, 0.34f * s, 0.31f * s), skin);
        // Haar-Kappe oben/hinten.
        Part(headPivot.gameObject, PrimitiveType.Sphere, "Hair", new Vector3(0, 0.17f * s, -0.045f * s), new Vector3(0.32f * s, 0.30f * s, 0.33f * s), hair);
        // Gesicht vorne wieder freilegen: Haut-Kugel leicht vor.
        Part(headPivot.gameObject, PrimitiveType.Sphere, "Face", new Vector3(0, 0.07f * s, 0.055f * s), new Vector3(0.26f * s, 0.28f * s, 0.26f * s), skin);
        // Bart am Kinn.
        Part(headPivot.gameObject, PrimitiveType.Sphere, "Beard", new Vector3(0, -0.03f * s, 0.09f * s), new Vector3(0.20f * s, 0.14f * s, 0.16f * s), hair);
        // Visor-Band quer über die Augen, Cyan mit Pink-Mitte.
        var visor = Part(headPivot.gameObject, PrimitiveType.Sphere, "Visor", new Vector3(0, 0.13f * s, 0.11f * s), new Vector3(0.34f * s, 0.10f * s, 0.20f * s), visorCol);
        if (cyanGlow != null) visor.GetComponent<Renderer>().material = cyanGlow;
        var visorDot = Part(headPivot.gameObject, PrimitiveType.Sphere, "VisorDot", new Vector3(0, 0.13f * s, 0.20f * s), new Vector3(0.06f * s, 0.06f * s, 0.04f * s), accent);
        if (pinkGlow != null) visorDot.GetComponent<Renderer>().material = pinkGlow;
        // Visor-Bügel an den Seiten.
        for (int i = -1; i <= 1; i += 2)
            Part(headPivot.gameObject, PrimitiveType.Sphere, "VisorSide", new Vector3(i * 0.16f * s, 0.13f * s, 0), new Vector3(0.07f * s, 0.09f * s, 0.16f * s), gunmetalDark);

        // Große geschichtete Schulterpanzer (3 Platten pro Seite).
        for (int side = -1; side <= 1; side += 2)
        {
            for (int layer = 0; layer < 3; layer++)
            {
                Part(upper.gameObject, PrimitiveType.Sphere, "Pauldron",
                    new Vector3(side * (0.34f + layer * 0.035f) * s, (0.48f - layer * 0.09f) * s, 0),
                    new Vector3((0.30f - layer * 0.03f) * s, 0.16f * s, 0.32f * s),
                    layer == 1 ? gunmetalDark : gunmetal);
            }
            // Pink-Streifen auf dem Schulterpanzer.
            var stripe = Part(upper.gameObject, PrimitiveType.Sphere, "PauldronStripe",
                new Vector3(side * 0.40f * s, 0.42f * s, 0.10f * s), new Vector3(0.05f * s, 0.05f * s, 0.05f * s), accent);
            if (pinkGlow != null) stripe.GetComponent<Renderer>().material = pinkGlow;
        }

        // Arme: Mantel-Ärmel oben, Panzer-Unterarm, Handschuh.
        Transform armL = BuildHeroArm(upper, -1, s, coat, gunmetal, gunmetalDark, accent, pinkGlow);
        Transform armR = BuildHeroArm(upper, 1, s, coat, gunmetal, gunmetalDark, accent, pinkGlow);

        // Energie-Ring in der linken Hand (Konzept: Cyan-Ring).
        Transform ring = LimbPivot(armL.gameObject, "EnergyRing", new Vector3(0, -0.62f * s, 0.10f * s));
        ring.localRotation = Quaternion.Euler(90f, 0, 0);
        const int ringSegs = 16;
        for (int i = 0; i < ringSegs; i++)
        {
            float a = i * Mathf.PI * 2f / ringSegs;
            var seg = Part(ring.gameObject, PrimitiveType.Sphere, "RingSeg",
                new Vector3(Mathf.Cos(a) * 0.20f * s, Mathf.Sin(a) * 0.20f * s, 0),
                new Vector3(0.055f * s, 0.055f * s, 0.055f * s), visorCol);
            if (cyanGlow != null) seg.GetComponent<Renderer>().material = cyanGlow;
        }

        // Neon-Axt in der rechten Hand (Janis: "Axt ein bisschen
        // geiler machen"): grosser Doppelkopf, Griffwicklung,
        // Metallplatten + Gravur-Runen, pulsierender Kern,
        // Energie-Partikel. Pink mit Cyan-Schneide wie Key-Art.
        Transform axePivot = LimbPivot(armR.gameObject, "Axe", new Vector3(0, -0.58f * s, 0.05f * s));
        axePivot.localRotation = Quaternion.Euler(18f, 0, 0);
        Part(axePivot.gameObject, PrimitiveType.Cylinder, "AxeHandle", new Vector3(0, -0.22f * s, 0), new Vector3(0.085f * s, 1.02f * s, 0.085f * s), gunmetalDark);
        // Griffwicklung: helle Ringe um den Stiel.
        for (int i = 0; i < 6; i++)
        {
            var wrap = Part(axePivot.gameObject, PrimitiveType.Cylinder, "AxeGripWrap",
                new Vector3(0, (-0.62f + i * 0.13f) * s, 0),
                new Vector3(0.105f * s, 0.055f * s, 0.105f * s),
                i % 2 == 0 ? leather : accent);
            if (i % 2 == 1 && pinkGlow != null)
                wrap.GetComponent<Renderer>().material = pinkGlow;
        }
        // Knauf + Stielspitze.
        Part(axePivot.gameObject, PrimitiveType.Sphere, "AxePommel", new Vector3(0, -0.76f * s, 0), new Vector3(0.13f * s, 0.13f * s, 0.13f * s), gunmetal);
        var pommelGlow = Part(axePivot.gameObject, PrimitiveType.Sphere, "AxePommelGlow", new Vector3(0, -0.76f * s, 0.05f * s), new Vector3(0.06f * s, 0.06f * s, 0.06f * s), visorCol);
        if (cyanGlow != null) pommelGlow.GetComponent<Renderer>().material = cyanGlow;
        var spike = Part(axePivot.gameObject, PrimitiveType.Cube, "AxeSpike", new Vector3(0, 0.88f * s, 0), new Vector3(0.09f * s, 0.30f * s, 0.09f * s), gunmetal);
        spike.transform.localRotation = Quaternion.Euler(0, 0, 45f);
        // Grosser Metallkopf mit Platten und Nieten.
        Part(axePivot.gameObject, PrimitiveType.Sphere, "AxeHead", new Vector3(0, 0.54f * s, 0), new Vector3(0.24f * s, 0.34f * s, 0.22f * s), gunmetal);
        for (int side = -1; side <= 1; side += 2)
        {
            var plate = Part(axePivot.gameObject, PrimitiveType.Cube, "AxePlate",
                new Vector3(side * 0.15f * s, 0.54f * s, 0.09f * s),
                new Vector3(0.20f * s, 0.34f * s, 0.05f * s), gunmetalDark);
            plate.transform.localRotation = Quaternion.Euler(0, 0, side * 14f);
            for (int i = 0; i < 3; i++)
                Part(axePivot.gameObject, PrimitiveType.Sphere, "AxeRivet",
                    new Vector3(side * 0.15f * s, (0.40f + i * 0.14f) * s, 0.13f * s),
                    new Vector3(0.035f * s, 0.035f * s, 0.035f * s), visorCol);
            // Gravur-Rune: kleiner Cyan-Strich auf der Platte.
            var rune = Part(axePivot.gameObject, PrimitiveType.Cube, "AxeRune",
                new Vector3(side * 0.15f * s, 0.54f * s, 0.125f * s),
                new Vector3(0.035f * s, 0.20f * s, 0.02f * s), visorCol);
            rune.transform.localRotation = Quaternion.Euler(0, 0, side * 32f);
            if (cyanGlow != null) rune.GetComponent<Renderer>().material = cyanGlow;
        }
        var axeCore = Part(axePivot.gameObject, PrimitiveType.Sphere, "AxeCore", new Vector3(0, 0.54f * s, 0.10f * s), new Vector3(0.11f * s, 0.11f * s, 0.11f * s), visorCol);
        if (cyanGlow != null) axeCore.GetComponent<Renderer>().material = cyanGlow;
        axeCore.AddComponent<AxeGlowPulse>();
        // Zwei sichelförmige Klingen (je 3 Segmente im Bogen), Pink
        // mit Cyan-Schneide – wie die Key-Art.
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 3; i++)
            {
                float t = i / 2f; // 0 oben .. 1 unten
                float bx = side * (0.27f + Mathf.Sin(t * Mathf.PI) * 0.22f) * s;
                float by = (0.86f - t * 0.66f) * s;
                var blade = Part(axePivot.gameObject, PrimitiveType.Sphere, "AxeBlade",
                    new Vector3(bx, by, 0), new Vector3(0.36f * s, 0.40f * s, 0.06f * s), accent);
                if (pinkGlow != null) blade.GetComponent<Renderer>().material = pinkGlow;
                var edge = Part(axePivot.gameObject, PrimitiveType.Sphere, "AxeEdge",
                    new Vector3(bx + side * 0.16f * s, by, 0), new Vector3(0.10f * s, 0.36f * s, 0.065f * s), visorCol);
                if (cyanGlow != null) edge.GetComponent<Renderer>().material = cyanGlow;
            }
        }

        AddAxeParticles(axePivot, s);

        // Gürtel mit Schnalle + Taschen (Konzept).
        Part(root, PrimitiveType.Cylinder, "Belt", new Vector3(0, 0.90f * s, 0), new Vector3(0.50f * s, 0.09f * s, 0.42f * s), leather);
        Part(root, PrimitiveType.Cube, "BeltBuckle", new Vector3(0, 0.90f * s, 0.22f * s), new Vector3(0.14f * s, 0.10f * s, 0.05f * s), gunmetal);
        for (int i = -1; i <= 1; i += 2)
            Part(root, PrimitiveType.Cube, "Pouch", new Vector3(i * 0.24f * s, 0.84f * s, 0.14f * s), new Vector3(0.14f * s, 0.18f * s, 0.10f * s), leather);

        // Mantel-Schöße: Rücken + zwei Seiten, vorne offen. Pivots an
        // der Hüfte, damit sie beim Laufen schwingen können.
        Transform coatBack = LimbPivot(root, "CoatBack", new Vector3(0, 0.92f * s, -0.20f * s));
        Part(coatBack.gameObject, PrimitiveType.Cube, "CoatBackPanel", new Vector3(0, -0.34f * s, -0.05f * s), new Vector3(0.52f * s, 0.72f * s, 0.07f * s), coat);
        Transform coatL = LimbPivot(root, "CoatL", new Vector3(-0.26f * s, 0.92f * s, 0.02f * s));
        var panelL = Part(coatL.gameObject, PrimitiveType.Cube, "CoatPanelL", new Vector3(-0.03f * s, -0.32f * s, 0.02f * s), new Vector3(0.20f * s, 0.68f * s, 0.06f * s), coat);
        panelL.transform.localRotation = Quaternion.Euler(0, 18f, 4f);
        Transform coatR = LimbPivot(root, "CoatR", new Vector3(0.26f * s, 0.92f * s, 0.02f * s));
        var panelR = Part(coatR.gameObject, PrimitiveType.Cube, "CoatPanelR", new Vector3(0.03f * s, -0.32f * s, 0.02f * s), new Vector3(0.20f * s, 0.68f * s, 0.06f * s), coat);
        panelR.transform.localRotation = Quaternion.Euler(0, -18f, -4f);

        // Beine: Hose, Knieschützer, Schienbeinpanzer, schwere Stiefel.
        Transform legL = BuildHeroLeg(root, -1, s, pants, gunmetal, gunmetalDark);
        Transform legR = BuildHeroLeg(root, 1, s, pants, gunmetal, gunmetalDark);

        var walk = root.AddComponent<HumanoidWalk>();
        walk.armL = armL; walk.armR = armR; walk.legL = legL; walk.legR = legR;
        walk.upper = upper; walk.coatBack = coatBack;
        walk.coatL = coatL; walk.coatR = coatR;
        walk.energyRing = ring; walk.headPivot = headPivot;
        walk.isPlayer = true;
        return root;
    }

    static Transform BuildHeroArm(Transform upper, int side, float s, Color coat, Color gunmetal, Color gunmetalDark, Color accent, Material pinkGlow)
    {
        Transform arm = LimbPivot(upper.gameObject, side < 0 ? "ArmL" : "ArmR", new Vector3(side * 0.36f * s, 0.44f * s, 0));
        // Oberarm: Mantel-Ärmel.
        LimbSegment(arm, new Vector3(side * 0.03f * s, -0.16f * s, 0), new Vector3(0.20f * s, 0.24f * s, 0.20f * s), coat);
        // Ellbogen.
        Part(arm.gameObject, PrimitiveType.Sphere, "Elbow", new Vector3(side * 0.05f * s, -0.34f * s, 0), new Vector3(0.16f * s, 0.16f * s, 0.16f * s), gunmetalDark);
        // Unterarm: Panzer-Handschuh (dicker, Gunmetal) + Pink-Streifen.
        LimbSegment(arm, new Vector3(side * 0.06f * s, -0.48f * s, 0.01f * s), new Vector3(0.22f * s, 0.22f * s, 0.22f * s), gunmetal);
        var stripe = Part(arm.gameObject, PrimitiveType.Sphere, "GauntletStripe", new Vector3(side * 0.06f * s, -0.44f * s, 0.11f * s), new Vector3(0.05f * s, 0.12f * s, 0.04f * s), accent);
        if (pinkGlow != null) stripe.GetComponent<Renderer>().material = pinkGlow;
        // Hand (Handschuh).
        Part(arm.gameObject, PrimitiveType.Sphere, "Hand", new Vector3(side * 0.06f * s, -0.62f * s, 0.02f * s), new Vector3(0.15f * s, 0.17f * s, 0.15f * s), gunmetalDark);
        return arm;
    }

    static Transform BuildHeroLeg(GameObject root, int side, float s, Color pants, Color gunmetal, Color gunmetalDark)
    {
        Transform leg = LimbPivot(root, side < 0 ? "LegL" : "LegR", new Vector3(side * 0.16f * s, 0.86f * s, 0));
        // Oberschenkel (Hose mit Riemen-Andeutung).
        LimbSegment(leg, new Vector3(0, -0.20f * s, 0), new Vector3(0.24f * s, 0.26f * s, 0.24f * s), pants);
        Part(leg.gameObject, PrimitiveType.Cylinder, "ThighStrap", new Vector3(0, -0.28f * s, 0), new Vector3(0.26f * s, 0.05f * s, 0.26f * s), gunmetalDark);
        // Knieschützer.
        Part(leg.gameObject, PrimitiveType.Sphere, "KneePad", new Vector3(0, -0.44f * s, 0.08f * s), new Vector3(0.20f * s, 0.20f * s, 0.16f * s), gunmetal);
        // Schienbeinpanzer vorne + Wade hinten.
        LimbSegment(leg, new Vector3(0, -0.62f * s, -0.02f * s), new Vector3(0.20f * s, 0.24f * s, 0.20f * s), pants);
        Part(leg.gameObject, PrimitiveType.Sphere, "ShinGuard", new Vector3(0, -0.62f * s, 0.08f * s), new Vector3(0.19f * s, 0.34f * s, 0.12f * s), gunmetal);
        // Schwerer Stiefel.
        Part(leg.gameObject, PrimitiveType.Cube, "Boot", new Vector3(0, -0.80f * s, 0.05f * s), new Vector3(0.20f * s, 0.14f * s, 0.38f * s), gunmetalDark);
        Part(leg.gameObject, PrimitiveType.Sphere, "BootToe", new Vector3(0, -0.82f * s, 0.22f * s), new Vector3(0.20f * s, 0.12f * s, 0.16f * s), gunmetal);
        return leg;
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

    static void AddAxeParticles(Transform axePivot, float s)
    {
        try
        {
            var go = new GameObject("AxeParticles");
            go.transform.SetParent(axePivot, false);
            go.transform.localPosition = new Vector3(0, 0.54f * s, 0);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 0.85f;
            main.startSpeed = 0.32f;
            main.startSize = 0.045f * s;
            main.maxParticles = 26;
            main.startColor = new Color(0.25f, 0.9f, 1f, 0.85f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = ps.emission;
            emission.rateOverTime = 14f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.34f * s;
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            Material mat = ShotFX.GlowMaterial(new Color(0.25f, 0.9f, 1f), 1.8f, 0.8f);
            if (mat != null) renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
        }
        catch { }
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

// Energie-Partikel am Axtkopf: wenige, langsame Cyan/Pink-
// Funken, kein Licht, mobile-ok. Nur Deko.
public class AxeGlowPulse : MonoBehaviour
{
    Vector3 baseScale;
    void Awake() { baseScale = transform.localScale; }
    void Update()
    {
        float p = 1f + Mathf.Sin(Time.time * 5.2f) * 0.22f;
        transform.localScale = baseScale * p;
    }
}

// Prozedurale Animation: Lauf-Schwung mit Gegenarm, Körper-Wippen und
// Vorwärts-Neigung, Mantel-Schwingen, Idle-Atmung, Energie-Ring-
// Rotation und ein richtiger Angriffs-Bogen (Ausholen + Zuschlagen
// mit Oberkörper-Drehung) statt der alten gehaltenen Pose.
// Janis, 26.12.: Figur soll sich lebendig bewegen, nicht steif.
public class HumanoidWalk : MonoBehaviour
{
    public Transform armL, armR, legL, legR, armL2, armR2;
    // Nur beim Helden gesetzt (null bei Gegnern):
    public Transform upper, coatBack, coatL, coatR, energyRing, headPivot;
    public bool isPlayer;

    private Vector3 lastPos;
    private float phase;
    private float attackT = 1f; // 1 = kein Angriff läuft
    private float smoothMove;

    void Start() { lastPos = transform.position; }

    void Update()
    {
        float rawSpeed = (transform.position - lastPos).magnitude / Mathf.Max(Time.deltaTime, 0.001f);
        lastPos = transform.position;
        // Animationen (20:10): Tempo deckeln (Dash/Teleport-
        // Spitzen liessen die Beine kurz rasen) und Phase an die
        // geglättete Bewegung koppeln – Schritte passen zur
        // echten Geschwindigkeit, kein Bein-Rutschen im Anlauf.
        float speed = Mathf.Min(rawSpeed, 9f);
        float move = Mathf.Clamp01(speed / 6f);
        smoothMove = Mathf.Lerp(smoothMove, move, Time.deltaTime * 8f);
        phase += Time.deltaTime * (1.2f + smoothMove * 9.5f);
        float swing = Mathf.Sin(phase) * (0.72f * smoothMove + 0.03f);
        float swayZ = Mathf.Cos(phase) * 0.18f * smoothMove;
        float breathe = Mathf.Sin(Time.time * 1.6f) * 0.5f + 0.5f;

        if (legL) legL.localRotation = Quaternion.Euler(swing * 52f, 0, swayZ * 20f);
        if (legR) legR.localRotation = Quaternion.Euler(-swing * 52f, 0, -swayZ * 20f);
        // Linker Arm schwingt weniger (hält den Energie-Ring ruhig).
        if (armL) armL.localRotation = Quaternion.Euler(-swing * (isPlayer ? 34f : 57f) - breathe * 2f, 0, swayZ * 30f + 6f);
        if (armL2) armL2.localRotation = Quaternion.Euler(-swing * 57f, 0, 0.12f);
        if (armR2) armR2.localRotation = Quaternion.Euler(swing * 57f, 0, -0.12f);

        // Angriffs-Bogen: Klick startet 0,38 s Schwung (Ausholen
        // nach hinten oben, dann Zuschlagen nach vorne unten).
        if (isPlayer && Input.GetMouseButtonDown(0)) attackT = 0f;
        float attackArm = 0f, attackTwist = 0f;
        if (attackT < 1f)
        {
            attackT = Mathf.Min(1f, attackT + Time.deltaTime / 0.38f);
            float t = attackT;
            // Kurve: erst +55° ausholen, dann auf -105° durchziehen.
            attackArm = t < 0.3f
                ? Mathf.Lerp(0f, 55f, t / 0.3f)
                : Mathf.Lerp(55f, -105f, Mathf.SmoothStep(0f, 1f, (t - 0.3f) / 0.7f));
            if (t > 0.85f) attackArm = Mathf.Lerp(-105f, 0f, (t - 0.85f) / 0.15f);
            attackTwist = Mathf.Sin(t * Mathf.PI) * -28f;
        }
        if (armR)
            armR.localRotation = Quaternion.Euler(swing * 57f + attackArm, 0, -swayZ * 30f - 6f);

        // Oberkörper: Wippen beim Laufen, Neigung nach vorne,
        // Atmung im Idle, Drehung beim Angriff.
        if (upper)
        {
            if (upperBaseY < 0f) upperBaseY = upper.localPosition.y;
            float bob = Mathf.Abs(Mathf.Cos(phase)) * 0.05f * smoothMove;
            upper.localPosition = new Vector3(0, upperBaseY + bob + breathe * 0.008f, 0);
            upper.localRotation = Quaternion.Euler(
                smoothMove * 7f + breathe * 1.2f,
                attackTwist + Mathf.Sin(phase) * 4f * smoothMove,
                swayZ * 14f);
        }

        // Mantel schwingt gegen die Laufrichtung + leichtes Flattern.
        float coatSwing = -swing * 26f - smoothMove * 10f + Mathf.Sin(Time.time * 2.3f) * 2f;
        if (coatBack) coatBack.localRotation = Quaternion.Euler(coatSwing, 0, swayZ * 18f);
        if (coatL) coatL.localRotation = Quaternion.Euler(coatSwing * 0.8f, 0, 5f + swayZ * 22f);
        if (coatR) coatR.localRotation = Quaternion.Euler(-coatSwing * 0.8f, 0, -5f - swayZ * 22f);

        // Energie-Ring rotiert und pulsiert.
        if (energyRing)
        {
            energyRing.Rotate(0, 0, Time.deltaTime * 140f, Space.Self);
            float pulse = 1f + Mathf.Sin(Time.time * 4f) * 0.07f;
            energyRing.localScale = new Vector3(pulse, pulse, pulse);
        }
        // Kopf bleibt ruhig, leichtes Nicken im Takt.
        if (headPivot)
            headPivot.localRotation = Quaternion.Euler(Mathf.Cos(phase * 2f) * 2.5f * smoothMove - breathe * 1.5f, 0, 0);
    }

    private float upperBaseY = -1f;
}
