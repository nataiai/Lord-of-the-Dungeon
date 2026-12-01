using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(fileName = "WeaponSO", menuName = "Weapon")]
public class Weapon : ScriptableObject
{
    public WeaponType type;
    public AudioClip useSound;
    public AudioClip hitSound;
    [Tooltip("Made on each enemy it hits, plays its animation once. Empty = none")]
    public GameObject hitEffect;
    public bool isMagical;
    public int damage;
    public float cooldown;
    public float knocback;

    [Tooltip("How far in front of the player the hitbox spawns")]
    [FormerlySerializedAs("range")]
    public float hitBoxDistance;
    public HitBox hitBox;
    [Tooltip("Extra hitbox offset per facing direction (x = right, y = up)")]
    public Vector2 upOffset, rightOffset, downOffset, leftOffset;
    public Vector2 GetOffset(int facing) => new[]{upOffset, rightOffset, downOffset, leftOffset}[facing];
    [Tooltip("Hitbox flying speed. 0 = stays where it spawns")]
    public float velocity;
    [Tooltip("Seconds before the hitbox disappears. 0 = disappears on first touch (if it doesn't fly: right away, touching or not)")]
    public float destroyTimer;
    [Tooltip("Enemies it can hit before disappearing. 0 = unlimited")]
    [FormerlySerializedAs("destroyOnHit")]
    public int maxHits;
    public BaseWeapon anim;
    public Sprite uiWep;
    public BuffEffect.Buff buff;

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
