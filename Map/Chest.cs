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
    [HideInInspector][SerializeField] Sprite openSprite, closedSprite; // the old place of Sprites
    [HideInInspector][SerializeField] AudioClip sd_open_chest; // the old place of Sounds

    void Awake()=>OnValidate(); // a build has no OnValidate
    void OnValidate(){ // set at the old place: moved (editor: shows in the Inspector, saved with the prefab / scene)
        if(sprites.Length==0 && closedSprite)sprites = new[]{closedSprite, openSprite};
        if(sounds.Length==0 && sd_open_chest)sounds = new[]{sd_open_chest};
        if(TryGetComponent(out Rigidbody2D rb))rb.constraints = RigidbodyConstraints2D.FreezeAll; // was an enemy's: can't be pushed
    }
    public override void recieveDamage(int dmg,bool isMagical){if(Lock.IsLocked(keyId) && Experimental.I.locks)return; base.recieveDamage(dmg,isMagical);}
}
