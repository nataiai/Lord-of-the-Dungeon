using UnityEngine;

// Fields the AI/ features add to existing classes. `partial`: these are the same classes, shown in the same Inspector,
// so the files outside AI/ only needed the word `partial`.

public partial class Experimental{
    [Header("Weapons")]
    [Tooltip("Off: no throwing, the Throw button (Q / gamepad X) does nothing (AI/ThrownWeapon.cs)")]
    public bool throwing = true;
    [Tooltip("Off: a Boomerang's attack flies like a normal shot instead of coming back (AI/Boomerang.cs)")]
    public bool boomerangReturns = true;
    [Tooltip("Off: dropped loot stays where it falls instead of sliding away (AI/Yoink.cs)")]
    public bool yoink = true;
    [Tooltip("Off: every Lock (doors too) starts unlocked, no keys needed (AI/Lock.cs)")]
    public bool locks = true;
}

public partial class Weapon{
    [Tooltip("Throw (AI/ThrownWeapon.cs): hold Throw (Q / gamepad X) + this weapon's button. Fist can't be thrown")]
    public ThrowSettings throwSettings = new();

    [ShowIf("type", WeaponType.Boomerang)]
    [Tooltip("Boomerang (AI/Boomerang.cs): its attack flies out at `velocity`, losing this much speed per second; at 0 (or at a wall) it flies back through walls, speeding up the same way")]
    public float boomerangDeceleration = 10;

    [Header("Key (AI/Lock.cs)")]
    [Tooltip("Not empty: this weapon is a key. It opens a Lock / Door / Chest with the same keyId, swung or thrown")]
    public string keyId;
    public bool isKey => !string.IsNullOrEmpty(keyId);
    // damage x times x the user's attack stat, rounded down: swings, charge skills, throws
    public int Damage(Character by, float times=1) => (int)(damage*times*(isMagical ? by.combatStat.attackMagic : by.combatStat.attackPhysic)*Berserk.Damage(by));

    [Tooltip("Charge skill (AI/WeaponCharge.cs): hold this weapon's button, let go to use the skill")]
    public ChargeSettings chargeSettings = new();
}

