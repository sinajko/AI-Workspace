using System.Collections.Generic;
using UnityEngine;

// Sichtbare Schüsse (Janis, 26.12.: „Kannst du gucken, dass man
// sieht, wenn man schießt?"). Vorher war der Schuss reiner Hitscan
// ohne jedes Bild. Jetzt: dicker leuchtender Energie-Bolzen mit
// Schweif (HDR + Bloom), Mündungsblitz mit gepooltem Licht und
// Einschlag-Funken. Spieler-Bolzen Cyan/Pink wie der Held,
// Gegner-Bolzen Rot/Orange, damit man ausweichen kann.
// Alles gepoolt, keine Dauerlichter, mobile-ready.
public static class ShotFX
{
    public static readonly Color PlayerColor = new Color(0.25f, 0.95f, 1f);
    public static readonly Color PlayerAccent = new Color(1f, 0.25f, 0.75f);
    public static readonly Color EnemyColor = new Color(1f, 0.32f, 0.08f);

    private static ShotFXRunner runner;

    private static ShotFXRunner Runner()
    {
        if (runner == null)
        {
            var go = new GameObject("DungeonCity_ShotFX");
            runner = go.AddComponent<ShotFXRunner>();
        }
        return runner;
    }

    // Spieler-Bolzen fliegt sichtbar zum Zielpunkt; onArrive bekommt
    // den Einschlagpunkt (Schaden wird erst dann angewendet, damit
    // Bild und Treffer zusammenpassen).
    public static void FirePlayer(Vector3 from, Vector3 direction, float distance,
        System.Action<Vector3> onArrive)
    {
        Runner().SpawnBolt(from, direction, 62f, distance, PlayerColor, false, 0, onArrive);
        MuzzleFlash(from, PlayerColor);
    }

    // Gegner-Bolzen: langsam genug zum Ausweichen, Schaden bei
    // Spieler-Kontakt, Wände blocken.
    public static void FireEnemy(Vector3 from, Vector3 direction, int damage)
    {
        Runner().SpawnBolt(from, direction, 13.5f, 42f, EnemyColor, true, damage, null);
        MuzzleFlash(from, EnemyColor);
        DungeonAudio.PlayEnemyShot(from);
    }

    public static void MuzzleFlash(Vector3 pos, Color color)
    {
        Runner().SpawnFlash(pos, color);
    }

    public static void Impact(Vector3 pos, Color color, bool big = false)
    {
        Runner().SpawnImpact(pos, color, big);
    }

    // AOE-Schockwelle: expandierender Leuchtring am Boden.
    public static void Shockwave(Vector3 pos, float radius, Color color)
    {
        Runner().SpawnShockwave(pos, radius, color);
    }

    // Beam-Skill: dicker Energiestrahl, folgt dem Besitzer.
    public static void Beam(Transform owner, float range, float duration)
    {
        Runner().SpawnBeam(owner, range, duration);
    }

    internal static Material GlowMaterial(Color color, float intensity, float alpha)
    {
        Material m = DungeonCityVisuals.CreateMaterial(
            new Color(color.r * intensity, color.g * intensity, color.b * intensity, alpha), true);
        if (m == null) return null;
        // Additiv + transparent, damit der Glow über dem Level liegt
        // statt als fester Klumpen (URP Unlit).
        if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
        if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 1f);
        if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
        if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
        if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
        m.renderQueue = 3100;
        return m;
    }
}

public class ShotFXRunner : MonoBehaviour
{
    private class Bolt
    {
        public GameObject go;
        public TrailRenderer trail;
        public Vector3 dir;
        public float speed, travelled, maxDist;
        public bool enemy;
        public int damage;
        public System.Action<Vector3> onArrive;
        public bool active;
    }

    private class Flash
    {
        public GameObject go;
        public Light light;
        public float life;
        public bool active;
    }

    private class Spark
    {
        public GameObject go;
        public Vector3 velocity;
        public float life, maxLife;
        public bool active;
    }

    private class Ring
    {
        public GameObject go;
        public float life, maxLife, radius;
        public bool active;
    }

    private class BeamFx
    {
        public GameObject go;
        public Transform owner;
        public float range, life, impactTimer;
        public bool active;
    }

    private readonly List<Bolt> bolts = new List<Bolt>();
    private readonly List<Flash> flashes = new List<Flash>();
    private readonly List<Spark> sparks = new List<Spark>();
    private readonly List<Ring> rings = new List<Ring>();
    private readonly List<BeamFx> beams = new List<BeamFx>();
    private Transform player;
    private float nextPlayerSearch;

