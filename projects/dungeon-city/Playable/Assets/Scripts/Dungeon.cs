using UnityEngine;
using System.Collections.Generic;

public enum FloorTheme { Fire, Ice, Jungle, Tech, Boss }
public enum LayoutMode { Open, Corridors, Maze }

public static class SeedRNG
{
    static System.Random _rng = new System.Random(12345);
    public static void SetSeed(int seed){ _rng = new System.Random(seed); }
    public static int RangeInt(int min, int max){ return _rng.Next(min, max); }
    public static float Value(){ return (float)_rng.NextDouble(); }
    public static bool Chance(float p){ return Value() < Mathf.Clamp01(p); }
    public static Vector2 InsideUnitCircle(float radius=1f){ float a=Value()*Mathf.PI*2f; float r=Mathf.Sqrt(Value())*radius; return new Vector2(Mathf.Cos(a)*r, Mathf.Sin(a)*r); }
}

[System.Serializable]
public class ThemeProfile
{
    public FloorTheme theme; public Color fogColor; public float fogDensity; public Color ambient; public Color groundColor; public Material groundMat; public Material groundMatDark; public Material groundMatBlood; public Material groundMatStone;
    public static ThemeProfile Make(FloorTheme t){
        var p=new ThemeProfile(); p.theme=t;
        switch(t){
            case FloorTheme.Fire: p.fogColor=new Color(0.08f,0.02f,0.01f); p.fogDensity=0.04f; p.ambient=new Color(0.2f,0.06f,0.03f); p.groundColor=new Color(0.18f,0.05f,0.03f); break;
            case FloorTheme.Ice: p.fogColor=new Color(0.02f,0.05f,0.08f); p.fogDensity=0.03f; p.ambient=new Color(0.05f,0.08f,0.12f); p.groundColor=new Color(0.12f,0.15f,0.22f); break;
            case FloorTheme.Jungle: p.fogColor=new Color(0.01f,0.06f,0.03f); p.fogDensity=0.035f; p.ambient=new Color(0.05f,0.12f,0.07f); p.groundColor=new Color(0.09f,0.18f,0.12f); break;
            case FloorTheme.Tech: p.fogColor=new Color(0.01f,0.01f,0.03f); p.fogDensity=0.028f; p.ambient=new Color(0.08f,0.08f,0.14f); p.groundColor=new Color(0.05f,0.06f,0.12f); break;
            case FloorTheme.Boss: p.fogColor=new Color(0.02f,0.0f,0.02f); p.fogDensity=0.045f; p.ambient=new Color(0.12f,0.05f,0.12f); p.groundColor=new Color(0.12f,0.04f,0.12f); break;
        }
        // Real ground texture from Janis's texture atlas (dark cracked
        // ground with neon bits) instead of the plain stone sheet.
        string groundTex = (t == FloorTheme.Fire || t == FloorTheme.Boss) ? "floor_blood" : "ground_dark";
        // Diablo-style dark stone floor: the texture is darkened (material
        // color multiplies the texture) and varied per tile, so the floor
        // does not look like one big repeated picture.
        // Boden grüner tönen – aber nur, wenn der Boden die dunkle
        // Stein-Textur trägt. Bei Fire/Boss (floor_blood) bleibt das
        // Blut rot, sonst würde es grün werden. Auf Floor 1 (Fire)
        // kommt das Grün von Gras und Moos, nicht vom Boden.
        bool greenGround = groundTex == "ground_dark";
        p.groundMat = DungeonCityVisuals.CreateTexturedMaterial(groundTex);
        if (p.groundMat != null) p.groundMat.color = greenGround ? new Color(0.45f, 0.62f, 0.45f) : new Color(0.55f, 0.55f, 0.55f);
        p.groundMatDark = DungeonCityVisuals.CreateTexturedMaterial(groundTex);
        if (p.groundMatDark != null) p.groundMatDark.color = greenGround ? new Color(0.26f, 0.40f, 0.26f) : new Color(0.32f, 0.32f, 0.32f);
        p.groundMatBlood = DungeonCityVisuals.CreateTexturedMaterial("floor_blood");
        if (p.groundMatBlood != null) p.groundMatBlood.color = new Color(0.5f, 0.5f, 0.5f);
        // No glowing neon tiles any more (Janis: the turquoise has to go).
        // The floor is covered in grass instead, so the stone texture
        // barely shows. A few lighter stone tiles break the monotony.
        p.groundMatStone = DungeonCityVisuals.CreateTexturedMaterial("floor_stone");
        if (p.groundMatStone != null) p.groundMatStone.color = greenGround ? new Color(0.50f, 0.66f, 0.50f) : new Color(0.6f, 0.6f, 0.6f);
        return p;
    }
    public void Apply(){ RenderSettings.fog=BiomeMoodZone.FogEnabled; RenderSettings.fogMode=FogMode.ExponentialSquared; RenderSettings.fogDensity=fogDensity; RenderSettings.fogColor=fogColor; RenderSettings.ambientLight=ambient; }
}

