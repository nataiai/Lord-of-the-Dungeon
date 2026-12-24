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
    [SerializeField] protected Sprite openSprite, closedSprite;
    [SerializeField] protected SpriteRenderer myRender;
    [SerializeField] AudioClip sd_open_chest;

    bool opened;
    public override bool canBeHit => !opened && base.canBeHit;
    public override bool fights => false; // Mimic: once it's hit, an enemy (each override below: base)
    protected override void Died(){
        if(fights){base.Died(); return;}
        if(opened || !isDead)return;
        opened = true;
        if(sd_open_chest!=null)SoundPlayer.PlaySound(sd_open_chest);
        Drop();
        loot = null; weaponLoot = null;
        myRender.sprite = openSprite;
    }
    public override void recieveDamage(int dmg,bool isMagical){
        if(Lock.IsLocked(keyId) && Experimental.I.locks)return;
        if(fights)base.recieveDamage(dmg,isMagical);
        else HP=0;
    }
    protected override void HurtColor(){if(fights)base.HurtColor();}
    protected override bool facesPlayer => fights;
    public override void OnTriggerStay2D(Collider2D other){if(fights)base.OnTriggerStay2D(other);}
}
