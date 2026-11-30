using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[System.Flags] public enum BuffType{none=0,burn=1,heal=2,slow=4,stun=8,stopMovement=16,stopFacing=32,stopAnim=64,berserk=128,invincible=256,magicShield=512,physicalShield=1024,floating=2048}

// if on ... do ...
// weapons -> copy to hitbox
// hitbox -> copy to hit char
// character -> apply change by type
// [CreateAssetMenu(fileName = "BuffSO", menuName = "Buff")]
public class BuffEffect : MonoBehaviour
{
    [System.Serializable]
    public class Buff{
        const BuffType any = (BuffType)~0; // every kind but none
        [Tooltip("What it does (tick several)")]
        public BuffType type = BuffType.none; // none = no effect
        [ShowIf("type", any)]
        [Tooltip("Seconds it lasts")]
        public float duration=1f;
        [ShowIf("type", BuffType.burn, BuffType.heal)]
        public int power = 1; // burn, heal: HP per second
        [ShowIf("type", any)]
        [Tooltip("Off: a new one only restarts the timer. On: they add up")]
        public bool isStackable;
        [ShowIf("type", any)]
        [Tooltip("Shown on the one who has the buff while it lasts (an ice cube, a heal glow...)")]
        public GameObject effect;
        public void CopyTo(GameObject go){
            var t = go.TryGetComponent(out Enemy e) ? type & ~e.enemyData.buffResistance : type; // the rest still works
            if(t==BuffType.none)return;
            if(!isStackable)foreach(var b in go.GetComponents<BuffEffect>())if(b.buff.type==t){b.end=Time.time+duration;return;}
            var c = go.AddComponent<BuffEffect>();
            c.buff=this; c.end=Time.time+duration;
            if(t!=type){c.buff=(Buff)MemberwiseClone(); c.buff.type=t;}
        }
    }
    public Buff buff;
    Character cha;
    float end, tick;
    public float End => end;
    Animator stopped; // stopAnim: plays again when the buff ends
    GameObject shown; // buff.effect on this character
    void OnDestroy(){if(stopped)stopped.speed = 1; if(shown)Destroy(shown);}
    // Start is called before the first frame update
    void Start()
    {
        cha = gameObject.GetComponent<Character>();
        tick = Time.time+1;
        if(cha!=null && buff.effect!=null)shown = Instantiate(buff.effect, cha.center, Quaternion.identity, transform);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if(TryGetComponent(out HitBox hb) && other.TryGetComponent(out Character c) && hb.CanHit(c))buff.CopyTo(c.gameObject);
    }

    void LateUpdate()
    {
        if(cha==null)return;
        if(cha.isDead || Time.time>end)Destroy(this);
        else Apply(cha);
    }

    public virtual void Apply(Character cha){
        if(buff.type.HasFlag(BuffType.slow))cha.rb.velocity *= .9f;
        if(buff.type.HasFlag(BuffType.stun))cha.froze();
        if(buff.type.HasFlag(BuffType.stopMovement))cha.froze();
        if(buff.type.HasFlag(BuffType.stopFacing))cha.stopFacing();
        if(buff.type.HasFlag(BuffType.stopAnim)){stopped = cha.GetComponentInChildren<Animator>(); if(stopped)stopped.speed = 0;}
        if(tick>Time.time)return;
        tick = Time.time+1;
        if(buff.type.HasFlag(BuffType.burn))cha.recieveDamage(buff.power);
        if(buff.type.HasFlag(BuffType.heal))cha.Heal(buff.power);
    }
}