public class DungeonGenerator : MonoBehaviour
{
    // Halle 80x100 m, Map 160x200 (Janis 27.12. 16:21)
    public int width=10, height=10; public float tileSize=8f; public float tileSizeZ=10f;
    public LayoutMode layout=LayoutMode.Open; public ThemeProfile theme;
    public Transform contentRoot;
    public Vector3 hallOffset; // Welt-Platz der Halle (Fluss-Hoehen)
    Transform root;
    public Transform Build(int seedOffset=0){
        if (root) Destroy(root.gameObject);
        root=new GameObject("Dungeon").transform;
        root.SetParent(contentRoot ? contentRoot : transform, false);
        SeedRNG.SetSeed(seedOffset);
        switch(layout){ case LayoutMode.Open: BuildOpen(); break; case LayoutMode.Corridors: BuildCorridors(); break; case LayoutMode.Maze: BuildMaze(); break; } return root; }
    void PlaceTile(int x,int y)
    {
        var t = GameObject.CreatePrimitive(PrimitiveType.Plane);
        t.transform.SetParent(root);
        t.transform.position = new Vector3(x * tileSize, 0, y * tileSizeZ);
        t.transform.localScale = Vector3.one * 0.6f;
        if (theme != null)
        {
            // Per-tile variation: dark / normal / blood / lighter stone,
            // random rotation. No turquoise glow tiles any more.
            float roll = SeedRNG.Value();
            Material mat = roll < 0.35f ? theme.groundMatDark :
                          roll < 0.90f ? theme.groundMat :
                          roll < 0.97f ? theme.groundMatBlood :
                                         (theme.groundMatStone ?? theme.groundMat);
            if (mat != null) t.GetComponent<Renderer>().material = mat;
            t.transform.rotation = Quaternion.Euler(0, SeedRNG.RangeInt(0, 4) * 90f, 0);
        }
    }
    void BuildOpen()
    {
        // Eine Bodenfläche statt 100 Kacheln (Janis, 26.12.: eine
        // Textur für den ganzen Boden). Die eigentliche Wiesen-/
        // Erde-Textur malt DungeonGroundTexture nach dem Bau
        // beider Hallen auf diese Fläche (West/Ost = je eine
        // Hälfte derselben 2048x1024-Textur). Bis dahin trägt sie
        // das Theme-Material als Platzhalter. Darunter ein 1 m
        // dicker BoxCollider (Oberkante y=0) statt der duennen
        // Mesh-Flaeche: Vier Hallen = fester Boden unter der
        // ganzen 120x120-Map, kein Durchfallen an Naehten,
        // Toren, Bruecken oder Plateau (Janis, 26.12. 22:24).
        float minX = -tileSize * 0.5f;
        float minZ = -tileSizeZ * 0.5f;
        float maxX = width * tileSize - tileSize * 0.5f;
        float maxZ = height * tileSizeZ - tileSizeZ * 0.5f;
        var ground = new GameObject("DungeonGround");
        ground.transform.SetParent(root, false);
        // Hoehen-Gitter (Janis 27.12. 16:36 Fluss/See): See-
        // Plateau NW + Flussbett, Rest eben. Welt-Offset der
        // Halle steht in contentRoot.
        Vector3 hallOff = hallOffset;
        int gx = 40, gz = 50;
        var verts = new System.Collections.Generic.List<Vector3>();
        var uvs = new System.Collections.Generic.List<Vector2>();
        var tris = new System.Collections.Generic.List<int>();
        for (int j = 0; j <= gz; j++)
            for (int i = 0; i <= gx; i++)
            {
                float lx = Mathf.Lerp(minX, maxX, (float)i / gx);
                float lz = Mathf.Lerp(minZ, maxZ, (float)j / gz);
                float h = DungeonRiver.HeightAtWorld(
                    hallOff.x + lx, hallOff.z + lz);
                verts.Add(new Vector3(lx, h, lz));
                uvs.Add(new Vector2((float)i / gx, (float)j / gz));
            }
        for (int j = 0; j < gz; j++)
            for (int i = 0; i < gx; i++)
            {
                int a = j * (gx + 1) + i, b = a + 1, c = a + gx + 1, d = c + 1;
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(b); tris.Add(c); tris.Add(d);
            }
        var mesh = new Mesh();
        mesh.name = "DungeonGround";
        mesh.vertices = verts.ToArray();
        mesh.uv = uvs.ToArray();
        mesh.triangles = tris.ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        ground.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = ground.AddComponent<MeshRenderer>();
        if (theme != null && theme.groundMat != null)
            renderer.sharedMaterial = theme.groundMat;
        renderer.receiveShadows = true;
        var meshCollider = ground.AddComponent<MeshCollider>();
        meshCollider.sharedMesh = mesh;
        var groundCollider = ground.AddComponent<BoxCollider>();
        groundCollider.center = new Vector3(
            (minX + maxX) * 0.5f, -0.5f, (minZ + maxZ) * 0.5f);
        groundCollider.size = new Vector3(
            maxX - minX, 1f, maxZ - minZ);
    }
    void BuildCorridors(){ var cells=new HashSet<Vector2Int>(); for(int y=0;y<height;y+=2) for(int x=0;x<width;x++) cells.Add(new Vector2Int(x,y)); for(int x=0;x<width;x+=3) for(int y=0;y<height;y++) if (SeedRNG.Chance(0.4f)) cells.Add(new Vector2Int(x,y)); foreach(var c in cells) PlaceTile(c.x,c.y); }
    void BuildMaze(){ bool[,] carved=new bool[width,height]; System.Action<int,int> carve=null; carve=(cx,cy)=>{ carved[cx,cy]=true; var dirs=new System.Collections.Generic.List<Vector2Int>{Vector2Int.up,Vector2Int.right,Vector2Int.down,Vector2Int.left};
        for(int i=dirs.Count-1;i>0;i--){ int j=SeedRNG.RangeInt(0,i+1); var tmp=dirs[i]; dirs[i]=dirs[j]; dirs[j]=tmp; }
        foreach(var dir in dirs){ int nx=cx+dir.x*2, ny=cy+dir.y*2; if (nx>=0&&nx<width&&ny>=0&&ny<height&&!carved[nx,ny]){ carved[cx+dir.x,cy+dir.y]=true; carve(nx,ny);} } }; carve(0,0);
        for(int x=0;x<width;x++) for(int y=0;y<height;y++) if (carved[x,y]) PlaceTile(x,y); }
}

