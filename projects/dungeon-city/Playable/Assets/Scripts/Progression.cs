using UnityEngine;

public class XPProgress : MonoBehaviour
{
    public int level = 1; public int xp = 0; public int next = 30;
    public void AddXP(int amount){ xp+=amount; while(xp>=next){ xp-=next; level++; next = Mathf.RoundToInt(next*1.25f+10); OnLevelUp(); } }
    void OnLevelUp(){ DungeonAudio.PlayLevelUp(); FloatingText.Spawn(transform.position+Vector3.up*1.6f, $"LEVEL UP {level}", new Color(0.4f,1f,0.7f));
        var inv=GetComponent<Inventory>(); if (inv) inv.damageBonus+=1; var hp=GetComponent<Health>(); if (hp){ hp.maxHP+=5; hp.Heal(5);} }
}
public class XPPickup : MonoBehaviour
{
    public int amount = 5;
    void Start(){ var c=gameObject.AddComponent<SphereCollider>(); c.isTrigger=true; }
    void OnTriggerEnter(Collider other){ if (!other.CompareTag("Player")) return; var xp=other.GetComponent<XPProgress>(); if (xp) xp.AddXP(amount); Destroy(gameObject); }
}