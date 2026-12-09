using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Chest : Destructable, ILock
{
    [Tooltip("Not empty: locked, opens with the key weapon of the same keyId")]
    public string keyId;
    [Tooltip("The key is used up when it opens this")]
    public bool consumeKey;
    public bool Fits(Weapon key) => Lock.KeyFits(keyId, key);
    public void Unlock() => keyId = "";
    public bool ConsumesKey => consumeKey;
    [SerializeField] Sprite openSprite, closedSprite;
    [SerializeField] AudioClip sd_open_chest;

    protected override void Died(){
        if(sd_open_chest!=null)SoundPlayer.PlaySound(sd_open_chest);
        base.Died();
        myRender.sprite = openSprite;
    }
    public override void recieveDamage(int dmg,bool isMagical){if(Lock.IsLocked(keyId) && Experimental.I.locks)return; base.recieveDamage(dmg,isMagical);}
}
