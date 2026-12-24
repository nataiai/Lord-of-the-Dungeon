using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Direction{
    static public string[] strMoveDict = {"up", "right", "down", "left", };
    static public Vector2[] vec2MoveDict = {Vector2.up, Vector2.right, Vector2.down, Vector2.left, };
    static public int facing(Vector2 v){ //up = 0, right = 1, down = 2, left = 3
        if(v.x>0.7071f)return 1;
        if(v.x<-0.7071f)return 3;
        if(v.y>0)return 0;
        if(v.y<0)return 2;
        return 2;
    }
}

[System.Serializable]
public class CombatStat{
    public int attackPhysic = 1;
    public int attackMagic = 1;
    public int defensePhysic = 1;
    public int defenseMagic = 1;
}

[System.Flags] public enum Team{Player=1,Enemy=2,Neutral=4}

public abstract class Character : MonoBehaviour // remove abstract and fix combat stat if bug
{
    public abstract CombatStat combatStat{get;set;}
    public abstract int maxHP{get;set;}
    [PlayModeOnly] public Vector2 movement;
    [PlayModeOnly] public Vector2 push; // knockback, a dash: slows down each frame, the walk on top (StuntMech)
    Vector2 _looking;
    public Vector2 looking{get => _looking;set => _looking = value.normalized;}
    [PlayModeOnly] public int animFacing; //up = 0, right = 1, down = 2, left = 3
    [PlayModeOnly] public int _HP;
    public virtual int HP{get=>_HP;set=>_HP=value;}
    public bool isDead => HP<=0;
    public bool isMoving => movement.magnitude > 0;
    public bool isLooking => looking.magnitude > 0;
    public Rigidbody2D rb;
    float stunTime, stopFacingTime, frozeTime;
    Collider2D _col;
    public Collider2D bodyCollider{get{if(!_col)_col = GetComponent<Collider2D>(); return _col;}}
    public Vector2 center => bodyCollider?(Vector2)bodyCollider.bounds.center:(Vector2)transform.position;
    public virtual Team team => Team.Neutral;
    public virtual bool canBeHit => true; // false: an opened chest
    public bool IsEnemyOf(Character c) => c!=null && c!=this && c.canBeHit && (c.team!=team || Experimental.I.friendlyFire.HasFlag(team));
    public virtual int DamageTo(Character c, int dmg)=>dmg; // Player: less to the other players
    public System.Action diedFunc; // GameManager._re
    protected virtual void Died()=>diedFunc?.Invoke();

    protected void setAnimFacing(Vector2 v){if(canFace)animFacing = _setAnimFacing(v);}
    protected virtual int _setAnimFacing(Vector2 looking)=>Direction.facing(looking);
    public void froze(){stunTime=frozeTime=Time.time+1;}
    public bool isFrozen => frozeTime>Time.time; // stunned by froze (a stun buff, dialogue, a dash), not by a knockback
    public bool isStunned => stunTime>Time.time; // knocked back or frozen
    public void stopFacing(){stopFacingTime=Time.time+.1f;} // keeps its facing a moment, call it every frame
    public bool canFace => stopFacingTime<Time.time;
    protected virtual bool walksInKnockback => false; // Player: Experimental.walkInKnockback
    protected bool StuntMech(float recover){ // walksInKnockback: the push on top of the walk it set
        if(stunTime<=Time.time)return false;
        push*=Mathf.Exp(-recover*Time.deltaTime);
        if(walksInKnockback && !isFrozen)rb.velocity += push;
        else rb.velocity = push;
        if(push.magnitude<0.5f)stunTime=0;
        return true;
    }
    public virtual void receiveKnockback(Vector2 pos,float force)=>receiveKnockback(pos,force,0);
    public void receiveKnockback(Vector2 pos,float force,float resistance){
        Vector2 dir = Quaternion.Euler(0,0,Random.Range(-10f,10f)) * ((Vector2)transform.position-pos);
        rb.velocity = push = force * dir.normalized * (1-resistance);
        stunTime = Time.time + 1;
    }

    public bool Has(BuffType t){foreach(var b in GetComponents<BuffEffect>())if((b.buff.type&t)!=0)return true; return false;}
    public virtual bool ignoresFloor => Has(BuffType.floating); // holes, spikes, earthquakes
    public void ClearBuffs(){foreach(var b in GetComponents<BuffEffect>())Destroy(b);}
    public virtual bool Heal(int heal=1){if(Has(BuffType.berserk))return false; HP+=heal;if(HP>maxHP)HP=maxHP; return true;}
    [PlayModeOnly] public bool isHealing;
    public void HealWithEffect(int amount){
        if(!Heal(amount))return; // berserk: no heal, no glow
        var healEffect = GameManager.Instance.healEffect;
        if(healEffect!=null)PlayOnce.Spawn(healEffect, transform.position, transform);
    }
    public void InstantItemUse(InstantItem item){
        if(item==null)return;
        if(item.usableItemType==ItemType.Heal)HealWithEffect(item.healAmount);
    }
    public virtual void TakeHit(Weapon w, GameObject effect, int dmg, Vector2 from, float knockback, bool isMagical=false){ // a weapon's hit: HitBox, thrown, boomerang. w null: an enemy's touch
        if(w!=null)SoundPlayer.PlaySound(w.hitSound);
        if(effect!=null)PlayOnce.Spawn(effect, center, transform);
        recieveDamage(dmg, w!=null ? w.isMagical : isMagical);
        receiveKnockback(from, knockback);
    }

    public virtual void recieveDamage(int dmg,bool isMagical=false){
    }

}
