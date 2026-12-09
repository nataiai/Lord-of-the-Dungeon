using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Chest : Enemy, ILock
{
    [Tooltip("Not empty: locked, opens with the key weapon of the same keyId")]
    public string keyId;
    [Tooltip("The key is used up when it opens this")]
    public bool consumeKey;
    public bool Fits(Weapon key) => Lock.KeyFits(keyId, key);
    public void Unlock() => keyId = "";
    public bool ConsumesKey => consumeKey;
    [SerializeField] Sprite openSprite, closedSprite;
    [SerializeField] SpriteRenderer myRender;
    [SerializeField] AudioClip sd_open_chest;
    [Tooltip("On: a mimic. Wakes when you come close (its Enemy Data > noticeRange) or hit it: bites, takes damage, dies like an enemy")]
    public bool mimic;
    bool awake => mimic && notice;
    public override bool fights => awake;
    Animator animator;
    bool flip; // its facing at the start

    bool opened;
    protected override void Start(){base.Start(); animator = GetComponentInChildren<Animator>(); flip = myRender.flipX;}
    void LateUpdate(){ // a mimic asleep in its place: a closed chest, facing as at the start
        bool sleeps = mimic && !notice && (!Experimental.I.resetPosition || ((Vector2)transform.position-home).magnitude<.1f);
        if(mimic && animator)animator.enabled = !sleeps;
        if(sleeps){myRender.sprite = closedSprite; myRender.flipX = flip;}
    }
    protected override void Died(){
        if(mimic){base.Died(); return;}
        if(opened || !isDead)return;
        opened = true;
        if(sd_open_chest!=null)SoundPlayer.PlaySound(sd_open_chest);
        Loot.Drop(loot, weaponLoot, transform);
        loot = null; weaponLoot = null;
        myRender.sprite = openSprite;
    }
    public override void recieveDamage(int dmg,bool isMagical){
        if(Lock.IsLocked(keyId) && Experimental.I.locks)return;
        if(mimic){notice = true; base.recieveDamage(dmg,isMagical);}
        else HP=0;
    }
    protected override void HurtColor(){if(mimic)base.HurtColor();}
    protected override bool facesPlayer => awake;
    public override void OnTriggerStay2D(Collider2D other){if(awake)base.OnTriggerStay2D(other);}
}
