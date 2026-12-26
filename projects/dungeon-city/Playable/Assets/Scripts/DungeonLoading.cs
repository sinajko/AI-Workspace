using UnityEngine;

// Ladebildschirm (Janis, 26.12. 23:57: "wenn ich auf play game
// druecke dauert es ja ein bischen.. da muessen wir eine
// ladesequens einbauen. oder ladebalken :)").
//
// Zeigt Titelbild, DUNGEON CITY Schriftzug, Ladebalken mit
// Prozent und Status-Text. Der Levelbau laeuft als Coroutine in
// Schritten (BootstrapFull + FloorController), jeder Schritt
// meldet hier echten Fortschritt und gibt einen Frame ab, damit
// der Balken malt statt das Spiel einzufrieren.
public class DungeonLoading : MonoBehaviour
{
    static DungeonLoading instance;

    Texture2D art;
    GUIStyle titleStyle;
    GUIStyle statusStyle;
    GUIStyle percentStyle;
    GUIStyle hintStyle;
    bool stylesReady;
    float targetProgress;
    float shownProgress;
    string status = "Lade ...";

    public static void Show()
    {
        if (instance == null)
        {
            var go = new GameObject("DungeonLoading");
            instance = go.AddComponent<DungeonLoading>();
        }
        instance.targetProgress = 0f;
        instance.shownProgress = 0f;
        instance.status = "Lade ...";
        instance.gameObject.SetActive(true);
    }

    public static void Set(float progress, string text)
    {
        if (instance == null) Show();
        // Balken laeuft nie rueckwaerts.
        instance.targetProgress = Mathf.Max(instance.targetProgress,
            Mathf.Clamp01(progress));
        if (!string.IsNullOrEmpty(text)) instance.status = text;
    }

    public static void Hide()
    {
        if (instance != null) instance.gameObject.SetActive(false);
    }

    void Start()
    {
        art = Resources.Load<Texture2D>("DungeonCity/title_art");
    }

    void Update()
    {
        // Weich zum echten Fortschritt laufen, aber nie voraus:
        // was der Balken zeigt, ist schon gebaut.
        shownProgress = Mathf.MoveTowards(shownProgress, targetProgress,
            Time.unscaledDeltaTime * 0.6f);
    }

    void EnsureStyles()
    {
        if (stylesReady) return;
        stylesReady = true;
        titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 64,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        titleStyle.normal.textColor = new Color(1f, 0.25f, 0.55f);
        statusStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 22,
            alignment = TextAnchor.MiddleCenter
        };
        statusStyle.normal.textColor = new Color(0.85f, 0.92f, 1f);
        percentStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 26,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        percentStyle.normal.textColor = Color.white;
        hintStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 17,
            alignment = TextAnchor.MiddleCenter
        };
        hintStyle.normal.textColor = new Color(0.7f, 0.78f, 0.88f);
    }

    void OnGUI()
    {
        GUI.depth = -100; // ueber Titel/HUD zeichnen
        EnsureStyles();
        if (art != null)
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height),
                art, ScaleMode.ScaleAndCrop);
        else
            GUI.Box(new Rect(0, 0, Screen.width, Screen.height), "");
        GUI.color = new Color(0f, 0f, 0f, 0.55f);
        GUI.DrawTexture(new Rect(0, Screen.height * 0.5f,
            Screen.width, Screen.height * 0.5f), Texture2D.whiteTexture);
        GUI.color = Color.white;

        float cx = Screen.width * 0.5f;
        float pulse = 0.75f + Mathf.Sin(Time.unscaledTime * 2.4f) * 0.25f;
        GUI.color = new Color(0.15f, 0.85f, 1f, 0.55f * pulse);
        GUI.Label(new Rect(cx - 403, Screen.height * 0.56f - 37, 800, 80),
            "DUNGEON CITY", titleStyle);
        GUI.Label(new Rect(cx - 397, Screen.height * 0.56f - 43, 800, 80),
            "DUNGEON CITY", titleStyle);
        GUI.color = Color.white;
        GUI.Label(new Rect(cx - 400, Screen.height * 0.56f - 40, 800, 80),
            "DUNGEON CITY", titleStyle);

        // Ladebalken: Rahmen, dunkle Spur, Neon-Fuellung.
        float barW = Mathf.Min(640f, Screen.width * 0.8f);
        float barH = 26f;
        float barX = cx - barW * 0.5f;
        float barY = Screen.height * 0.56f + 70f;
        GUI.color = new Color(0.1f, 0.12f, 0.16f, 0.95f);
        GUI.DrawTexture(new Rect(barX - 3, barY - 3, barW + 6, barH + 6),
            Texture2D.whiteTexture);
        GUI.color = new Color(0.04f, 0.05f, 0.07f, 1f);
        GUI.DrawTexture(new Rect(barX, barY, barW, barH),
            Texture2D.whiteTexture);
        GUI.color = new Color(0.1f, 0.75f, 0.85f, 1f);
        GUI.DrawTexture(new Rect(barX, barY, barW * shownProgress, barH),
            Texture2D.whiteTexture);
        GUI.color = new Color(1f, 0.25f, 0.55f, 0.9f);
        GUI.DrawTexture(new Rect(barX, barY + barH - 4f,
            barW * shownProgress, 4f), Texture2D.whiteTexture);
        GUI.color = Color.white;

        GUI.Label(new Rect(cx - 400, barY + barH + 14f, 800, 34),
            Mathf.RoundToInt(shownProgress * 100f) + " %", percentStyle);
        GUI.Label(new Rect(cx - 400, barY + barH + 52f, 800, 30),
            status, statusStyle);
        GUI.Label(new Rect(cx - 400, barY + barH + 96f, 800, 26),
            "WASD laufen  •  Maus zielen  •  Klick angreifen  •  V Ego-Perspektive",
            hintStyle);
    }
}
