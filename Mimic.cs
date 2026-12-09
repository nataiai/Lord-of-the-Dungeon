using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// A chest until it's hit, then an enemy (Chest: fights). Back in its place after you left: a chest again
public class Mimic : Chest
{
    bool woke;
    public override bool fights => woke;
    bool flip; // its facing at the start

    protected override void Start(){
        base.Start();
        if(!anim)anim = GetComponentInChildren<Animator>();
        if(!myRender)myRender = sr; // the one Enemy picked
        flip = myRender.flipX;
    }
    public override void recieveDamage(int dmg,bool isMagical){woke = notice = true; base.recieveDamage(dmg,isMagical);}
    void LateUpdate(){
        if(woke && !notice && (!Experimental.I.resetPosition || ((Vector2)transform.position-home).magnitude<.1f)){
            woke = false; myRender.sprite = closedSprite; myRender.flipX = flip; // forgot you, home: asleep
        }
        if(anim)anim.enabled = woke;
    }
}
