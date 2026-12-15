using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// tap a weapon button: normal attack. hold it for chargeSettings.chargeTime, let go: the weapon's skill
// settings: Weapon > Charge Settings. on/off: Experimental.chargeSkills
public enum WeaponSkill{None, Big, Spin, Volley, Flurry, Lunge, Multi, Smash, Chain, SpinSlash}
public enum Charge{None, Held, Fired} // None: normal attack

public static class WeaponCharge
{
    static readonly Dictionary<SpriteRenderer,Color> baseColor = new();

    // Player.TryAttack: Fired = play the attack anim
    public static Charge Check(Player p, HoldingWeapons hand, ControllerButton button){
        var w = hand.weapon;
        if(!Experimental.I.chargeSkills || w==null || w.chargeSettings.autoAttack){
            if(hand.charging){hand.charging = false; Glow(p);} // weapon changed mid-charge
            return Charge.None;
        }
        if(button.isPressed){
            if(!hand.charging){
                hand.charging = true;
                hand.chargeStart = Time.time;
                return Charge.None; // the press itself: normal attack
            }
            Glow(p);
            return Charge.Held; // held: no repeat attacks
        }
        if(hand.charging){
            bool charged = IsCharged(hand);
            hand.charging = false;
            Glow(p);
            if(charged && hand.isUsable){Fire(p, hand); return Charge.Fired;}
        }
        return Charge.Held;
    }
    static bool IsCharged(HoldingWeapons hand)=>hand.getChargePercent()>=1;
    static void Glow(Player p){ // yellow while a hand is charged
        var sr = p.GetComponentInChildren<SpriteRenderer>();
        if(sr==null)return;
        if(!baseColor.ContainsKey(sr))baseColor[sr] = sr.color;
        bool on = IsCharged(p.lWeapon) || IsCharged(p.rWeapon);
        sr.color = on ? Color.Lerp(baseColor[sr], Color.yellow, .5f) : baseColor[sr];
    }

    static void Fire(Player p, HoldingWeapons hand){
        var w = hand.weapon;
        var cs = w.chargeSettings;
        if(cs.skill==WeaponSkill.Multi){p.StartCoroutine(Multi(hand, p, cs)); return;}
        hand.lastUse = Time.time; // cooldown starts after the skill
        Vector2 dir = Experimental.I.fourWayAttack || !p.isLooking ? Direction.vec2MoveDict[p.animFacing] : p.looking;
        if(w.useSound!=null)SoundPlayer.PlaySound(w.useSound);
        if(cs.skill!=WeaponSkill.Spin || !cs.spinAnim)hand.PlayAnim(p);
        switch(cs.skill){
            case WeaponSkill.Big:
            Spawn(hand, p, dir, cs.damage, cs.size);
            break;
            case WeaponSkill.Spin:
            for(int i=0;i<cs.spinCount;i++){
                var d = Turn(dir, i==0 ? 0 : cs.spinRandom ? Random.Range(0f,360f) : 360f*i/cs.spinCount); // the first: front
                Spawn(hand, p, d, cs.damage, 1);
                if(cs.spinAnim)hand.PlayAnim(p, p.animFacing, Vector2.SignedAngle(Direction.vec2MoveDict[p.animFacing], d)); // the facing clip, turned
            }
            break;
            case WeaponSkill.Volley:
            for(int i=0;i<cs.count;i++)Spawn(hand, p, Turn(dir, (i-(cs.count-1)/2f)*cs.spread), cs.damage, 1);
            break;
            case WeaponSkill.SpinSlash:
            p.StartCoroutine(SpinSlash(hand, p, dir, cs));
            break;
            case WeaponSkill.Smash:
            Smash(hand, p, cs);
            break;
            case WeaponSkill.Chain:
            Chain(hand, p, cs);
            break;
            case WeaponSkill.Flurry:
            p.StartCoroutine(Flurry(hand, p, dir, cs));
            break;
            case WeaponSkill.Lunge:
            p.StartCoroutine(Lunge(hand, p, dir, cs));
            break;
        }
    }
    static IEnumerator Flurry(HoldingWeapons hand, Player p, Vector2 dir, ChargeSettings cs){
        for(int i=0;i<cs.count;i++){
            Spawn(hand, p, dir, cs.damage, 1);
            yield return new WaitForSeconds(.08f);
        }
    }
    static ChargeSettings multi; // while a Multi attacks: OnAttack changes its hitbox
    static IEnumerator Multi(HoldingWeapons hand, Player p, ChargeSettings cs){ // normal attacks in a row
        var w = hand.weapon;
        for(int i=0;i<cs.count;i++){
            if(i>0)yield return new WaitForSeconds(Gap(w, cs));
            if(hand.weapon!=w)yield break; // thrown or swapped
            multi = cs;
            if(cs.shots<=1)OnAttack(hand.ForceUse(p)); // one shot: as before
            else{
                hand.lastUse = Time.time;
                hand.PlayAnim(p);
                if(w.useSound!=null)SoundPlayer.PlaySound(w.useSound);
                Fan(hand, p, Experimental.I.fourWayAttack || !p.isLooking ? Direction.vec2MoveDict[p.animFacing] : p.looking, cs, cs.shots, 1);
            }
            p.ForceAnim(hand);
            multi = null;
        }
    }
    static float Gap(Weapon w, ChargeSettings cs) => Mathf.Max(w.cooldown+cs.interval, 0); // between a Multi's attacks
    // AIHooks.OnAttack: a Multi's hit can skip knockback, and stun until the next hit
    static void OnAttack(HitBox hb){
        if(multi==null)return;
        if(multi.noKnockback)hb.knockback = 0;
        if(multi.stun)new BuffEffect.Buff{type = BuffType.stun, duration = Gap(hb.weapon, multi)+.1f, isStackable = true}.CopyTo(hb.gameObject);
    }
    static IEnumerator Lunge(HoldingWeapons hand, Player p, Vector2 dir, ChargeSettings cs){
        p.push = dir*cs.dashSpeed;
        p.froze(); // no walking while it dashes
        yield return new WaitForSeconds(.15f);
        Spawn(hand, p, dir, cs.damage, 1);
    }

