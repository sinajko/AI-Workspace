using UnityEngine;

// Billboard sprite: a camera-facing sprite showing a real texture (monster
// sprite with transparency), so enemies show Janis's real monster art
// instead of only primitives. Uses a SpriteRenderer, not a runtime-built
// URP Unlit material: the Unlit material stayed black/invisible in Play
// (transparent surface keyword never took effect), while a SpriteRenderer
// draws its texture with transparency out of the box. The sprite stays
// upright and always faces the camera, like classic Doom/Diablo sprites.
public class BillboardSprite : MonoBehaviour
{
    public float height = 2f;
    string textureName;
    bool built;
    float baseY;
    float bobPhase;
    Vector3 lastPos;
    float lean;

    public static void Add(GameObject root, string texName, float spriteHeight, float yOffset)
    {
        var go = new GameObject("SpriteBillboard");
        go.transform.SetParent(root.transform, false);
        go.transform.localPosition = new Vector3(0, yOffset, 0);
        var b = go.AddComponent<BillboardSprite>();
        b.textureName = texName;
        b.height = spriteHeight;
        b.baseY = yOffset;
        b.bobPhase = Random.Range(0f, 6.28f);
        b.lastPos = root.transform.position;
        b.BuildSprite();
    }

    void BuildSprite()
    {
        var tex = Resources.Load<Texture2D>("DungeonCity/" + textureName);
        if (tex == null)
        {
            Debug.LogWarning("Dungeon City: Sprite nicht gefunden: DungeonCity/" + textureName);
            return;
        }
        // pixelsPerUnit = texture height / wanted world height, so the
        // sprite is exactly `height` metres tall, whatever the PNG size.
        float ppu = tex.height / height;
        var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height),
            new Vector2(0.5f, 0.5f), ppu);
        var sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 10;
        built = true;
    }

    void LateUpdate()
    {
        if (!built || Camera.main == null) return;
        Vector3 toCam = Camera.main.transform.position - transform.position;
        toCam.y = 0f;
        if (toCam.sqrMagnitude < 0.001f) return;
        // Face the camera, plus a gentle bob and a lean into the movement
        // direction, so the sprite does not just slide stiffly across the
        // floor like a cardboard cutout.
        Vector3 rootPos = transform.parent != null ? transform.parent.position : transform.position;
        float speed = (rootPos - lastPos).magnitude / Mathf.Max(Time.deltaTime, 0.001f);
        lastPos = rootPos;
        lean = Mathf.Lerp(lean, Mathf.Clamp(speed * 1.5f, 0f, 10f), Time.deltaTime * 6f);
        float bob = Mathf.Sin(Time.time * 2.2f + bobPhase) * 0.06f;
        transform.localPosition = new Vector3(0, baseY + bob, 0);
        transform.rotation = Quaternion.LookRotation(toCam.normalized, Vector3.up)
            * Quaternion.Euler(lean, 0f, 0f);
    }
}
