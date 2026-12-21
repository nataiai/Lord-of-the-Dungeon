using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum LootType{weapon,chatSkill, instantItem,None}

public class Loot : MonoBehaviour
{
    public LootType lootType = LootType.None;
    [ShowIf("lootType", LootType.chatSkill)]
    public ChatType skill = ChatType.invalid;
    [ShowIf("lootType", LootType.weapon)]
    public Weapon weaponLoot;
    [ShowIf("lootType", LootType.instantItem)]
    public InstantItem instantItem;
    public Animator anim;
    [Tooltip("Fall down animation when it falls in a hole (a state with this clip's name in its Animator). Empty: it shrinks away")]
    public AnimationClip fallClip;

    SpriteRenderer sr;

    void Start(){
        sr = GetComponentInChildren<SpriteRenderer>();
        if(sr==null)sr = gameObject.AddComponent<SpriteRenderer>();
        UpdateImage();
        if(GetComponent<Collider2D>()==null)gameObject.AddComponent<BoxCollider2D>().isTrigger = true;
    }
    void Yoink()=>LootYoink.Push(gameObject);
    void UpdateImage(){if(lootType==LootType.weapon)sr.sprite = weaponLoot.uiWep;}

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent(out Player player)){
            if(lootType==LootType.weapon)PickWeaponHandle(player);
            if(lootType==LootType.chatSkill)PickChatSkillHandle(player);
            if(lootType==LootType.instantItem)InstantItemUse(player);
        }
    }
    void InstantItemUse(Player player)
    {
        player.InstantItemUse(instantItem);
        Destroy(gameObject);
    }
    void PickWeaponHandle(Player player){
        if(TryFill(player.lWeapon))return;
        if(TryFill(player.rWeapon))return;
        var c = player.controller;
        if(c.attackLeft.isPressed)Swap(player.lWeapon);
        else if(c.attackRight.isPressed)Swap(player.rWeapon);
    }
    bool TryFill(HoldingWeapons hand){
        if(hand.isLocked)return false;
        if(hand.weapon!=null && hand.weapon.type!=WeaponType.CQC)return false;
        hand.weapon = weaponLoot; hand.lootScale = sr.transform.lossyScale;
        SoundPlayer.PlaySound(SoundPlayer.instance.sd_pickup_wep);
        Destroy(gameObject);
        return true;
    }
    void Swap(HoldingWeapons hand){if(hand.isLocked)return; (hand.weapon,weaponLoot) = (weaponLoot,hand.weapon);UpdateImage();Yoink();}
    void PickChatSkillHandle(Player player){
        if(skill!=ChatType.invalid && !GameManager.Instance.availableSkill.Contains(skill))GameManager.Instance.availableSkill.Add(skill);
        Destroy(gameObject);
    }
    public static void Drop(Weapon[] weapons, Transform from)=>Loot.Drop(null,weapons[Random.Range(0,weapons.Length)],from);
    public static void Drop(Loot prefab, Weapon weapon, Transform from){
        if(prefab!=null){var p = Instantiate(prefab, from.position, Quaternion.identity); p.transform.parent = from.parent; LootYoink.OnDrop(p, from);}
        if(weapon==null)return;
        var go = new GameObject(weapon.name+" loot");
        go.transform.position = from.position;
        go.transform.parent = from.parent;
        go.transform.localScale/=2; // sprite too large
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = weapon.uiWep;
        var fromSr = from.GetComponentInChildren<SpriteRenderer>();
        if(fromSr!=null){sr.sortingLayerID = fromSr.sortingLayerID; sr.sortingOrder = fromSr.sortingOrder + 1;}
        go.AddComponent<BoxCollider2D>().isTrigger = true;
        var loot = go.AddComponent<Loot>();
        loot.lootType = LootType.weapon;
        loot.weaponLoot = weapon;
        LootYoink.OnDrop(loot, from);
    }
}
