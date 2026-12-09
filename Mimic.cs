using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// An enemy that sits still like a chest until you come close (its noticeRange) or hit it. Its idle animation: a closed chest
public class Mimic : Enemy
{
    protected override bool facesPlayer => notice;
    public override void recieveDamage(int dmg,bool isMagical){notice = true; base.recieveDamage(dmg,isMagical);}
    public override void OnTriggerStay2D(Collider2D other){if(notice)base.OnTriggerStay2D(other);} // no bite while asleep
}
