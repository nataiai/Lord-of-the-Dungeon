using UnityEngine;

// Makes loot appear where something dropped it (an enemy, chest, crate, a thrown weapon landing). Was Loot.Drop and AIHooks.OnDrop
public static class LootDrop
{
    public static void Drop(Loot prefab, Weapon weapon, Transform from){
        if(prefab!=null){var p = Object.Instantiate(prefab, from.position, Quaternion.identity); p.transform.parent = from.parent; OnDrop(p, from);}
        if(weapon==null)return;
        var go = new GameObject(weapon.name+" loot");
        go.transform.position = from.position;
        go.transform.parent = from.parent;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = weapon.uiWep;
        var fromSr = from.GetComponentInChildren<SpriteRenderer>();
        if(fromSr!=null){sr.sortingLayerID = fromSr.sortingLayerID; sr.sortingOrder = fromSr.sortingOrder + 1;}
        go.AddComponent<BoxCollider2D>().isTrigger = true;
        var loot = go.AddComponent<Loot>();
        loot.lootType = LootType.weapon;
        loot.weaponLoot = weapon;
        OnDrop(loot, from);
    }

    // Loot.Drop, for each loot it makes. from: what dropped it (an enemy or chest, a crate, a thrown weapon landing)
    public static void OnDrop(Loot loot, Transform from){
        if(loot==null)return;
        if(from.TryGetComponent(out ThrownWeapon _)){loot.transform.localScale = from.lossyScale; return;} // a thrown weapon landing: keeps its size, no slide
        LootYoink.Push(loot.gameObject, default, from); // slides away, out of a chest too (AI/Yoink.cs)
    }
}
