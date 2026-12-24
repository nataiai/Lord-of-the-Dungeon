using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[System.Serializable]
public partial class HoldingWeapons{ // one hand
    public Weapon weapon;
    [Tooltip("Its own icons, e.g. at its feet. Empty: none (player 1 has the HUD). The weapon, reload fill, charge fill")]
    public UnityEngine.UI.Image icon, iconFill, iconCharge;
    [PlayModeOnly] public float lastUse;
    public bool isOnCooldown=>lastUse+cooldown>Time.time;
    public bool isUsable=>weapon!=null&&!isOnCooldown;
    public float cooldown=>weapon.cooldown;
    BaseWeapon anim;
    public void Unequip(){weapon = PrefabDatabase.Instance.fist; lockedUntil = 0;}
    public void Use(Character user){if(isUsable)ForceUse(user);}
    public float getReloadPercent()=>weapon==null?1:Mathf.Min((Time.time-lastUse)/weapon.cooldown,1); // for ui
    public HitBox ForceUse(Character player){
        lastUse = Time.time;
        Vector2 looking4dir = Direction.vec2MoveDict[player.animFacing];
        PlayAnim(player);
        if(weapon.useSound!=null)SoundPlayer.PlaySound(weapon.useSound);
        return SpawnHitBox(player, looking4dir, Experimental.I.fourWayAttack ? looking4dir : player.looking);
    }
    // dir: where it spawns and points, flyDir: where it flies. damage, size: x normal
    public HitBox SpawnHitBox(Character player, Vector2 dir, Vector2 flyDir, float damage=1, float size=1){
        Vector2 playerPos = player.transform.position;
        Vector2 initPos = playerPos + new Vector2(0,0.5f) + dir * weapon.hitBoxDistance + weapon.GetOffset(Direction.facing(dir));
        HitBox hitBox = Object.Instantiate(weapon.hitBox, initPos, weapon.velocity!=0?Quaternion.identity:Quaternion.FromToRotation(Vector2.right, dir));
        hitBox.transform.localScale *= size;
        hitBox.weapon = weapon;
        hitBox.hitEffect = weapon.hitEffect;
        hitBox.owner = player;
        if(weapon.buff!=null)weapon.buff.CopyTo(hitBox.gameObject); // weapon -> hitbox
        hitBox.damage = weapon.Damage(player, damage);
        hitBox.knockback = weapon.knocback;
        hitBox.playerPos = playerPos;
        hitBox.setVelocity(flyDir * weapon.velocity);
        if(AIHooks.OnAttack(hitBox, this, player, flyDir))Unequip(); // a key used up in a lock
        return hitBox;
    }
    public void PlayAnim(Character player)=>PlayAnim(player, player.animFacing);
    public void PlayAnim(Character player, int facing, float angle=0){ // angle: turned around the body (spin)
        if(weapon.anim==null)return;
        anim = Object.Instantiate(weapon.anim, player.transform.position, Quaternion.identity,player.transform);
        if(angle!=0){ // a holder turns it: the clip moves and turns the anim itself
            var holder = new GameObject("turned anim").transform;
            holder.SetParent(player.transform, false);
            anim.transform.SetParent(holder, true);
            holder.RotateAround((Vector2)player.transform.position+new Vector2(0,0.5f), Vector3.forward, angle);
            Object.Destroy(holder.gameObject, 2);
        }
        if(facing<anim.animations.Length){
            var clip = anim.animations[facing];
            anim.anim.Play(clip.name);
            anim.anim.speed = Mathf.Max(clip.length / cooldown, 1);
        }
    }
    public void StopAnim(){if(anim!=null)GameObject.Destroy(anim.gameObject);anim=null;}
}

public class Player : Character
{
    public CombatStat _combatStat;
    public override CombatStat combatStat{get=>_combatStat;set=>_combatStat=value;}
    public float _initSpeed=1;
    public float initSpeed=>_initSpeed;
    public override Team team=>Team.Player;
    protected override bool walksInKnockback => Experimental.I.walkInKnockback;
    public int _maxHP = 4;
    bool _god; // player 1's counts for all, like the HP
    public static bool god => Experimental.I.godMode && GameManager.Instance.player._god;
    public override int maxHP{get=>god ? Experimental.I.godHP : GameManager.Instance.player._maxHP;set=>GameManager.Instance.player._maxHP=value;}
    bool enableInvincible => Experimental.I.enableInvincible;
    public float speedBoost;
    [PlayModeOnly] public int state;
    bool attackState;
    const int IDLE = 0;
    const int MOVING = 1;
    const int SWING = (int)WeaponType.Swinging;
    const int USEROD = (int)WeaponType.Rod;
    const int SPEAR = (int)WeaponType.Spear;
    const int CQC = (int)WeaponType.CQC;
    float cooldown;
    string currentAnim;
    [SerializeField] Animator anim;
    [SerializeField] AnimationClip[] playerIdle, playerWalk, playerIdleWater, playerWalkWater, playerSwinging, playerShooting, playerUseRod, playerSpear;
    public HoldingWeapons lWeapon,rWeapon;
    [SerializeField] Armor activeArmor;
    [SerializeField] float knockbackResistance;
    [PlayModeOnly] public Controller controller;
    public float invincibleCooldownTime;
    [PlayModeOnly] public float invincibleTime;
    public bool isInvincible => invincibleTime>Time.time;
    public bool immune => enableInvincible && isInvincible || Has(BuffType.invincible); // no damage, no knockback
    [PlayModeOnly] public bool forceAnim;
    [Tooltip("Fall down animation when it falls in a hole (a state with this clip's name in its Animator). Empty: it shrinks away")]
    public AnimationClip fallClip;
    [PlayModeOnly] public Vector2 roomEntryPos;
    [PlayModeOnly] public Vector2 forceWalk; // not zero: walks this way by itself (AI/WeaponRoom.cs)
    [PlayModeOnly] public bool resists; // walks freely in a dialogue, a ghost tugs it back (AI/WeaponRoom.cs)
    public bool walksInDialogue => resists || forceWalk!=Vector2.zero;
    public float recover => 8*Floating.Friction(this); // how fast a push slows down
    [PlayModeOnly] public Vector2 startPos; // a death puts it here (GameManager.SetRespawn)

