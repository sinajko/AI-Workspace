using UnityEngine;

// Prozedurale Gegner-Häute: echte Texturen, im Code erzeugt – keine
// Bilder auf Körper geklebt. Janis' eigene Bilder (chameleon.jpg,
// ghoul.jpg, kraken.jpg) sind Concept-Art-Porträts; auf die 3D-Körper
// geklebt sahen sie "komisch" aus (25.12.). Stattdessen bekommt jeder
// Gegnertyp eine eigene generierte Haut als Material auf den 3D-Körper:
// Chamäleon = grüne Schuppen, Ghul = fleckige verrottete Haut,
// Brute = dunkle Rüstungsplatten, Krake/Boss = glänzende violette Haut
// mit Saugnapf-Punkten (Boss bleibt lila per Concept Art).
// Muster wie ReturnalBiome.WaterTexture: einmal erzeugt, dann
// wiederverwendet. Schlägt etwas fehl, kommt null zurück und der
// Aufrufer behält die bisherige flache Farbe – kein Fehler, kein
// Log-Spam. URP-tauglich, keine neuen Assets, keine Abhängigkeiten.
public static class EnemySkinTextures
{
    const int Size = 128;

    static Material chameleonMat;
    static Material ghoulMat;
    static Material krakenMat;
    static readonly Material[] bruteMats = new Material[3];

    // Die drei Brute-Farbvarianten aus WavesFloors.SpawnEnemy – die
    // Haut bleibt dieselbe (Stahlplatten), nur die Tönung wechselt.
    static readonly Color[] BruteBodies =
    {
        new Color(0.13f, 0.13f, 0.16f),
        new Color(0.20f, 0.10f, 0.30f),
        new Color(0.25f, 0.12f, 0.08f)
    };

    public static Material GetChameleon()
    {
        if (chameleonMat == null)
            chameleonMat = MakeSkin(101, PaintScales,
                Color.white, 0.35f, 0.05f);
        return chameleonMat;
    }

    public static Material GetGhoul()
    {
        if (ghoulMat == null)
            ghoulMat = MakeSkin(202, PaintRot,
                Color.white, 0.25f, 0.05f);
        return ghoulMat;
    }

    public static Material GetBrute(int variant)
    {
        int v = Mathf.Clamp(variant, 0, 2);
        if (bruteMats[v] == null)
        {
            // Tönung nur leicht (0,3): Die Farbe multipliziert die
            // Textur – volle Body-Farbe würde die Platten schwarz
            // machen. Die drei Varianten bleiben trotzdem erkennbar.
            Color tint = Color.Lerp(Color.white, BruteBodies[v], 0.3f);
            bruteMats[v] = MakeSkin(303 + v, PaintPlates, tint, 0.5f, 0.65f);
        }
        return bruteMats[v];
    }

    public static Material GetKraken()
    {
        if (krakenMat == null)
            krakenMat = MakeSkin(404, PaintSuckers,
                Color.white, 0.85f, 0.05f);
        return krakenMat;
    }

