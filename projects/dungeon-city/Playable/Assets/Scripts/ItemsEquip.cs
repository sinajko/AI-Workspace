using UnityEngine;
using System.Collections.Generic;

public enum Rarity { Common, Uncommon, Rare, Epic, Legendary }
public enum ItemType { Weapon, Amulet, Ring, Consumable }

[CreateAssetMenu(menuName="ARPG/Item")]
public class ItemSO : ScriptableObject
{
    public string itemName;
    public Rarity rarity;
    public ItemType type;
    [TextArea] public string description;
    public int damageBonus;
    [Range(0f, 1f)] public float critChanceBonus;
    public float moveSpeedBonus;
    public float attackSpeedBonus;
}

public class InventoryData : MonoBehaviour
{
    public List<ItemSO> items = new List<ItemSO>();
    public ItemSO equippedWeapon, equippedAmulet, equippedRing;

    public float CritChanceTotal(){ float v=0; if(equippedWeapon)v+=equippedWeapon.critChanceBonus; if(equippedAmulet)v+=equippedAmulet.critChanceBonus; if(equippedRing)v+=equippedRing.critChanceBonus; return v; }
    public float AttackSpeedTotal(){ float v=1; if(equippedWeapon)v+=equippedWeapon.attackSpeedBonus; if(equippedAmulet)v+=equippedAmulet.attackSpeedBonus; if(equippedRing)v+=equippedRing.attackSpeedBonus; return v; }
    public float MoveSpeedBonusTotal(){ float v=0; if(equippedWeapon)v+=equippedWeapon.moveSpeedBonus; if(equippedAmulet)v+=equippedAmulet.moveSpeedBonus; if(equippedRing)v+=equippedRing.moveSpeedBonus; return v; }
    public int DamageBonusTotal(){ int v=0; if(equippedWeapon)v+=equippedWeapon.damageBonus; if(equippedAmulet)v+=equippedAmulet.damageBonus; if(equippedRing)v+=equippedRing.damageBonus; return v; }

    public void Add(ItemSO so){ items.Add(so); FloatingText.Spawn(transform.position+Vector3.up*1.3f, $"+{so.itemName}", RarityColor(so.rarity)); }

    public static Color RarityColor(Rarity r){
        switch(r){ case Rarity.Common:return new Color(0.8f,0.8f,0.8f); case Rarity.Uncommon:return new Color(0.3f,0.9f,0.5f);
            case Rarity.Rare:return new Color(0.3f,0.6f,1f); case Rarity.Epic:return new Color(0.7f,0.3f,0.9f); case Rarity.Legendary:return new Color(1f,0.6f,0.2f);} return Color.white; }
}

public class InventoryUI : MonoBehaviour
{
    public KeyCode toggleKey = KeyCode.Tab; public InventoryData data; bool open; Rect win = new Rect(40,40,520,420); Vector2 scroll;
    void Update(){ if (Input.GetKeyDown(toggleKey)) open = !open; }
    void OnGUI(){ if (!open || !data) return; win = GUILayout.Window(7, win, DrawWin, "Inventory"); }
    void DrawWin(int id){
        GUILayout.Label("Click item to equip; click slot to unequip."); GUILayout.Space(6);
        GUILayout.BeginHorizontal(); Slot("Weapon", ref data.equippedWeapon, ItemType.Weapon); Slot("Amulet", ref data.equippedAmulet, ItemType.Amulet); Slot("Ring", ref data.equippedRing, ItemType.Ring); GUILayout.EndHorizontal();
        GUILayout.Space(10); GUILayout.Label("Items:");
        scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(240));
        foreach (var it in data.items.ToArray()) if (it != null && GUILayout.Button($"{it.itemName} [{it.rarity}] ({it.type})")) Equip(it);
        GUILayout.EndScrollView();
        GUI.DragWindow();
    }
    void Slot(string name, ref ItemSO slot, ItemType type){ GUILayout.BeginVertical("box", GUILayout.Width(150)); GUILayout.Label(name+":"); GUILayout.Label(slot? slot.itemName : "<empty>"); if (slot && GUILayout.Button("Unequip")) slot = null; GUILayout.EndVertical(); }
    void Equip(ItemSO it){ switch(it.type){ case ItemType.Weapon: data.equippedWeapon=it; break; case ItemType.Amulet: data.equippedAmulet=it; break; case ItemType.Ring: data.equippedRing=it; break; } }
}