    public override int HP{get=>GameManager.Instance.player._HP;set=>GameManager.Instance.player._HP=value;}

    void Start(){
        HP = maxHP;
        controller = GameManager.Instance.controller;
        if(TryGetComponent(out Controller own))controller = own;
        roomEntryPos = startPos = transform.position;
        invincibleTime = Time.time;
    }
    void Update(){
        if(HP<=0)Died();
        movement = Vector2.ClampMagnitude(controller.movement,1);
        if(Experimental.I.stopMoveOnAttack && attackState)movement = Vector2.zero;
        if(forceWalk!=Vector2.zero)movement = forceWalk;
        if(Experimental.I.lookFollowMovement){if(isMoving)looking = movement;}
        else if(controller.looking.magnitude>0)looking = controller.looking;
        else if(!isLooking)looking = movement;
        rb.velocity = movement * initSpeed;
        StuntMech(recover);
        if(ThrownWeapon.TryThrow(this)){UpdateAnim(); return;}
        TryAttack(lWeapon, controller.attackLeft);
        TryAttack(rWeapon, controller.attackRight);
        UpdateAnim();
    }
    void TryAttack(HoldingWeapons hand, ControllerButton button){
        var charge = WeaponCharge.Check(this, hand, button); // charge skills (AI/WeaponCharge.cs)
        if(charge==Charge.Fired){ForceAnim(hand);return;}
        if(charge==Charge.Held)return;
        if(!hand.isUsable || !button.isPressed)return;
        ForceAttack(hand);
    }
    public void ForceAttack(HoldingWeapons hand){ // even on cooldown
        hand.ForceUse(this);
        ForceAnim(hand);
    }
    public void ForceAnim(HoldingWeapons hand){ // the attack anim only
        forceAnim = true;
        cooldown = hand.cooldown;
        state = (int)hand.weapon.type;
    }
    public void ToggleGod(){ // to test
        if(!Experimental.I.godMode)return;
        _god = !_god;
        HP = maxHP;
    }
    public void Respawn(){
        transform.position = roomEntryPos;
        push = Vector2.zero; // no slide out of a hole
        currentAnim = null;
    }
    protected override void Died(){
        HP = maxHP; //test
        foreach(var p in GameManager.Instance.players)p.transform.position = p.roomEntryPos = p.startPos; // where it was placed
        foreach(var p in GameManager.Instance.players)p.ClearBuffs(); // chat buffs end at death too
        base.Died();
    }

    void UpdateAnim(){
        if(!forceAnim && attackState && anim.GetCurrentAnimatorStateInfo(0).normalizedTime<.9f)return;
        attackState = false;
        setAnimFacing(looking);
        switch(state){
            case IDLE:
                cooldown = 0;
                if(isHealing)ChangeAnimation(playerIdleWater, animFacing);
                else ChangeAnimation(playerIdle, animFacing);
            break;
            case MOVING:
                cooldown = 0;
                if(isHealing)ChangeAnimation(playerWalkWater, animFacing);
                else ChangeAnimation(playerWalk, animFacing);
            break;
            case SWING:
                attackState = true;
                ChangeAnimation(playerSwinging, animFacing);
                forceAnim = false;
            break;
            case USEROD:
                attackState = true;
                ChangeAnimation(playerUseRod, animFacing);
                forceAnim = false;
            break;
            case CQC:
            case SPEAR:
                attackState = true;
                ChangeAnimation(playerSpear, animFacing);
                forceAnim = false;
            break;
        }
        if (!isMoving)state = IDLE;
        else state = MOVING;
    }
    void ChangeAnimation(AnimationClip[] toAnim, int index){if(index<toAnim.Length)ChangeAnimation(toAnim[index]);}
    void ChangeAnimation(AnimationClip toAnim){
        if(!forceAnim && currentAnim == toAnim.name)return;
        anim.Play(toAnim.name, 0, 0f);
        currentAnim = toAnim.name;
        anim.speed = cooldown!=0?Mathf.Max(toAnim.length / cooldown, 1):1;
    }

    public override int DamageTo(Character c, int dmg)=>c is Player && Experimental.I.teamDamage>-1 ? Experimental.I.teamDamage : dmg;
    public override void recieveDamage(int dmg, bool isMagical=false){
        base.recieveDamage(dmg,isMagical);
        SoundPlayer.PlaySound(SoundPlayer.instance.sd_player_hit);
        if(immune || Has(isMagical?BuffType.magicShield:BuffType.physicalShield))return;
        HP-=dmg;
    }
    public override void TakeHit(Weapon w, GameObject effect, int dmg, Vector2 from, float knockback, bool isMagical=false){
        if(immune)return;
        base.TakeHit(w, effect, dmg, from, knockback, isMagical);
        invincibleTime = invincibleCooldownTime+Time.time;
    }
    public override void receiveKnockback(Vector2 pos,float force){
        receiveKnockback(pos,force,knockbackResistance);
    }
}