    static Vector2 Turn(Vector2 dir, float angle) => Quaternion.Euler(0,0,angle)*dir;

    static void Spawn(HoldingWeapons hand, Player p, Vector2 dir, float damage, float size){
        if(hand.weapon!=null)Fan(hand, p, dir, hand.weapon.chargeSettings, hand.weapon.chargeSettings.shots, damage, size); // null: thrown mid-flurry
    }
    static IEnumerator SpinSlash(HoldingWeapons hand, Player p, Vector2 dir, ChargeSettings cs){ // the player turns round, hitting as it goes
        if(cs.spinClip!=null)p.GetComponentInChildren<Animator>().Play(cs.spinClip.name, 0, 0f);
        for(int i=0;i<cs.spinCount;i++){
            if(i>0 && cs.spinTime>0)yield return new WaitForSeconds(cs.spinTime/cs.spinCount);
            var d = Turn(dir, i==0 ? 0 : cs.spinRandom ? Random.Range(0f,360f) : 360f*i/cs.spinCount); // the first: front
            Spawn(hand, p, d, cs.damage, 1);
            if(cs.spinAnim)hand.PlayAnim(p, p.animFacing, Vector2.SignedAngle(Direction.vec2MoveDict[p.animFacing], d)); // the facing clip, turned
        }
    }
    static void Smash(HoldingWeapons hand, Player p, ChargeSettings cs){ // a circle round the player, pushing all from its center
        if(cs.effect!=null)PlayOnce.Spawn(cs.effect, p.center);
        if(cs.smashHitBox){ // a hitbox: breaks crates too, no falloff
            var hb = hand.SpawnHitBox(p, Vector2.zero, Vector2.zero, cs.damage);
            foreach(var col in hb.GetComponents<Collider2D>())col.enabled = false;
            Slide.Circle(hb.gameObject, cs.radius);
            hb.transform.position = hb.playerPos = p.center;
            hb.knockback *= cs.knockback;
            return;
        }
        foreach(var col in Physics2D.OverlapCircleAll(p.center, cs.radius))
            if(col.TryGetComponent(out Character c) && p.IsEnemyOf(c) && !(c is Enemy e && !e.fights))Hit(hand, p, c, cs, p.center, cs.radius);
    }
    static void Hit(HoldingWeapons hand, Player p, Character c, ChargeSettings cs, Vector2 from, float reach){ // falloff: less the further from the player
        var w = hand.weapon; float k = 1-cs.falloff*Mathf.Clamp01(Vector2.Distance(p.center, c.center)/reach);
        c.TakeHit(w, w.hitEffect, p.DamageTo(c, Mathf.RoundToInt(w.Damage(p, cs.damage)*k)), from, w.knocback*cs.knockback*k, w.isMagical);
    }
    static void Chain(HoldingWeapons hand, Player p, ChargeSettings cs){ // the nearest enemy, then the nearest to it, up to maxTargets
        var hit = new List<Character>(); Vector2 from = p.center;
        for(int i=0;i<cs.maxTargets;i++){
            Character next = null;
            foreach(var c in Object.FindObjectsByType<Character>(FindObjectsSortMode.None)){
                float d = Vector2.Distance(from, c.center);
                if(!p.IsEnemyOf(c) || c is Enemy e && !e.fights || hit.Contains(c) || d>cs.range)continue;
                if(next==null || d<Vector2.Distance(from, next.center))next = c;
            }
            if(next==null)return;
            hit.Add(next);
            Hit(hand, p, next, cs, from, cs.range*cs.maxTargets);
            if(cs.effect!=null)Link(cs.effect, from, next.center);
            from = next.center;
        }
    }
    static void Link(GameObject effect, Vector2 a, Vector2 b){ // the effect stretched from a to b (its sprite 1 unit long, pointing right)
        var t = PlayOnce.Spawn(effect, (a+b)/2).transform;
        t.right = b-a;
        t.localScale = new Vector3((b-a).magnitude, t.localScale.y, 1);
    }
    // shots hits fanned spread degrees apart, around dir. damage, size: x normal
    static void Fan(HoldingWeapons hand, Player p, Vector2 dir, ChargeSettings cs, int shots, float damage, float size=1){
        for(int i=0;i<shots;i++){
            if(hand.weapon==null)return; // thrown mid-flurry
            var d = Turn(dir, (i-(shots-1)/2f)*cs.spread);
            var hb = hand.SpawnHitBox(p, d, d, damage, size);
            hb.knockback *= cs.knockback;
            if(multi!=null)OnAttack(hb);
        }
    }
}

public partial class HoldingWeapons{ // fields: AI/Fields.cs
    // 0 to 1 while a charge skill's button is held, 1 = ready. 0 = not charging (for ui, like getReloadPercent)
    public float getChargePercent(){
        if(!charging || weapon==null)return 0;
        return Mathf.Min((Time.time-chargeStart)/Mathf.Max(weapon.chargeSettings.chargeTime,0.0001f),1);
    }
}