[System.Serializable]
public class ChargeSettings{ // Weapon.chargeSettings
    [Tooltip("On: holding the button keeps attacking (no charge skill)")]
    public bool autoAttack;
    [ShowIf("autoAttack", false)]
    [Tooltip("Seconds to hold before the skill is ready (the player glows)")]
    public float chargeTime = 1;
    [ShowIf("autoAttack", false)]
    public WeaponSkill skill = WeaponSkill.Multi;
    [ShowIf("autoAttack", false)]
    [ShowIf("skill", WeaponSkill.Big, WeaponSkill.Spin, WeaponSkill.Volley, WeaponSkill.Flurry, WeaponSkill.Lunge, WeaponSkill.Smash, WeaponSkill.Chain, WeaponSkill.SpinSlash)]
    [Tooltip("Damage per hit, x the weapon's damage")]
    public float damage = 2;
    [ShowIf("autoAttack", false)]
    [Tooltip("Knockback per hit, x the weapon's knockback")]
    public float knockback = 1;
    [ShowIf("autoAttack", false)]
    [ShowIf("skill", WeaponSkill.Big, WeaponSkill.Flurry, WeaponSkill.Lunge, WeaponSkill.Multi)]
    [Tooltip("Hits per attack, fanned by spread (an arrow, an ice bullet, a swing). 1 = one, straight")]
    public int shots = 1;
    [ShowIf("autoAttack", false)]
    [ShowIf("skill", WeaponSkill.Volley, WeaponSkill.Flurry, WeaponSkill.Multi)]
    [Tooltip("Hits for Volley / Flurry, attacks for Multi")]
    public int count = 2;
    [ShowIf("autoAttack", false)]
    [ShowIf("skill", WeaponSkill.Multi)]
    [Tooltip("Multi: seconds between attacks, after the weapon's cooldown. 0 = right after, below 0 = sooner")]
    public float interval;
    [ShowIf("autoAttack", false)]
    [ShowIf("skill", WeaponSkill.Multi)]
    [Tooltip("Multi: its hits don't push enemies back, so the next hit lands too")]
    public bool noKnockback;
    [ShowIf("autoAttack", false)]
    [ShowIf("skill", WeaponSkill.Multi)]
    [Tooltip("Multi: an enemy it hits is stunned until the next hit (not with a Boomerang)")]
    public bool stun;
    [ShowIf("autoAttack", false)]
    [ShowIf("skill", WeaponSkill.Volley, WeaponSkill.Big, WeaponSkill.Flurry, WeaponSkill.Lunge, WeaponSkill.Multi)]
    [Tooltip("Degrees between shots (Volley, and shots above 1)")]
    public float spread = 20;
    [ShowIf("autoAttack", false)]
    [ShowIf("skill", WeaponSkill.Big)]
    [Tooltip("Big: hitbox size, x normal")]
    public float size = 2;
    [ShowIf("autoAttack", false)]
    [ShowIf("skill", WeaponSkill.Lunge)]
    [Tooltip("Lunge: dash speed")]
    public float dashSpeed = 10;
    [ShowIf("autoAttack", false)]
    [ShowIf("skill", WeaponSkill.Spin, WeaponSkill.SpinSlash)]
    [Tooltip("Spin: hits all around, the first in front. 8 = every 45 degrees, 3 = every 120")]
    public int spinCount = 8;
    [ShowIf("autoAttack", false)]
    [ShowIf("skill", WeaponSkill.Spin, WeaponSkill.SpinSlash)]
    [Tooltip("Spin: the weapon's swing anim for where the player faces plays toward every hit, turned (off: only the normal swing to the front)")]
    public bool spinAnim = true;
    [ShowIf("autoAttack", false)]
    [ShowIf("skill", WeaponSkill.Spin, WeaponSkill.SpinSlash)]
    [Tooltip("Spin: the first hit is in front, the others go in random directions (not evenly spaced)")]
    public bool spinRandom;
    [ShowIf("autoAttack", false)]
    [ShowIf("skill", WeaponSkill.SpinSlash)]
    [Tooltip("SpinSlash: seconds for the whole turn, hits one after another. 0 = all at once")]
    public float spinTime = 0;
    [ShowIf("autoAttack", false)]
    [ShowIf("skill", WeaponSkill.SpinSlash)]
    [Tooltip("SpinSlash: the player's spin anim (a state with this clip's name in its Animator). Empty: none")]
    public AnimationClip spinClip;
    [ShowIf("autoAttack", false)]
    [ShowIf("skill", WeaponSkill.Smash)]
    [Tooltip("Smash: circle radius around the player, everything in it is hit and pushed out from the player")]
    public float radius = 2;
    [ShowIf("autoAttack", false)]
    [ShowIf("skill", WeaponSkill.Smash, WeaponSkill.Chain)]
    [Tooltip("Damage and knockback lost with distance from the player: 0 = none, 1 = nothing at the far edge")]
    public float falloff = 0;
    [ShowIf("autoAttack", false)]
    [ShowIf("skill", WeaponSkill.Smash)]
    [Tooltip("Smash: a circle hitbox (breaks crates, no falloff). Off: hits each enemy in the circle")]
    public bool smashHitBox = true;
    [ShowIf("autoAttack", false)]
    [ShowIf("skill", WeaponSkill.Chain)]
    [Tooltip("Chain: most enemies it hits")]
    public int maxTargets = 4;
    [ShowIf("autoAttack", false)]
    [ShowIf("skill", WeaponSkill.Chain)]
    [Tooltip("Chain: reach from the player to the first enemy, and from each enemy to the next")]
    public float range = 4;
    [ShowIf("autoAttack", false)]
    [ShowIf("skill", WeaponSkill.Smash, WeaponSkill.Chain)]
    [Tooltip("Anim sprite: Smash at the player, Chain stretched along each jump (1 unit long, pointing right). Empty: none")]
    public GameObject effect;
}

[System.Serializable]
public class ThrowSettings{ // Weapon.throwSettings: a foldout in the weapon's Inspector
    [Tooltip("Untick to keep this weapon from being thrown")]
    public bool canThrow = true;
    [ShowIf("canThrow", true)]
    [Tooltip("x the weapon's damage: 1 = same as a swing, 0.5 = half, 0 = none. Then x the thrower's attack, rounded down (can be 0)")]
    public float damage=.5f;
    [ShowIf("canThrow", true)]
    public float initSpeed = 10;    // starting speed
    [ShowIf("canThrow", true)]
    [Tooltip("Speed lost per second. 0 = flies until it hits something solid")]
    public float deceleration;
    [ShowIf("canThrow", true)]
    [Tooltip("Radius of the thrown weapon: what it hits and bumps into")]
    public float size = 0.25f;
    [ShowIf("canThrow", true)]
    public float knockback = 3;
    [ShowIf("canThrow", true)]
    [Tooltip("Enemies it can hit before it stops. 0 = no limit")]
    public int maxHits;
    [ShowIf("canThrow", true)]
    [Tooltip("Bounces off solid things instead of stopping there")]
    public bool isBounce;
    [ShowIf("canThrow", true)]
    [ShowIf("isBounce", true)]
    [Range(0,1)] public float bounciness = 0.1f; // speed kept per bounce
    [Tooltip("Sprite spin, degrees per second at full speed (slows with it). 0 = flies point first. A boomerang spins with this too")]
    public float spinSpeed;
    [Tooltip("Which way the sprite art points (0 = right, 90 = up), so a non-spinning throw flies point first")]
    public float spriteAngle = 45;
    [ShowIf("canThrow", true)]
    [Tooltip("How high it flies above its shadow. 0 = no shadow")]
    public float shadowHeight = 0.5f;
}

public partial class HoldingWeapons{
    [System.NonSerialized] public Vector3 lootScale; // size of the loot it was picked up from: a throw keeps that size (zero = 1)
    [System.NonSerialized] public bool charging;
    [System.NonSerialized] public float chargeStart;
}