    static Material MakeSkin(int seed, System.Action<Color[], int, System.Random> paint,
        Color tint, float smoothness, float metallic)
    {
        try
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            var pixels = new Color[Size * Size];
            paint(pixels, Size, new System.Random(seed));
            tex.SetPixels(pixels);
            tex.Apply();

            Shader shader = DungeonCityVisuals.FindLitShader();
            if (shader == null) return null;
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            return mat;
        }
        catch (System.Exception e)
        {
            // Einmal warnen, dann still null – der Gegner behält seine
            // flache Farbe, das Spiel läuft weiter.
            Debug.LogWarning("Dungeon City: Gegner-Haut konnte nicht erzeugt werden: " + e.Message);
            return null;
        }
    }

    // Chamäleon: grüne Schuppen – versetzte Reihen überlappender
    // Schuppen mit dunklem Rand und heller Mitte, dazu Sprenkel.
    static void PaintScales(Color[] px, int s, System.Random rng)
    {
        Color dark = new Color(0.04f, 0.16f, 0.07f);
        Color mid = new Color(0.10f, 0.38f, 0.16f);
        Color light = new Color(0.25f, 0.75f, 0.35f);
        const int cols = 8, rows = 8;
        // Helligkeit pro Schuppe, damit keine Schuppe wie die andere ist.
        float[,] shade = new float[cols, rows];
        for (int x = 0; x < cols; x++)
            for (int y = 0; y < rows; y++)
                shade[x, y] = 0.85f + (float)rng.NextDouble() * 0.3f;
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float u = x / (float)(s - 1);
                float v = y / (float)(s - 1);
                int cx = Mathf.FloorToInt(u * cols);
                int cy = Mathf.FloorToInt(v * rows);
                float off = (cy % 2 == 0) ? 0f : 0.5f;
                float fx = u * cols - cx;
                float fy = v * rows - cy;
                // Schuppenmitte in der Zellmitte (fx = 0,5); versetzte
                // Reihen um eine halbe Zelle, mit Wrap an den Rändern.
                float lx = (fx - off) * 2f - 1f;
                float ly = fy * 2f - 1f;
                if (lx > 1f) lx -= 2f; else if (lx < -1f) lx += 2f;
                float r = Mathf.Sqrt(lx * lx + ly * ly);
                float sh = shade[Mathf.Clamp(cx, 0, cols - 1), Mathf.Clamp(cy, 0, rows - 1)];
                Color c;
                if (r < 0.45f)
                    c = Color.Lerp(light, mid, r / 0.45f) * sh;
                else if (r < 0.62f)
                    c = Color.Lerp(mid, dark, (r - 0.45f) / 0.17f) * sh;
                else
                    c = dark;
                // Sprenkel: einzelne helle Punkte zwischen den Schuppen.
                if (rng.NextDouble() < 0.02f) c = light;
                px[y * s + x] = c;
            }
        }
    }

    // Ghul: blass graugrüne, fleckige, verrottete Haut – dunkle
    // Flecken mit weichem Rand, braune Stellen, Sprenkel, Risse.
    static void PaintRot(Color[] px, int s, System.Random rng)
    {
        Color baseCol = new Color(0.45f, 0.50f, 0.42f);
        Color rotDark = new Color(0.16f, 0.20f, 0.14f);
        Color rotBrown = new Color(0.30f, 0.24f, 0.14f);
        // Flecken: Zentrum + Radius + Farbe, vorher würfeln.
        const int blobs = 45;
        float[] bx = new float[blobs], by = new float[blobs], br = new float[blobs];
        Color[] bc = new Color[blobs];
        for (int i = 0; i < blobs; i++)
        {
            bx[i] = (float)rng.NextDouble();
            by[i] = (float)rng.NextDouble();
            br[i] = 0.03f + (float)rng.NextDouble() * 0.09f;
            bc[i] = rng.NextDouble() < 0.6f ? rotDark : rotBrown;
        }
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float u = x / (float)(s - 1);
                float v = y / (float)(s - 1);
                Color c = baseCol;
                // Leichte grossflächige Variation, damit die Haut
                // nicht wie ein flaches Grau aussieht.
                float mott = 0.92f + 0.16f * Mathf.Sin(u * 21f + v * 13f) * Mathf.Sin(v * 17f - u * 9f);
                c *= mott;
                for (int i = 0; i < blobs; i++)
                {
                    float dx = Mathf.Abs(u - bx[i]); dx = Mathf.Min(dx, 1f - dx);
                    float dy = Mathf.Abs(v - by[i]); dy = Mathf.Min(dy, 1f - dy);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d < br[i])
                    {
                        float f = 1f - d / br[i];
                        c = Color.Lerp(c, bc[i], f * f * 0.8f);
                    }
                }
                if (rng.NextDouble() < 0.03f) c *= 0.6f;
                px[y * s + x] = c;
            }
        }
        // Risse: ein paar kurze dunkle Linien quer über die Haut.
        for (int i = 0; i < 8; i++)
        {
            float x = (float)rng.NextDouble() * s;
            float y = (float)rng.NextDouble() * s;
            float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
            for (int k = 0; k < 14; k++)
            {
                int px2 = Mathf.RoundToInt(x + Mathf.Cos(ang) * k);
                int py2 = Mathf.RoundToInt(y + Mathf.Sin(ang) * k);
                px2 = (px2 % s + s) % s; py2 = (py2 % s + s) % s;
                px[py2 * s + px2] = rotDark;
            }
        }
    }

    // Brute: dunkle Rüstungsplatten – Plattenraster mit dunklen
    // Nähten, Nieten an den Ecken, Kratzer, leichte Helligkeit
    // pro Platte. Metallisch, mittlerer Glanz.
    static void PaintPlates(Color[] px, int s, System.Random rng)
    {
        Color steel = new Color(0.16f, 0.16f, 0.18f);
        Color seam = new Color(0.04f, 0.04f, 0.05f);
        Color rivet = new Color(0.55f, 0.55f, 0.6f);
        const int cells = 6;
        float[,] shade = new float[cells, cells];
        for (int x = 0; x < cells; x++)
            for (int y = 0; y < cells; y++)
                shade[x, y] = 0.85f + (float)rng.NextDouble() * 0.3f;
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float u = x / (float)(s - 1);
                float v = y / (float)(s - 1);
                float cu = u * cells, cv = v * cells;
                int cx = Mathf.FloorToInt(cu), cy = Mathf.FloorToInt(cv);
                float fx = cu - cx, fy = cv - cy;
                float sh = shade[Mathf.Clamp(cx, 0, cells - 1), Mathf.Clamp(cy, 0, cells - 1)];
                Color c = steel * sh;
                // Naht an den Plattenrändern.
                if (fx < 0.07f || fx > 0.93f || fy < 0.07f || fy > 0.93f) c = seam;
                // Niete an den Plattenecken.
                float dx = Mathf.Min(fx, 1f - fx), dy = Mathf.Min(fy, 1f - fy);
                if (dx < 0.09f && dy < 0.09f) c = rivet;
                px[y * s + x] = c;
            }
        }
        // Kratzer: helle, kurze Linien quer über die Platten.
        for (int i = 0; i < 12; i++)
        {
            float x = (float)rng.NextDouble() * s;
            float y = (float)rng.NextDouble() * s;
            float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
            for (int k = 0; k < 10; k++)
            {
                int px2 = Mathf.RoundToInt(x + Mathf.Cos(ang) * k);
                int py2 = Mathf.RoundToInt(y + Mathf.Sin(ang) * k);
                px2 = (px2 % s + s) % s; py2 = (py2 % s + s) % s;
                px[py2 * s + px2] *= 1.6f;
            }
        }
    }

    // Krake/Boss: dunkelviolette, glänzende Haut mit Saugnapf-Punkten
    // (helle Punkte mit dunklem Ring, versetzte Reihen) und weicher
    // Fleckung. Glatt und glänzend, fast kein Metall.
    static void PaintSuckers(Color[] px, int s, System.Random rng)
    {
        Color deep = new Color(0.20f, 0.06f, 0.35f);
        Color mottle = new Color(0.38f, 0.14f, 0.58f);
        Color sucker = new Color(0.75f, 0.60f, 0.90f);
        Color ring = new Color(0.10f, 0.03f, 0.18f);
        const int cols = 10, rows = 10;
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float u = x / (float)(s - 1);
                float v = y / (float)(s - 1);
                // Weiche Fleckung über die ganze Haut.
                float m = 0.5f + 0.5f * Mathf.Sin(u * 18f + v * 11f) * Mathf.Sin(v * 15f - u * 7f);
                Color c = Color.Lerp(deep, mottle, m * 0.6f);
                // Saugnapf-Raster (versetzte Reihen).
                int cx = Mathf.FloorToInt(u * cols);
                int cy = Mathf.FloorToInt(v * rows);
                float off = (cy % 2 == 0) ? 0f : 0.5f;
                float fx = u * cols - cx;
                float fy = v * rows - cy;
                float lx = (fx - off) * 2f - 1f;
                float ly = fy * 2f - 1f;
                if (lx > 1f) lx -= 2f; else if (lx < -1f) lx += 2f;
                float r = Mathf.Sqrt(lx * lx + ly * ly);
                if (r < 0.22f) c = sucker;
                else if (r < 0.34f) c = ring;
                px[y * s + x] = c;
            }
        }
    }
}