    private GameObject GlowPart(Transform parent, string name, PrimitiveType type,
        Vector3 localPos, Vector3 scale, Color color, float intensity, float alpha)
    {
        var part = GameObject.CreatePrimitive(type);
        part.name = name;
        Object.Destroy(part.GetComponent<Collider>());
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPos;
        part.transform.localScale = scale;
        var renderer = part.GetComponent<Renderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        Material m = ShotFX.GlowMaterial(color, intensity, alpha);
        if (m != null) renderer.material = m;
        return part;
    }

    private Bolt GetBolt(Color color)
    {
        foreach (var b in bolts)
        {
            if (b.active) continue;
            b.active = true;
            b.go.SetActive(true);
            // Farbe je nach Schütze umstellen (Kern fast weiß, Glow farbig).
            foreach (var r in b.go.GetComponentsInChildren<Renderer>())
            {
                bool core = r.gameObject.name == "Core";
                Material m = ShotFX.GlowMaterial(
                    core ? Color.Lerp(color, Color.white, 0.75f) : color,
                    core ? 3.2f : 1.6f, core ? 1f : 0.32f);
                if (m != null) r.material = m;
            }
            if (b.trail != null)
            {
                b.trail.Clear();
                var gradient = new Gradient();
                gradient.SetKeys(
                    new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                    new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0f, 1f) });
                b.trail.colorGradient = gradient;
            }
            return b;
        }
        if (bolts.Count >= 48) return null;

        var go = new GameObject("EnergyBolt");
        go.transform.SetParent(transform, false);
        // Dicker Kern + Glow-Hülle: von oben sofort erkennbar.
        GlowPart(go.transform, "Core", PrimitiveType.Sphere, Vector3.zero,
            new Vector3(0.17f, 0.17f, 0.95f), color, 3.2f, 1f);
        GlowPart(go.transform, "Glow", PrimitiveType.Sphere, Vector3.zero,
            new Vector3(0.52f, 0.52f, 1.45f), color, 1.9f, 0.36f);
        var trail = go.AddComponent<TrailRenderer>();
        trail.time = 0.22f;
        trail.startWidth = 0.38f;
        trail.endWidth = 0.02f;
        trail.minVertexDistance = 0.05f;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        trail.receiveShadows = false;
        Material tm = ShotFX.GlowMaterial(color, 1.8f, 0.8f);
        if (tm != null) trail.material = tm;

        var bolt = new Bolt { go = go, trail = trail, active = true };
        bolts.Add(bolt);
        return bolt;
    }

    public void SpawnBolt(Vector3 from, Vector3 direction, float speed, float maxDist,
        Color color, bool enemy, int damage, System.Action<Vector3> onArrive)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) direction = Vector3.forward;
        direction.Normalize();
        Bolt bolt = GetBolt(color);
        if (bolt == null)
        {
            // Pool voll: Treffer trotzdem anwenden, kein verlorener Schuss.
            onArrive?.Invoke(from + direction * maxDist);
            return;
        }
        bolt.dir = direction;
        bolt.speed = speed;
        bolt.travelled = 0f;
        bolt.maxDist = Mathf.Max(0.5f, maxDist);
        bolt.enemy = enemy;
        bolt.damage = damage;
        bolt.onArrive = onArrive;
        bolt.go.transform.position = from;
        bolt.go.transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
        if (bolt.trail != null) bolt.trail.Clear();
    }

    public void SpawnFlash(Vector3 pos, Color color)
    {
        Flash flash = null;
        foreach (var f in flashes)
            if (!f.active) { flash = f; break; }
        if (flash == null)
        {
            if (flashes.Count >= 8) return;
            var go = new GameObject("MuzzleFlash");
            go.transform.SetParent(transform, false);
            GlowPart(go.transform, "FlashCore", PrimitiveType.Sphere, Vector3.zero,
                new Vector3(0.55f, 0.55f, 0.55f), color, 3.5f, 0.9f);
            GlowPart(go.transform, "FlashGlow", PrimitiveType.Sphere, Vector3.zero,
                new Vector3(1.05f, 1.05f, 1.05f), color, 1.7f, 0.30f);
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 7f;
            light.shadows = LightShadows.None;
            flash = new Flash { go = go, light = light };
            flashes.Add(flash);
        }
        flash.active = true;
        flash.life = 0f;
        flash.go.SetActive(true);
        flash.go.transform.position = pos;
        flash.go.transform.localScale = Vector3.one * Random.Range(0.85f, 1.2f);
        foreach (var r in flash.go.GetComponentsInChildren<Renderer>())
        {
            bool core = r.gameObject.name == "FlashCore";
            Material m = ShotFX.GlowMaterial(
                core ? Color.Lerp(color, Color.white, 0.7f) : color,
                core ? 3.5f : 1.7f, core ? 0.9f : 0.30f);
            if (m != null) r.material = m;
        }
        if (flash.light != null)
        {
            flash.light.color = color;
            flash.light.intensity = 14f;
            flash.light.enabled = true;
        }
    }

    public void SpawnImpact(Vector3 pos, Color color, bool big)
    {
        // Leuchtender Einschlag-Kern + Funken, die wegfliegen.
        SpawnFlash(pos, color);
        int count = big ? 16 : 10;
        for (int i = 0; i < count; i++)
        {
            Spark spark = null;
            foreach (var s in sparks)
                if (!s.active) { spark = s; break; }
            if (spark == null)
            {
                if (sparks.Count >= 160) return;
                var go = new GameObject("ImpactSpark");
                go.transform.SetParent(transform, false);
                GlowPart(go.transform, "SparkCore", PrimitiveType.Sphere, Vector3.zero,
                    new Vector3(0.09f, 0.09f, 0.34f), color, 2.6f, 1f);
                spark = new Spark { go = go };
                sparks.Add(spark);
            }
            spark.active = true;
            spark.life = 0f;
            spark.maxLife = Random.Range(0.22f, 0.42f);
            spark.go.SetActive(true);
            spark.go.transform.position = pos;
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float speed = Random.Range(2.5f, big ? 8f : 5.5f);
            spark.velocity = new Vector3(Mathf.Cos(angle) * speed,
                Random.Range(1.2f, 3.6f), Mathf.Sin(angle) * speed);
            spark.go.transform.rotation = Quaternion.LookRotation(spark.velocity.normalized, Vector3.up);
            foreach (var r in spark.go.GetComponentsInChildren<Renderer>())
            {
                Material m = ShotFX.GlowMaterial(Color.Lerp(color, Color.white, 0.45f), 2.6f, 1f);
                if (m != null) r.material = m;
            }
        }
    }

    public void SpawnShockwave(Vector3 pos, float radius, Color color)
    {
        Ring ring = null;
        foreach (var r in rings)
            if (!r.active) { ring = r; break; }
        if (ring == null)
        {
            if (rings.Count >= 8) return;
            var go = new GameObject("Shockwave");
            go.transform.SetParent(transform, false);
            GlowPart(go.transform, "RingDisc", PrimitiveType.Cylinder, Vector3.zero,
                new Vector3(1f, 0.06f, 1f), color, 1.9f, 0.38f);
            ring = new Ring { go = go };
            rings.Add(ring);
        }
        ring.active = true;
        ring.life = 0f;
        ring.maxLife = 0.45f;
        ring.radius = radius;
        ring.go.SetActive(true);
        ring.go.transform.position = new Vector3(pos.x, 0.12f, pos.z);
        ring.go.transform.localScale = Vector3.one * 0.4f;
        foreach (var r in ring.go.GetComponentsInChildren<Renderer>())
        {
            Material m = ShotFX.GlowMaterial(color, 1.9f, 0.38f);
            if (m != null) r.material = m;
        }
    }

    public void SpawnBeam(Transform owner, float range, float duration)
    {
        BeamFx beam = null;
        foreach (var b in beams)
            if (!b.active) { beam = b; break; }
        if (beam == null)
        {
            if (beams.Count >= 4) return;
            var go = new GameObject("EnergyBeam");
            go.transform.SetParent(transform, false);
            // Kern + Glow als lange Zylinder entlang +Z (Pivot an der Mündung).
            GlowPart(go.transform, "BeamCore", PrimitiveType.Cylinder,
                new Vector3(0f, 0f, 0.5f), new Vector3(0.16f, 0.5f, 0.16f),
                ShotFX.PlayerColor, 3.0f, 0.95f)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            GlowPart(go.transform, "BeamGlow", PrimitiveType.Cylinder,
                new Vector3(0f, 0f, 0.5f), new Vector3(0.42f, 0.5f, 0.42f),
                ShotFX.PlayerAccent, 1.6f, 0.30f)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            beam = new BeamFx { go = go };
            beams.Add(beam);
        }
        beam.active = true;
        beam.owner = owner;
        beam.range = range;
        beam.life = duration;
        beam.go.SetActive(true);
    }

    private Transform FindPlayer()
    {
        if (player != null) return player;
        if (Time.time < nextPlayerSearch) return null;
        nextPlayerSearch = Time.time + 0.5f;
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        return player;
    }

    private void Update()
    {
        float dt = Time.deltaTime;

        foreach (var bolt in bolts)
        {
            if (!bolt.active) continue;
            float step = bolt.speed * dt;
            Vector3 pos = bolt.go.transform.position;
            bool arrived = false;
            Vector3 arrivePoint = pos;

            if (bolt.enemy)
            {
                // Wand blockt, Spieler-Kontakt macht Schaden (ausweichbar).
                if (Physics.Raycast(pos, bolt.dir, out RaycastHit wallHit, step + 0.25f,
                        ~0, QueryTriggerInteraction.Ignore)
                    && wallHit.collider.GetComponentInParent<Health>() == null)
                {
                    arrived = true;
                    arrivePoint = wallHit.point;
                }
                else
                {
                    Transform p = FindPlayer();
                    if (p != null)
                    {
                        Vector3 target = p.position + Vector3.up * 1.0f;
                        if (Vector3.Distance(pos + bolt.dir * step, target) < 0.85f)
                        {
                            arrived = true;
                            arrivePoint = target;
                            Health health = p.GetComponent<Health>();
                            if (health != null) health.Take(bolt.damage);
                        }
                    }
                }
            }

            bolt.travelled += step;
            if (!arrived && bolt.travelled >= bolt.maxDist)
            {
                arrived = true;
                arrivePoint = pos + bolt.dir * (step - (bolt.travelled - bolt.maxDist));
            }

            if (arrived)
            {
                bolt.active = false;
                bolt.go.SetActive(false);
                SpawnImpact(arrivePoint,
                    bolt.enemy ? ShotFX.EnemyColor : ShotFX.PlayerColor, bolt.enemy);
                var callback = bolt.onArrive;
                bolt.onArrive = null;
                callback?.Invoke(arrivePoint);
            }
            else
            {
                bolt.go.transform.position = pos + bolt.dir * step;
            }
        }

        foreach (var flash in flashes)
        {
            if (!flash.active) continue;
            flash.life += dt;
            float t = flash.life / 0.09f;
            if (t >= 1f)
            {
                flash.active = false;
                flash.go.SetActive(false);
                if (flash.light != null) flash.light.enabled = false;
            }
            else if (flash.light != null)
            {
                flash.light.intensity = 14f * (1f - t);
            }
        }

        foreach (var spark in sparks)
        {
            if (!spark.active) continue;
            spark.life += dt;
            if (spark.life >= spark.maxLife)
            {
                spark.active = false;
                spark.go.SetActive(false);
                continue;
            }
            spark.velocity += Vector3.down * 14f * dt;
            Vector3 p = spark.go.transform.position + spark.velocity * dt;
            if (p.y < 0.06f) { p.y = 0.06f; spark.velocity.y = Mathf.Abs(spark.velocity.y) * 0.35f; }
            spark.go.transform.position = p;
            if (spark.velocity.sqrMagnitude > 0.01f)
                spark.go.transform.rotation = Quaternion.LookRotation(spark.velocity.normalized, Vector3.up);
        }

        foreach (var ring in rings)
        {
            if (!ring.active) continue;
            ring.life += dt;
            float t = ring.life / ring.maxLife;
            if (t >= 1f)
            {
                ring.active = false;
                ring.go.SetActive(false);
                continue;
            }
            float scale = Mathf.Lerp(0.4f, ring.radius * 2f, 1f - (1f - t) * (1f - t));
            ring.go.transform.localScale = new Vector3(scale, 1f, scale);
        }

        foreach (var beam in beams)
        {
            if (!beam.active) continue;
            beam.life -= dt;
            if (beam.life <= 0f || beam.owner == null)
            {
                beam.active = false;
                beam.go.SetActive(false);
                continue;
            }
            // Ego-Modus: Beam aus der Waffe in Blickrichtung,
            // Top-Down wie bisher vom Helden geradeaus.
            Vector3 beamDir = FirstPersonMode.IsActive
                ? FirstPersonMode.AimDirection
                : beam.owner.forward;
            Vector3 from = FirstPersonMode.IsActive
                ? FirstPersonMode.ViewMuzzlePosition
                : beam.owner.position + Vector3.up * 1.25f + beam.owner.forward * 0.55f;
            beam.go.transform.position = from;
            beam.go.transform.rotation = Quaternion.LookRotation(beamDir, Vector3.up);
            beam.go.transform.localScale = new Vector3(1f, 1f, beam.range);
            // Leichtes Flackern, damit der Strahl lebendig wirkt.
            float flicker = 0.9f + 0.18f * Mathf.Sin(Time.time * 47f);
            beam.go.transform.localScale = new Vector3(flicker, flicker, beam.range);
            beam.impactTimer -= dt;
            if (beam.impactTimer <= 0f)
            {
                beam.impactTimer = 0.14f;
                SpawnImpact(from + beamDir * beam.range, ShotFX.PlayerColor, false);
            }
        }
    }
}
