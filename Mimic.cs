using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// An enemy that sits still like a chest until you come close (its noticeRange) or hit it
public class Mimic : Enemy
{
    [Tooltip("Its look while it sleeps in its place")]
    [SerializeField] Sprite closedSprite;
    Animator animator;
    bool flip; // its facing at the start
    bool sleeps => !notice && (!Experimental.I.resetPosition || ((Vector2)transform.position-home).magnitude<.1f); // back in its place

    protected override void Start(){base.Start(); animator = GetComponentInChildren<Animator>(); flip = sr.flipX;}
    void LateUpdate(){ // after its Animator: a closed chest, facing as at the start
        if(animator)animator.enabled = !sleeps;
        if(sleeps){sr.sprite = closedSprite; sr.flipX = flip;}
    }
    protected override bool facesPlayer => notice;
    public override void recieveDamage(int dmg,bool isMagical){notice = true; base.recieveDamage(dmg,isMagical);}
    public override void OnTriggerStay2D(Collider2D other){if(notice)base.OnTriggerStay2D(other);} // no bite while asleep
}