public class SpecialRooms : MonoBehaviour
{
    public Transform contentRoot;

    private void AttachToContent(GameObject item)
    {
        if (item != null && contentRoot != null)
            item.transform.SetParent(contentRoot, true);
    }

    public void BuildBossArena(Vector3 center, int pillars=8, float radius=12f){ var ground=GameObject.CreatePrimitive(PrimitiveType.Plane); AttachToContent(ground); ground.transform.position=center + new Vector3(0f, 0.02f, 0f); ground.transform.localScale=new Vector3(radius/5f,1,radius/5f);
        var m=DungeonCityVisuals.CreateTexturedMaterial("floor_blood"); if (m != null) ground.GetComponent<Renderer>().material=m;
        DungeonLights.AddGlowLight(contentRoot, center + new Vector3(0, 4f, 0), new Color(0.7f, 0.2f, 1f), 16f, 10f); // Licht-Pass 26.12.: 2 -> 10 (war bei 4 m Höhe praktisch unsichtbar)
        for(int i=0;i<pillars;i++){ float ang=i*Mathf.PI*2f/pillars; var p=GameObject.CreatePrimitive(PrimitiveType.Cylinder); AttachToContent(p); p.transform.position=center+new Vector3(Mathf.Cos(ang)*radius,1.5f,Mathf.Sin(ang)*radius);
            p.transform.localScale=new Vector3(0.8f,1.5f,0.8f); var pm=DungeonCityVisuals.CreateTexturedMaterial("wall_metal"); if (pm != null) p.GetComponent<Renderer>().material=pm; } }
    public void BuildTreasureRoom(Vector3 c,int chests=4){ var g=GameObject.CreatePrimitive(PrimitiveType.Plane); AttachToContent(g); g.transform.position=c + new Vector3(0f, 0.02f, 0f); g.transform.localScale=Vector3.one*0.8f; var gm=DungeonCityVisuals.CreateTexturedMaterial("floor_blood"); if (gm != null) g.GetComponent<Renderer>().material=gm; for(int i=0;i<chests;i++){ float ang=i*Mathf.PI*2f/chests; var o=new GameObject("Chest_"+i); AttachToContent(o); o.transform.position=c+new Vector3(Mathf.Cos(ang)*2.5f,0,Mathf.Sin(ang)*2.5f); o.AddComponent<ChestModel>(); } }
    public void BuildSpikeTrapRoom(Vector3 c,int count=12){ for(int i=0;i<count;i++){ Vector2 r=SeedRNG.InsideUnitCircle(3.5f); var s=GameObject.CreatePrimitive(PrimitiveType.Cylinder); AttachToContent(s); s.transform.position=c+new Vector3(r.x,0,r.y); s.transform.localScale=new Vector3(0.3f,0.2f,0.3f);
            var m=DungeonCityVisuals.CreateMaterial(new Color(0.6f,0.1f,0.1f)); if (m != null) s.GetComponent<Renderer>().material=m; s.AddComponent<SpikeDamage>(); var sc=s.GetComponent<Collider>(); if (sc != null) sc.isTrigger=true; var rb=s.AddComponent<Rigidbody>(); rb.useGravity=false; rb.isKinematic=true; } }
    public void BuildSafeRoom(Vector3 c){ var g=GameObject.CreatePrimitive(PrimitiveType.Plane); AttachToContent(g); g.transform.position=c + new Vector3(0f, 0.02f, 0f); g.transform.localScale=Vector3.one*0.8f; var gm=DungeonCityVisuals.CreateTexturedMaterial("floor_blood"); if (gm != null) g.GetComponent<Renderer>().material=gm; var vendor=new GameObject("Vendor"); AttachToContent(vendor); vendor.transform.position=c; if (!DungeonExternalHero.TryBuild(vendor.transform, 1.85f, new Color(0.8f,0.7f,0.2f), new Color(0.8f,0.7f,0.2f))) { var cap=GameObject.CreatePrimitive(PrimitiveType.Capsule); cap.transform.SetParent(vendor.transform,false); cap.transform.localPosition=new Vector3(0,1,0); } vendor.AddComponent<SafetyVendor>(); }
}
public class SpikeDamage : MonoBehaviour{ void OnTriggerEnter(Collider o){ if (o.CompareTag("Player") && o.TryGetComponent<Health>(out var hp)) hp.Take(10); } }
public class SafetyVendor : MonoBehaviour{ void OnGUI(){ GUI.Label(new Rect(20,20,300,30), "Safe Room (Vendor placeholder)"); } }

