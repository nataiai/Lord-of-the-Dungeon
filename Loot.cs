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
    public static System.Action picked; // GameManager._Connect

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
        if(TryFill(player.lWeapon)){picked?.Invoke();return;}
        if(TryFill(player.rWeapon))return;
        var c = GameManager.Instance.controller;
        if(c.attackLeft.isPressed)Swap(player.lWeapon);
        else if(c.attackRight.isPressed)Swap(player.rWeapon);
    }
    bool TryFill(HoldingWeapons hand){
        if(hand.weapon!=null && hand.weapon.type!=WeaponType.CQC)return false;
        hand.weapon = weaponLoot; hand.lootScale = sr.transform.lossyScale;
        SoundPlayer.PlaySound(SoundPlayer.instance.sd_pickup_wep);
        Destroy(gameObject);
        return true;
    }
    void Swap(HoldingWeapons hand){(hand.weapon,weaponLoot) = (weaponLoot,hand.weapon);UpdateImage();Yoink();}
    void PickChatSkillHandle(Player player){
        if(skill!=ChatType.invalid && !GameManager.Instance.availableSkill.Contains(skill))GameManager.Instance.availableSkill.Add(skill);
        Destroy(gameObject);
    }
}
