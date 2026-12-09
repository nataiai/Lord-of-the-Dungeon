using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Destructable : MonoBehaviour
{
    [SerializeField] protected Sprite[] sprites; // one per hit
    [SerializeField] protected AudioClip[] sounds; // one per hit
    int index;
    int HP;
    [SerializeField] SpriteRenderer myRender;
    [SerializeField] int hitUntillBreak=1;
    [SerializeField] bool destroyAfterDead;
    [SerializeField] Loot loot;
    [Tooltip("Optional. Weapon to drop, no Loot prefab needed")]
    [SerializeField] Weapon weaponLoot;

    void Start(){HP = hitUntillBreak;}
    void Died(){
        PathFinding.Invalidate();
        if(destroyAfterDead)Destroy(gameObject);
        Loot.Drop(loot, weaponLoot, transform);
    }
    public virtual void recieveDamage(int dmg,bool isMagical){
        if(isMagical)return;
        HP-=1;
        if(index<sounds.Length && sounds[index]!=null)SoundPlayer.PlaySound(sounds[index]);
        if(++index<sprites.Length)myRender.sprite=sprites[index];
        if(HP==0)Died();
    }
}