public class ChestModel : MonoBehaviour
{
    public bool isOpen=false; public float interactRange=2.2f; Transform player, lid;
    void Start(){ var p=GameObject.FindGameObjectWithTag("Player"); if (p) player=p.transform; Build(); }
    void Update(){ if (!player||isOpen) return; if (Vector3.Distance(transform.position,player.position)<=interactRange && Input.GetKeyDown(KeyCode.E)) Open(); }
    void Build(){ var wood=DungeonCityVisuals.CreateMaterial(new Color(0.35f,0.22f,0.1f)); var baseBox=GameObject.CreatePrimitive(PrimitiveType.Cube); Object.Destroy(baseBox.GetComponent<Collider>()); baseBox.transform.SetParent(transform,false); baseBox.transform.localScale=new Vector3(1.2f,0.6f,0.8f);
        baseBox.transform.localPosition=new Vector3(0,0.3f,0); if (wood != null) baseBox.GetComponent<Renderer>().material=wood; lid=GameObject.CreatePrimitive(PrimitiveType.Cube).transform; Object.Destroy(lid.GetComponent<Collider>()); lid.SetParent(transform,false); lid.localScale=new Vector3(1.2f,0.2f,0.8f); lid.localPosition=new Vector3(0,0.7f,-0.01f); if (wood != null) lid.GetComponent<Renderer>().material=wood; }
    void Open(){ isOpen=true; if (lid) lid.localRotation=Quaternion.Euler(-65,0,0);
        var waves = Object.FindObjectOfType<WaveManager>(); if (waves != null) waves.OnChestOpened();
        // The golden beacon above a random chest goes away once opened.
        var beacon = transform.Find("ChestBeacon"); if (beacon != null) Object.Destroy(beacon.gameObject);
        // Real loot, not just decorative coins: gold, a heal orb, and
        // a 50% chance of an item. Drops use the same magnet pickups as
        // enemy drops, so they fly to the player.
        Vector3 p = transform.position + Vector3.up * 0.6f;
        EnemyDropEmitter.SpawnPickup(p + Vector3.left * 0.5f, PickupKind.Gold, 0, Random.Range(10, 31), null, transform.parent);
        EnemyDropEmitter.SpawnPickup(p + Vector3.right * 0.5f, PickupKind.Heal, 0, 0, null, transform.parent);
        if (Random.value <= 0.5f)
            EnemyDropEmitter.SpawnPickup(p + Vector3.forward * 0.5f, PickupKind.Item, 0, 0, EnemyDropEmitter.CreateRandomItem(false), transform.parent);
        FloatingText.Spawn(p + Vector3.up * 0.8f, "TRUHE!", new Color(1f, 0.8f, 0.1f));
        for(int i=0;i<Random.Range(2,5);i++){ var coin=GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.Destroy(coin.GetComponent<Collider>()); coin.transform.SetParent(transform, true); coin.transform.position=transform.position+new Vector3(Random.Range(-0.6f,0.6f),0.6f,Random.Range(-0.6f,0.6f)); coin.transform.localScale=new Vector3(0.25f,0.1f,0.25f);} }
}