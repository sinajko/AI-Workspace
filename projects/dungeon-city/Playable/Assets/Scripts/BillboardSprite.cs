using UnityEngine;

// Billboard sprite: a camera-facing quad showing a real texture (monster
// sprite with transparency), so enemies show Janis's real monster art
// instead of only primitives. The quad stays upright and always faces
// the camera, like classic Doom/Diablo sprites.
public class BillboardSprite : MonoBehaviour
{
    public float height = 2f;
    string textureName;
    bool built;

    public static void Add(GameObject root, string texName, float spriteHeight, float yOffset)
    {
        var go = new GameObject("SpriteBillboard");
        go.transform.SetParent(root.transform, false);
        go.transform.localPosition = new Vector3(0, yOffset, 0);
        var b = go.AddComponent<BillboardSprite>();
        b.textureName = texName;
        b.height = spriteHeight;
        b.BuildQuad();
    }

    void BuildQuad()
    {
        var tex = Resources.Load<Texture2D>("DungeonCity/" + textureName);
        if (tex == null)
        {
            Debug.LogWarning("Dungeon City: Sprite nicht gefunden: DungeonCity/" + textureName);
            return;
        }
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "SpriteQuad";
        Object.Destroy(quad.GetComponent<Collider>());
        quad.transform.SetParent(transform, false);
        quad.transform.localPosition = Vector3.zero;
        float aspect = (float)tex.width / tex.height;
        quad.transform.localScale = new Vector3(height * aspect, height, 1f);
        quad.GetComponent<Renderer>().material = TransparentMaterial(tex);
        built = true;
    }

    static Material TransparentMaterial(Texture2D tex)
    {
        var shader = Shader.Find("Universal Render Pipeline/Unlit")
            ?? Shader.Find("Unlit/Transparent")
            ?? Shader.Find("Unlit/Color");
        var m = new Material(shader);
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
        if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
        // Transparent: alpha blend, no depth write, draw after opaque.
        // URP only renders the transparent variant when the keyword and
        // the RenderType tag are set too - without them the quad stays
        // black/invisible and only the shadow disc shows.
        if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.DisableKeyword("_SURFACE_TYPE_OPAQUE");
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.renderQueue = 3000;
        return m;
    }

    void LateUpdate()
    {
        if (!built || Camera.main == null) return;
        Vector3 toCam = Camera.main.transform.position - transform.position;
        toCam.y = 0f;
        if (toCam.sqrMagnitude < 0.001f) return;
        transform.rotation = Quaternion.LookRotation(toCam.normalized, Vector3.up);
    }
}
