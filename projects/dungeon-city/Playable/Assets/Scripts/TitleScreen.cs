using UnityEngine;

// Start screen: Janis's Dungeon City key art (DUNGEON City 1.png) full
// screen, DUNGEON CITY title and a big START GAME button. The world is
// only built after Start is pressed (BootstrapFull.BuildWorld), so the
// title shows on an empty dark scene with the music already playing.
public class TitleScreen : MonoBehaviour
{
    public System.Action OnStart;
    Texture2D art;
    GUIStyle titleStyle;
    GUIStyle buttonStyle;
    GUIStyle hintStyle;
    bool stylesReady;
    bool started;

    void Start()
    {
        art = Resources.Load<Texture2D>("DungeonCity/title_art");
    }

    void EnsureStyles()
    {
        if (stylesReady) return;
        stylesReady = true;
        titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontSize = 64;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.normal.textColor = new Color(1f, 0.25f, 0.55f);
        titleStyle.alignment = TextAnchor.MiddleCenter;
        buttonStyle = new GUIStyle(GUI.skin.button);
        buttonStyle.fontSize = 30;
        buttonStyle.fontStyle = FontStyle.Bold;
        buttonStyle.normal.textColor = Color.white;
        hintStyle = new GUIStyle(GUI.skin.label);
        hintStyle.fontSize = 18;
        hintStyle.normal.textColor = new Color(0.8f, 0.85f, 0.9f);
        hintStyle.alignment = TextAnchor.MiddleCenter;
    }

    void OnGUI()
    {
        if (started) return;
        EnsureStyles();
        // Key art covers the whole screen (cropped, not stretched).
        if (art != null)
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), art, ScaleMode.ScaleAndCrop);
        else
            GUI.Box(new Rect(0, 0, Screen.width, Screen.height), "");
        // Darken the bottom half so the button reads on any art.
        GUI.color = new Color(0f, 0f, 0f, 0.45f);
        GUI.DrawTexture(new Rect(0, Screen.height * 0.55f, Screen.width, Screen.height * 0.45f), Texture2D.whiteTexture);
        GUI.color = Color.white;
        float cx = Screen.width * 0.5f;
        // Neon-Glow-Titel: Schatten-Schichten + Puls (Polish).
        float pulse = 0.75f + Mathf.Sin(Time.time * 2.4f) * 0.25f;
        GUI.color = new Color(0.15f, 0.85f, 1f, 0.55f * pulse);
        GUI.Label(new Rect(cx - 403, Screen.height * 0.6f - 37, 800, 80), "DUNGEON CITY", titleStyle);
        GUI.Label(new Rect(cx - 397, Screen.height * 0.6f - 43, 800, 80), "DUNGEON CITY", titleStyle);
        GUI.color = Color.white;
        GUI.Label(new Rect(cx - 400, Screen.height * 0.6f - 40, 800, 80), "DUNGEON CITY", titleStyle);
        GUI.Label(new Rect(cx - 400, Screen.height * 0.6f + 34, 800, 26),
            "ALPHA 0.002  •  EIN SPIEL VON SINAJKO", hintStyle);
        if (GUI.Button(new Rect(cx - 160, Screen.height * 0.6f + 60, 320, 70), "START GAME", buttonStyle))
        {
            started = true;
            DungeonAudio.PlayClick();
            // Ladebalken sofort zeigen, Levelbau laeuft danach
            // in Schritten (Janis, 26.12. 23:57).
            DungeonLoading.Show();
            DungeonLoading.Set(0.02f, "Dungeon City erwacht ...");
            OnStart?.Invoke();
        }
        GUI.Label(new Rect(cx - 400, Screen.height * 0.6f + 150, 800, 30),
            "WASD laufen  •  Maus zielen  •  Klick angreifen  •  2 Waffe wechseln  •  Leertaste springen  •  E looten  •  V Ego-Perspektive", hintStyle);
    }
}
